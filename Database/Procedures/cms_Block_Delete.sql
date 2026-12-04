-- Deletes a block together with its items and every page placement.
CREATE OR ALTER PROCEDURE dbo.cms_Block_Delete
	@BlockId uniqueidentifier
AS
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
	DELETE dbo.CMSItems WHERE BlockId = @BlockId;
	DELETE dbo.CMSPageBlocks WHERE BlockId = @BlockId;
	DELETE dbo.CMSBlocks WHERE BlockId = @BlockId;
COMMIT;
