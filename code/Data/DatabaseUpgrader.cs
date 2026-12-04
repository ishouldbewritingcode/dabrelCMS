using DbUp;
using DbUp.Engine.Output;
using DbUp.Helpers;
using System.Globalization;
using System.Reflection;

namespace dabrelCMS.data
{
	/// <summary>
	/// Brings the database up to date at startup using the SQL scripts embedded from the Database folder.
	///   Database/Migrations: schema changes, each run once and recorded in dbo.SchemaVersions.
	///   Database/Procedures: stored procedures (CREATE OR ALTER), re-applied on every startup.
	/// </summary>
	internal static class DatabaseUpgrader
	{
		private static readonly Serilog.ILogger _log = Serilog.Log.ForContext(typeof(DatabaseUpgrader));

		private const string MigrationsPrefix = "dabrelCMS.Database.Migrations.";
		private const string ProceduresPrefix = "dabrelCMS.Database.Procedures.";

		/// <summary>Returns false if any script failed; the error has already been logged.</summary>
		internal static bool Upgrade(string connectionString)
		{
			Assembly assembly = typeof(DatabaseUpgrader).Assembly;
			var dbupLog = new SerilogUpgradeLog();

			EnsureDatabase.For.SqlDatabase(connectionString, dbupLog);

			var migrations = DeployChanges.To
				.SqlDatabase(connectionString)
				.WithScriptsEmbeddedInAssembly(assembly, name => name.StartsWith(MigrationsPrefix, StringComparison.Ordinal))
				.WithTransactionPerScript()
				.LogTo(dbupLog)
				.Build();

			var result = migrations.PerformUpgrade();
			if (!result.Successful)
			{
				_log.Fatal(result.Error, "Database migration failed in script {Script}", result.ErrorScript?.Name);
				return false;
			}

			var procedures = DeployChanges.To
				.SqlDatabase(connectionString)
				.WithScriptsEmbeddedInAssembly(assembly, name => name.StartsWith(ProceduresPrefix, StringComparison.Ordinal))
				.JournalTo(new NullJournal())
				.WithTransaction()
				.LogTo(new QuietUpgradeLog(dbupLog))
				.Build();

			result = procedures.PerformUpgrade();
			if (!result.Successful)
			{
				_log.Fatal(result.Error, "Stored procedure deployment failed in script {Script}", result.ErrorScript?.Name);
				return false;
			}

			_log.Information("Database is up to date ({ProcedureCount} stored procedures applied)", result.Scripts.Count());
			return true;
		}

		/// <summary>Routes DbUp output to Serilog.</summary>
		private sealed class SerilogUpgradeLog : IUpgradeLog
		{
			public void LogTrace(string format, params object[] args) => _log.Verbose("{DbUp}", Format(format, args));
			public void LogDebug(string format, params object[] args) => _log.Debug("{DbUp}", Format(format, args));
			public void LogInformation(string format, params object[] args) => _log.Information("{DbUp}", Format(format, args));
			public void LogWarning(string format, params object[] args) => _log.Warning("{DbUp}", Format(format, args));
			public void LogError(string format, params object[] args) => _log.Error("{DbUp}", Format(format, args));
			public void LogError(Exception ex, string format, params object[] args) => _log.Error(ex, "{DbUp}", Format(format, args));

			private static string Format(string format, object[] args)
			{
				try { return args.Length == 0 ? format : string.Format(CultureInfo.InvariantCulture, format, args); }
				catch (FormatException) { return format; }
			}
		}

		/// <summary>The procedures are re-applied every startup; keep their per-script chatter at Debug.</summary>
		private sealed class QuietUpgradeLog(IUpgradeLog inner) : IUpgradeLog
		{
			public void LogTrace(string format, params object[] args) => inner.LogTrace(format, args);
			public void LogDebug(string format, params object[] args) => inner.LogDebug(format, args);
			public void LogInformation(string format, params object[] args) => inner.LogDebug(format, args);
			public void LogWarning(string format, params object[] args) => inner.LogWarning(format, args);
			public void LogError(string format, params object[] args) => inner.LogError(format, args);
			public void LogError(Exception ex, string format, params object[] args) => inner.LogError(ex, format, args);
		}
	}
}
