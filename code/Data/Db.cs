using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;

namespace dabrelCMS.data
{
	/// <summary>
	/// Thin wrapper over Dapper. Every database call in the CMS goes through a stored procedure;
	/// pass a connection and transaction when several calls must succeed or fail together.
	/// </summary>
	internal static class Db
	{
		internal static SqlConnection Open()
		{
			var connection = new SqlConnection(CMSConfig.ConStr);
			connection.Open();
			return connection;
		}

		internal static List<T> Query<T>(string procedure, object? args = null)
		{
			using var connection = new SqlConnection(CMSConfig.ConStr);
			return connection.Query<T>(procedure, args, commandType: CommandType.StoredProcedure).AsList();
		}

		internal static T? QueryFirst<T>(string procedure, object? args = null)
		{
			using var connection = new SqlConnection(CMSConfig.ConStr);
			return connection.QueryFirstOrDefault<T>(procedure, args, commandType: CommandType.StoredProcedure);
		}

		internal static T? Scalar<T>(string procedure, object? args = null)
		{
			using var connection = new SqlConnection(CMSConfig.ConStr);
			return connection.ExecuteScalar<T>(procedure, args, commandType: CommandType.StoredProcedure);
		}

		internal static void Execute(string procedure, object? args = null, IDbConnection? connection = null, IDbTransaction? transaction = null)
		{
			if (connection != null)
			{
				connection.Execute(procedure, args, transaction, commandType: CommandType.StoredProcedure);
				return;
			}

			using var owned = new SqlConnection(CMSConfig.ConStr);
			owned.Execute(procedure, args, commandType: CommandType.StoredProcedure);
		}
	}
}
