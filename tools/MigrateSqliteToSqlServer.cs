#:package Microsoft.Data.Sqlite@10.0.11
#:package Microsoft.Data.SqlClient@6.1.6
#:package System.Security.Cryptography.Pkcs@10.0.15
#:property PublishAot=false

// One-time copy of dabrelCMS data from the old SQLite database into SQL Server.
//
// 1. Start dabrelCMS 2.x once against the target database so DbUp creates the schema, then stop it.
// 2. From the repo root:
//      dotnet run --file tools/MigrateSqliteToSqlServer.cs -- --replace
//    (--file is required: without it, `dotnet run` picks up dabrelCMS.csproj and starts the web app instead.)
//
// Options:
//   --source <path>     SQLite file (default: App_Data/dabrelCMS.db). Opened read-only.
//   --target <connstr>  SQL Server connection string (default: DefaultConnection in appsettings.json)
//   --replace           Delete existing rows in the target tables first (needed because the
//                       schema script inserts a starter site). Without it, a non-empty target aborts.
//
// Foreign keys are switched off during the copy, the same data repairs as
// Database/Migrations/0002 are applied (blocks saved without a SiteId, rows pointing at deleted
// parents), and the keys are switched back on with full validation before committing.
// Everything runs in a single transaction: on any error, the target is left untouched.

using System.Data;
using System.Globalization;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;

// Parents before children so foreign keys are satisfied on insert.
string[] tables =
[
	"CMSSites", "CMSUsers", "CMSFiles", "CMSBlocks",
	"CMSSiteUrls", "CMSPages", "CMSItems", "CMSPageBlocks",
];

string source = "App_Data/dabrelCMS.db";
string? target = null;
bool replace = false;

for (int i = 0; i < args.Length; i++)
{
	switch (args[i])
	{
		case "--source": source = args[++i]; break;
		case "--target": target = args[++i]; break;
		case "--replace": replace = true; break;
		default:
			Console.Error.WriteLine($"Unknown argument: {args[i]}");
			return 1;
	}
}

if (!File.Exists(source))
{
	Console.Error.WriteLine($"SQLite file not found: {Path.GetFullPath(source)}");
	return 1;
}

target ??= ReadConnectionString("appsettings.json");
if (string.IsNullOrWhiteSpace(target))
{
	Console.Error.WriteLine("No target connection string. Pass --target or run from the repo root so appsettings.json is found.");
	return 1;
}

Console.WriteLine($"Source: {Path.GetFullPath(source)}");
var safeTarget = new SqlConnectionStringBuilder(target);
safeTarget.Remove("Password");
Console.WriteLine($"Target: {safeTarget.ConnectionString}");

using var src = new SqliteConnection($"Data Source={source};Mode=ReadOnly");
src.Open();

using var dst = new SqlConnection(target);
dst.Open();
using var tx = dst.BeginTransaction();

try
{
	// Preflight: target tables must exist, and be empty unless --replace.
	var existing = new Dictionary<string, int>();
	foreach (var t in tables)
	{
		using var cmd = new SqlCommand($"SELECT COUNT(*) FROM [{t}]", dst, tx);
		existing[t] = (int)cmd.ExecuteScalar();
	}

	int existingTotal = existing.Values.Sum();
	if (existingTotal > 0)
	{
		if (!replace)
		{
			Console.Error.WriteLine($"Target already has {existingTotal} row(s) (probably the seed data). Re-run with --replace to clear them first.");
			return 1;
		}

		foreach (var t in tables.Reverse())
		{
			using var del = new SqlCommand($"DELETE FROM [{t}]", dst, tx);
			int n = del.ExecuteNonQuery();
			if (n > 0) Console.WriteLine($"  cleared {t}: {n}");
		}
	}

	// Old data can break the foreign keys until it is repaired below.
	foreach (var t in tables)
	{
		using var off = new SqlCommand($"ALTER TABLE [{t}] NOCHECK CONSTRAINT ALL", dst, tx);
		off.ExecuteNonQuery();
	}

	foreach (var t in tables)
	{
		int copied = CopyTable(t, src, dst, tx);
		Console.WriteLine($"  {t,-14} {copied,6} row(s)");
	}

	// Verify counts before committing.
	foreach (var t in tables)
	{
		using var s = src.CreateCommand();
		s.CommandText = $"SELECT COUNT(*) FROM \"{t}\"";
		long srcCount = (long)s.ExecuteScalar()!;

		using var d = new SqlCommand($"SELECT COUNT(*) FROM [{t}]", dst, tx);
		int dstCount = (int)d.ExecuteScalar();

		if (srcCount != dstCount)
			throw new Exception($"Row count mismatch on {t}: source {srcCount}, target {dstCount}");
	}

	Console.WriteLine("  Row counts match the source.");

	using (var repair = new SqlCommand(Repair.Sql, dst, tx))
	using (var reader = repair.ExecuteReader())
	{
		while (reader.Read())
			if (reader.GetInt32(1) > 0)
				Console.WriteLine($"  repaired: {reader.GetString(0)}: {reader.GetInt32(1)}");
	}

	// Re-enable every foreign key and validate all existing rows against it.
	foreach (var t in tables)
	{
		using var on = new SqlCommand($"ALTER TABLE [{t}] WITH CHECK CHECK CONSTRAINT ALL", dst, tx);
		on.ExecuteNonQuery();
	}

	tx.Commit();
	Console.WriteLine("Done. Foreign keys validated; transaction committed.");
	return 0;
}
catch (Exception ex)
{
	tx.Rollback();
	Console.Error.WriteLine($"Failed, rolled back. {ex.Message}");
	return 1;
}

