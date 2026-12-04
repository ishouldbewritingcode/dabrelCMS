CREATE OR ALTER PROCEDURE dbo.cms_User_GetByEmail
	@SiteId uniqueidentifier, @Email nvarchar(450)
AS
SET NOCOUNT ON;
SELECT TOP 1 UserId, SiteId, Provider, NameIdentifier, Email, Password, Salt, FirstName, LastName, Mobile, Roles, TotpSecret
FROM dbo.CMSUsers
WHERE SiteId = @SiteId AND Email = @Email;
