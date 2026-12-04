CREATE OR ALTER PROCEDURE dbo.cms_Item_Update
	@ItemId uniqueidentifier, @BlockId uniqueidentifier, @Sort int, @ItemType nvarchar(max), @Status nvarchar(max),
	@Position nvarchar(max), @Start datetime2, @End datetime2, @Shortcut nvarchar(max),
	@Title1 nvarchar(max), @Title2 nvarchar(max), @Data nvarchar(max), @Tags nvarchar(max)
AS
SET NOCOUNT ON;
UPDATE dbo.CMSItems SET
	BlockId = @BlockId, Sort = @Sort, ItemType = @ItemType, Status = @Status, Position = @Position,
	Start = @Start, [End] = @End, Shortcut = @Shortcut, Title1 = @Title1, Title2 = @Title2, Data = @Data, Tags = @Tags
WHERE ItemId = @ItemId;
