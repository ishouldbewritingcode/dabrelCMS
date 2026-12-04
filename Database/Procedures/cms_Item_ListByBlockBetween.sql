-- Items in a block that overlap a date range, earliest first (events lists and calendars).
-- An item overlaps when it ends (or, with no End, starts) on or after @From and starts before @To.
-- @To NULL means no upper limit. Items without a Start are left out.
CREATE OR ALTER PROCEDURE dbo.cms_Item_ListByBlockBetween
	@BlockId uniqueidentifier, @From datetime2, @To datetime2 = NULL
AS
SET NOCOUNT ON;
SELECT ItemId, BlockId, Sort, ItemType, Status, Position, Start, [End], Shortcut, Title1, Title2, Data, Tags
FROM dbo.CMSItems
WHERE BlockId = @BlockId
  AND Start IS NOT NULL
  AND ISNULL([End], Start) >= @From
  AND (@To IS NULL OR Start < @To)
ORDER BY Start, Sort;