static int CopyTable(string table, SqliteConnection src, SqlConnection dst, SqlTransaction tx)
{
	// Destination column types drive the conversion of SQLite's TEXT/INTEGER values.
	var destTypes = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
	using (var schemaCmd = new SqlCommand($"SELECT TOP 0 * FROM [{table}]", dst, tx))
	using (var schemaReader = schemaCmd.ExecuteReader(CommandBehavior.SchemaOnly))
	{
		for (int i = 0; i < schemaReader.FieldCount; i++)
			destTypes[schemaReader.GetName(i)] = schemaReader.GetFieldType(i);
	}

	using var read = src.CreateCommand();
	read.CommandText = $"SELECT * FROM \"{table}\"";
	using var reader = read.ExecuteReader();

	var columns = new List<(int Ordinal, string Name, Type Type)>();
	for (int i = 0; i < reader.FieldCount; i++)
	{
		string name = reader.GetName(i);
		if (destTypes.TryGetValue(name, out var type))
			columns.Add((i, name, type));
		else
			Console.WriteLine($"  warning: {table}.{name} has no matching target column; skipped");
	}

	var data = new DataTable(table);
	foreach (var c in columns)
		data.Columns.Add(c.Name, c.Type);

	while (reader.Read())
	{
		var row = data.NewRow();
		foreach (var c in columns)
		{
			try
			{
				row[c.Name] = ConvertValue(reader.GetValue(c.Ordinal), c.Type);
			}
			catch (Exception ex)
			{
				throw new Exception($"{table}.{c.Name}: cannot convert '{reader.GetValue(c.Ordinal)}' to {c.Type.Name} ({ex.Message})");
			}
		}
		data.Rows.Add(row);
	}

	if (data.Rows.Count == 0) return 0;

	using var bulk = new SqlBulkCopy(dst, SqlBulkCopyOptions.Default, tx)
	{
		DestinationTableName = $"[{table}]",
	};
	foreach (var c in columns)
		bulk.ColumnMappings.Add(c.Name, c.Name);
	bulk.WriteToServer(data);

	return data.Rows.Count;
}

static object ConvertValue(object value, Type type)
{
	if (value is DBNull) return DBNull.Value;

	if (type == typeof(Guid))
		return value is byte[] b ? new Guid(b) : Guid.Parse((string)value);
	if (type == typeof(bool))
		return value is string s ? s is "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase) : Convert.ToInt64(value) != 0;
	if (type == typeof(DateTime))
		return value is string ds ? DateTime.Parse(ds, CultureInfo.InvariantCulture, DateTimeStyles.None) : value;
	if (type == typeof(DateTimeOffset))
		return DateTimeOffset.Parse((string)value, CultureInfo.InvariantCulture);
	if (type == typeof(TimeSpan))
		return TimeSpan.Parse((string)value, CultureInfo.InvariantCulture);
	if (type == typeof(byte[]) || type == typeof(string))
		return value is string || value is byte[] ? value : Convert.ToString(value, CultureInfo.InvariantCulture)!;

	return Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
}

static string? ReadConnectionString(string path)
{
	if (!File.Exists(path)) return null;
	using var doc = JsonDocument.Parse(File.ReadAllText(path),
		new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
	return doc.RootElement.TryGetProperty("ConnectionStrings", out var cs)
		&& cs.TryGetProperty("DefaultConnection", out var dc) ? dc.GetString() : null;
}

// Same repairs as Database/Migrations/0002, for data copied in from an old SQLite file.
// Returns one row per repair: (what, rows affected).
static class Repair
{
	public const string Sql = """
		SET NOCOUNT ON;
		DECLARE @r TABLE (What nvarchar(100), N int);

		UPDATE b SET SiteId = p.SiteId
		FROM dbo.CMSBlocks b
		CROSS APPLY (SELECT TOP 1 pg.SiteId FROM dbo.CMSPageBlocks pb
		             JOIN dbo.CMSPages pg ON pg.PageId = pb.PageId
		             WHERE pb.BlockId = b.BlockId) p
		WHERE NOT EXISTS (SELECT 1 FROM dbo.CMSSites s WHERE s.SiteId = b.SiteId);
		INSERT @r VALUES (N'blocks given their page''s SiteId', @@ROWCOUNT);

		DELETE pb FROM dbo.CMSPageBlocks pb
		WHERE NOT EXISTS (SELECT 1 FROM dbo.CMSPages p WHERE p.PageId = pb.PageId)
		   OR NOT EXISTS (SELECT 1 FROM dbo.CMSBlocks b WHERE b.BlockId = pb.BlockId);
		INSERT @r VALUES (N'page placements of missing pages/blocks removed', @@ROWCOUNT);

		DELETE i FROM dbo.CMSItems i
		WHERE i.BlockId IN (SELECT b.BlockId FROM dbo.CMSBlocks b
		                    WHERE NOT EXISTS (SELECT 1 FROM dbo.CMSSites s WHERE s.SiteId = b.SiteId));
		DELETE b FROM dbo.CMSBlocks b
		WHERE NOT EXISTS (SELECT 1 FROM dbo.CMSSites s WHERE s.SiteId = b.SiteId);
		INSERT @r VALUES (N'unreachable blocks (no site, no page) removed', @@ROWCOUNT);

		DELETE i FROM dbo.CMSItems i
		WHERE NOT EXISTS (SELECT 1 FROM dbo.CMSBlocks b WHERE b.BlockId = i.BlockId);
		INSERT @r VALUES (N'items of missing blocks removed', @@ROWCOUNT);

		SELECT What, N FROM @r;
		""";
}
