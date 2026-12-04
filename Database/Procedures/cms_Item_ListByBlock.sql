-- Every item in a block for the admin editor, highest Sort first.
CREATE OR ALTER PROCEDURE dbo.cms_Item_ListByBlock
	@BlockId uniqueidentifier
AS
SET NOCOUNT ON;
SELECT ItemId, BlockId, Sort, ItemType, Status, Position, Start, [End], Shortcut, Title1, Title2, Data, Tags
FROM dbo.CMSItems
WHERE BlockId = @BlockId
ORDER BY Sort DESC;
