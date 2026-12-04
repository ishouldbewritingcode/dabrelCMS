CREATE OR ALTER PROCEDURE dbo.cms_SiteUrl_ListAll
AS
SET NOCOUNT ON;
SELECT SiteUrlId, SiteId, Url, [Primary]
FROM dbo.CMSSiteUrls
ORDER BY [Primary] DESC, Url;
