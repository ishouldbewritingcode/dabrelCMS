CREATE OR ALTER PROCEDURE dbo.cms_Site_Update
	@SiteId uniqueidentifier, @Name nvarchar(max), @Design nvarchar(max), @Title nvarchar(max), @SubTitle nvarchar(max),
	@Footer1 nvarchar(max), @Footer2 nvarchar(max), @Footer3 nvarchar(max), @Footer4 nvarchar(max),
	@MetaDescription nvarchar(max), @MetaImagePath nvarchar(max), @OnAllPages nvarchar(max), @BodyTop nvarchar(max),
	@BodyBottom nvarchar(max), @ImageFileName nvarchar(max), @Created datetime2, @FaviconUrl nvarchar(max)
AS
SET NOCOUNT ON;
UPDATE dbo.CMSSites SET
	Name = @Name, Design = @Design, Title = @Title, SubTitle = @SubTitle,
	Footer1 = @Footer1, Footer2 = @Footer2, Footer3 = @Footer3, Footer4 = @Footer4,
	MetaDescription = @MetaDescription, MetaImagePath = @MetaImagePath, OnAllPages = @OnAllPages,
	BodyTop = @BodyTop, BodyBottom = @BodyBottom, ImageFileName = @ImageFileName, Created = @Created, FaviconUrl = @FaviconUrl
WHERE SiteId = @SiteId;
