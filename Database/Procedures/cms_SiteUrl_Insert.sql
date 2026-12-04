-- Adding a primary URL demotes the site's existing primary URL.
CREATE OR ALTER PROCEDURE dbo.cms_SiteUrl_Insert
	@SiteUrlId uniqueidentifier, @SiteId uniqueidentifier, @Url nvarchar(max), @Primary bit
AS
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
	IF @Primary = 1
		UPDATE dbo.CMSSiteUrls SET [Primary] = 0 WHERE SiteId = @SiteId AND [Primary] = 1;
	INSERT dbo.CMSSiteUrls (SiteUrlId, SiteId, Url, [Primary])
	VALUES (@SiteUrlId, @SiteId, @Url, @Primary);
COMMIT;
