CREATE OR ALTER PROCEDURE dbo.cms_Item_Delete
	@ItemId uniqueidentifier
AS
SET NOCOUNT ON;
DELETE dbo.CMSItems WHERE ItemId = @ItemId;
