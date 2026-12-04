CREATE OR ALTER PROCEDURE dbo.cms_SiteUrl_GetPrimary
	@SiteId uniqueidentifier
AS
SET NOCOUNT ON;
SELECT TOP 1 SiteUrlId, SiteId, Url, [Primary]
FROM dbo.CMSSiteUrls
WHERE SiteId = @SiteId AND [Primary] = 1;
