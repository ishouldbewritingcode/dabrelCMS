-- Adds an item at the end of its block (Sort = current max + 1).
CREATE OR ALTER PROCEDURE dbo.cms_Item_Insert
	@ItemId uniqueidentifier, @BlockId uniqueidentifier, @ItemType nvarchar(max), @Status nvarchar(max),
	@Position nvarchar(max), @Start datetime2, @End datetime2, @Shortcut nvarchar(max),
	@Title1 nvarchar(max), @Title2 nvarchar(max), @Data nvarchar(max), @Tags nvarchar(max)
AS
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
	DECLARE @Sort int = ISNULL((SELECT MAX(Sort) FROM dbo.CMSItems WITH (UPDLOCK, HOLDLOCK) WHERE BlockId = @BlockId), 0) + 1;
	INSERT dbo.CMSItems (ItemId, BlockId, Sort, ItemType, Status, Position, Start, [End], Shortcut, Title1, Title2, Data, Tags)
	VALUES (@ItemId, @BlockId, @Sort, @ItemType, @Status, @Position, @Start, @End, @Shortcut, @Title1, @Title2, @Data, @Tags);
COMMIT;
