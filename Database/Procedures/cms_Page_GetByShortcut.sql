-- Shortcuts are only unique within a site, so the site is always part of the lookup.
CREATE OR ALTER PROCEDURE dbo.cms_Page_GetByShortcut
	@SiteId uniqueidentifier, @Shortcut nvarchar(450), @OnlyPublished bit = 0
AS
SET NOCOUNT ON;
SELECT TOP 1 PageId, ParentId, Sort, SiteId, isOn, isPrivate, isHidden, Shortcut, Tags, NavTitle, Title, Summary, HeroImage
FROM dbo.CMSPages
WHERE SiteId = @SiteId
	AND Shortcut = @Shortcut
	AND (@OnlyPublished = 0 OR isOn = 1)
ORDER BY Sort, PageId;
