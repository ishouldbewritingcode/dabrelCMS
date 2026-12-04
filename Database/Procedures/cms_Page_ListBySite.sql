CREATE OR ALTER PROCEDURE dbo.cms_Page_ListBySite
	@SiteId uniqueidentifier
AS
SET NOCOUNT ON;
SELECT PageId, ParentId, Sort, SiteId, isOn, isPrivate, isHidden, Shortcut, Tags, NavTitle, Title, Summary, HeroImage
FROM dbo.CMSPages
WHERE SiteId = @SiteId
ORDER BY ParentId, Sort;
