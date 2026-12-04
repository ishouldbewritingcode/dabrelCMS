CREATE OR ALTER PROCEDURE dbo.cms_File_Insert
	@FileId uniqueidentifier, @SiteId uniqueidentifier, @Filename nvarchar(max),
	@Status nvarchar(max), @Text nvarchar(max), @Tags nvarchar(max)
AS
SET NOCOUNT ON;
INSERT dbo.CMSFiles (FileId, SiteId, Filename, Status, Text, Tags)
VALUES (@FileId, @SiteId, @Filename, @Status, @Text, @Tags);
