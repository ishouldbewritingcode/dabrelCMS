-- The newest items in a block for the public site.
CREATE OR ALTER PROCEDURE dbo.cms_Item_ListRecentByBlock
	@BlockId uniqueidentifier, @Top int = 5
AS
SET NOCOUNT ON;
SELECT TOP (@Top) ItemId, BlockId, Sort, ItemType, Status, Position, Start, [End], Shortcut, Title1, Title2, Data, Tags
FROM dbo.CMSItems
WHERE BlockId = @BlockId
ORDER BY Start DESC;
