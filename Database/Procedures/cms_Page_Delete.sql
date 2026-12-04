-- Removes the page and its block placements. The blocks themselves are kept so they can be reused.
CREATE OR ALTER PROCEDURE dbo.cms_Page_Delete
	@PageId uniqueidentifier
AS
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
	DELETE dbo.CMSPageBlocks WHERE PageId = @PageId;
	DELETE dbo.CMSPages WHERE PageId = @PageId;
COMMIT;
