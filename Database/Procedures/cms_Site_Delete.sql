-- Returns 1 if the site was deleted, 0 if it still has pages (they must be removed first).
-- Removes the site's URLs, users, file records and blocks (with their items) along with it.
CREATE OR ALTER PROCEDURE dbo.cms_Site_Delete
	@SiteId uniqueidentifier
AS
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF EXISTS (SELECT 1 FROM dbo.CMSPages WHERE SiteId = @SiteId)
BEGIN
	SELECT CAST(0 AS bit);
	RETURN;
END

BEGIN TRANSACTION;
	DELETE i FROM dbo.CMSItems i JOIN dbo.CMSBlocks b ON b.BlockId = i.BlockId WHERE b.SiteId = @SiteId;
	DELETE pb FROM dbo.CMSPageBlocks pb JOIN dbo.CMSBlocks b ON b.BlockId = pb.BlockId WHERE b.SiteId = @SiteId;
	DELETE dbo.CMSBlocks   WHERE SiteId = @SiteId;
	DELETE dbo.CMSFiles    WHERE SiteId = @SiteId;
	DELETE dbo.CMSUsers    WHERE SiteId = @SiteId;
	DELETE dbo.CMSSiteUrls WHERE SiteId = @SiteId;
	DELETE dbo.CMSSites    WHERE SiteId = @SiteId;
COMMIT;
SELECT CAST(1 AS bit);
