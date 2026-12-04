-- The page a block sits on (used to redirect back after editing the block or its items).
CREATE OR ALTER PROCEDURE dbo.cms_Page_GetFirstForBlock
	@BlockId uniqueidentifier
AS
SET NOCOUNT ON;
SELECT TOP 1 p.PageId, p.ParentId, p.Sort, p.SiteId, p.isOn, p.isPrivate, p.isHidden, p.Shortcut, p.Tags,
	p.NavTitle, p.Title, p.Summary, p.HeroImage
FROM dbo.CMSPageBlocks pb
JOIN dbo.CMSPages p ON p.PageId = pb.PageId
WHERE pb.BlockId = @BlockId
ORDER BY pb.Sort, pb.PageBlockID;
