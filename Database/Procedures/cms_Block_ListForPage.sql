-- The blocks placed on a page, in display order. Block columns come first, then the
-- placement columns starting at PageBlockID (the Dapper multi-map split point).
CREATE OR ALTER PROCEDURE dbo.cms_Block_ListForPage
	@PageId uniqueidentifier
AS
SET NOCOUNT ON;
SELECT b.BlockId, b.SiteId, b.BlockType, b.Status, b.Title1, b.Title2, b.Data, b.Tags,
	pb.PageBlockID, pb.Sort, pb.PageId, pb.BlockId, pb.Position, pb.AltTitle, pb.AltSubtitle
FROM dbo.CMSPageBlocks pb
JOIN dbo.CMSBlocks b ON b.BlockId = pb.BlockId
WHERE pb.PageId = @PageId
ORDER BY pb.Sort, pb.PageBlockID;
