-- Published pages in one site whose own text, or any item in one of their blocks, contains the search text.
CREATE OR ALTER PROCEDURE dbo.cms_Page_Search
	@SiteId uniqueidentifier, @SearchText nvarchar(400)
AS
SET NOCOUNT ON;
-- Treat the search text literally: escape LIKE wildcards with ! as the escape character.
DECLARE @pattern nvarchar(1000) = N'%' +
	REPLACE(REPLACE(REPLACE(REPLACE(@SearchText, N'!', N'!!'), N'%', N'!%'), N'_', N'!_'), N'[', N'![') + N'%';

SELECT p.PageId, p.ParentId, p.Sort, p.SiteId, p.isOn, p.isPrivate, p.isHidden, p.Shortcut, p.Tags,
	p.NavTitle, p.Title, p.Summary, p.HeroImage
FROM dbo.CMSPages p
WHERE p.SiteId = @SiteId
	AND p.isOn = 1
	AND (
		p.Shortcut LIKE @pattern ESCAPE N'!'
		OR p.Title LIKE @pattern ESCAPE N'!'
		OR p.Tags LIKE @pattern ESCAPE N'!'
		OR p.Summary LIKE @pattern ESCAPE N'!'
		OR EXISTS (
			SELECT 1
			FROM dbo.CMSPageBlocks pb
			JOIN dbo.CMSItems i ON i.BlockId = pb.BlockId
			WHERE pb.PageId = p.PageId
				AND (i.Title1 LIKE @pattern ESCAPE N'!'
					OR i.Title2 LIKE @pattern ESCAPE N'!'
					OR i.Data LIKE @pattern ESCAPE N'!')));
