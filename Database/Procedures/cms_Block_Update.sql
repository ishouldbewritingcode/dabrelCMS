-- Writes every column of a block. SiteId is matched, never changed, so a block can't move between sites.
CREATE OR ALTER PROCEDURE dbo.cms_Block_Update
	@BlockId uniqueidentifier, @SiteId uniqueidentifier, @BlockType nvarchar(max), @Status nvarchar(max),
	@Title1 nvarchar(max), @Title2 nvarchar(max), @Data nvarchar(max), @Tags nvarchar(max)
AS
SET NOCOUNT ON;
UPDATE dbo.CMSBlocks
SET BlockType = @BlockType, Status = @Status, Title1 = @Title1, Title2 = @Title2, Data = @Data, Tags = @Tags
WHERE BlockId = @BlockId AND SiteId = @SiteId;
