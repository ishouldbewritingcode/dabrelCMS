CREATE OR ALTER PROCEDURE dbo.cms_Item_GetById
	@ItemId uniqueidentifier
AS
SET NOCOUNT ON;
SELECT ItemId, BlockId, Sort, ItemType, Status, Position, Start, [End], Shortcut, Title1, Title2, Data, Tags
FROM dbo.CMSItems
WHERE ItemId = @ItemId;
