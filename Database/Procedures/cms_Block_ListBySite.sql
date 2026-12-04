CREATE OR ALTER PROCEDURE dbo.cms_Block_ListBySite
	@SiteId uniqueidentifier
AS
SET NOCOUNT ON;
SELECT BlockId, SiteId, BlockType, Status, Title1, Title2, Data, Tags
FROM dbo.CMSBlocks
WHERE SiteId = @SiteId
ORDER BY Title1;
