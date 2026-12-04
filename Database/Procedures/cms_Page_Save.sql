-- Insert or update a page, writing every column.
CREATE OR ALTER PROCEDURE dbo.cms_Page_Save
	@PageId uniqueidentifier, @ParentId uniqueidentifier, @Sort int, @SiteId uniqueidentifier,
	@isOn bit, @isPrivate bit, @isHidden bit, @Shortcut nvarchar(max), @Tags nvarchar(max),
	@NavTitle nvarchar(max), @Title nvarchar(max), @Summary nvarchar(max), @HeroImage nvarchar(max)
AS
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
	UPDATE dbo.CMSPages WITH (UPDLOCK, HOLDLOCK) SET
		ParentId = @ParentId, Sort = @Sort, SiteId = @SiteId, isOn = @isOn, isPrivate = @isPrivate, isHidden = @isHidden,
		Shortcut = @Shortcut, Tags = @Tags, NavTitle = @NavTitle, Title = @Title, Summary = @Summary, HeroImage = @HeroImage
	WHERE PageId = @PageId;

	IF @@ROWCOUNT = 0
		INSERT dbo.CMSPages (PageId, ParentId, Sort, SiteId, isOn, isPrivate, isHidden, Shortcut, Tags, NavTitle, Title, Summary, HeroImage)
		VALUES (@PageId, @ParentId, @Sort, @SiteId, @isOn, @isPrivate, @isHidden, @Shortcut, @Tags, @NavTitle, @Title, @Summary, @HeroImage);
COMMIT;
