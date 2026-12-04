CREATE OR ALTER PROCEDURE dbo.cms_User_GetById
	@UserId uniqueidentifier
AS
SET NOCOUNT ON;
SELECT UserId, SiteId, Provider, NameIdentifier, Email, Password, Salt, FirstName, LastName, Mobile, Roles, TotpSecret
FROM dbo.CMSUsers
WHERE UserId = @UserId;
