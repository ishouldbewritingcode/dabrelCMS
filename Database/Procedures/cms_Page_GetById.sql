CREATE OR ALTER PROCEDURE dbo.cms_Page_GetById
	@PageId uniqueidentifier
AS
SET NOCOUNT ON;
SELECT PageId, ParentId, Sort, SiteId, isOn, isPrivate, isHidden, Shortcut, Tags, NavTitle, Title, Summary, HeroImage
FROM dbo.CMSPages
WHERE PageId = @PageId;
