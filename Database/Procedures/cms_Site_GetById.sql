CREATE OR ALTER PROCEDURE dbo.cms_Site_GetById
	@SiteId uniqueidentifier
AS
SET NOCOUNT ON;
SELECT SiteId, Name, Design, Title, SubTitle, Footer1, Footer2, Footer3, Footer4, MetaDescription, MetaImagePath,
	OnAllPages, BodyTop, BodyBottom, ImageFileName, Created, FaviconUrl
FROM dbo.CMSSites
WHERE SiteId = @SiteId;
