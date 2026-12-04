CREATE OR ALTER PROCEDURE dbo.cms_Site_Insert
	@SiteId uniqueidentifier, @Name nvarchar(max), @Design nvarchar(max), @Title nvarchar(max), @SubTitle nvarchar(max),
	@Footer1 nvarchar(max), @Footer2 nvarchar(max), @Footer3 nvarchar(max), @Footer4 nvarchar(max),
	@MetaDescription nvarchar(max), @MetaImagePath nvarchar(max), @OnAllPages nvarchar(max), @BodyTop nvarchar(max),
	@BodyBottom nvarchar(max), @ImageFileName nvarchar(max), @Created datetime2, @FaviconUrl nvarchar(max)
AS
SET NOCOUNT ON;
INSERT dbo.CMSSites (SiteId, Name, Design, Title, SubTitle, Footer1, Footer2, Footer3, Footer4, MetaDescription, MetaImagePath,
	OnAllPages, BodyTop, BodyBottom, ImageFileName, Created, FaviconUrl)
VALUES (@SiteId, @Name, @Design, @Title, @SubTitle, @Footer1, @Footer2, @Footer3, @Footer4, @MetaDescription, @MetaImagePath,
	@OnAllPages, @BodyTop, @BodyBottom, @ImageFileName, @Created, @FaviconUrl);
