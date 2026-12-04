CREATE OR ALTER PROCEDURE dbo.cms_User_Update
	@UserId uniqueidentifier, @SiteId uniqueidentifier, @Provider nvarchar(max), @NameIdentifier nvarchar(max),
	@Email nvarchar(max), @Password nvarchar(max), @Salt int, @FirstName nvarchar(max), @LastName nvarchar(max),
	@Mobile nvarchar(max), @Roles nvarchar(max), @TotpSecret nvarchar(max)
AS
SET NOCOUNT ON;
UPDATE dbo.CMSUsers SET
	SiteId = @SiteId, Provider = @Provider, NameIdentifier = @NameIdentifier, Email = @Email, Password = @Password,
	Salt = @Salt, FirstName = @FirstName, LastName = @LastName, Mobile = @Mobile, Roles = @Roles, TotpSecret = @TotpSecret
WHERE UserId = @UserId;
