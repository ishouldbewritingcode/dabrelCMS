CREATE OR ALTER PROCEDURE dbo.cms_SiteUrl_GetByUrl
	@Url nvarchar(450)
AS
SET NOCOUNT ON;
SELECT TOP 1 SiteUrlId, SiteId, Url, [Primary]
FROM dbo.CMSSiteUrls
WHERE Url = @Url;
