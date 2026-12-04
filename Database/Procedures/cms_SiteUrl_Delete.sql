CREATE OR ALTER PROCEDURE dbo.cms_SiteUrl_Delete
	@SiteUrlId uniqueidentifier
AS
SET NOCOUNT ON;
DELETE dbo.CMSSiteUrls WHERE SiteUrlId = @SiteUrlId;
