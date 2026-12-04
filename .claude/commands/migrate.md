Add a database schema change to dabrelCMS. The database is SQL Server (connection string `DefaultConnection` in `appsettings.json`); schema changes are DbUp scripts applied automatically at app startup.

The change to make: $ARGUMENTS

Steps:
1. If no change was described in $ARGUMENTS, ask the user what schema change they want before proceeding.
2. Find the highest-numbered script in `Database/Migrations/` and create the next one, e.g. `0003_AddUserRole.sql` (4-digit number, PascalCase description). Never edit a script that has already been applied; DbUp records each one in `dbo.SchemaVersions` and will not run it again.
3. Write plain T-SQL. Guard statements that might partially exist (`IF COL_LENGTH(...) IS NULL`, `IF OBJECT_ID(...) IS NULL`) so the script is safe on any database.
4. If the change affects stored procedures, update the matching files in `Database/Procedures/` (each is a single `CREATE OR ALTER PROCEDURE`); they are re-applied on every startup. Update the model in `models/` and the data class in `code/Data/` to match.
5. Run `dotnet build`, then start the app and confirm the log shows the new script executing and "Database is up to date".

Important: never drop tables, delete data, or delete existing migration scripts without explicit user confirmation.
