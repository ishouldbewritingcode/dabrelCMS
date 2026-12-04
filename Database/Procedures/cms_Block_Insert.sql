-- Creates a block and, when @PageId is given, places it on that page.
CREATE OR ALTER PROCEDURE dbo.cms_Block_Insert
	@BlockId uniqueidentifier, @SiteId uniqueidentifier, @BlockType nvarchar(max), @Title1 nvarchar(max),
	@PageId uniqueidentifier = NULL, @PageBlockId uniqueidentifier = NULL
AS
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
	INSERT dbo.CMSBlocks (BlockId, SiteId, BlockType, Title1)
	VALUES (@BlockId, @SiteId, @BlockType, @Title1);

	IF @PageId IS NOT NULL
		INSERT dbo.CMSPageBlocks (PageBlockID, Sort, PageId, BlockId)
		VALUES (@PageBlockId, 0, @PageId, @BlockId);
COMMIT;
