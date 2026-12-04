namespace dabrelCMS.data
{
	internal static class UserData
	{
		internal static CMSUser? GetById(Guid userId) =>
			Db.QueryFirst<CMSUser>("cms_User_GetById", new { UserId = userId });

		internal static CMSUser? GetByEmail(Guid siteId, string email) =>
			Db.QueryFirst<CMSUser>("cms_User_GetByEmail", new { SiteId = siteId, Email = email });

		/// <summary>Writes every column of the user.</summary>
		internal static void Update(CMSUser user) =>
			// Listed explicitly: CMSUser.RoleList is a computed property, not a column.
			Db.Execute("cms_User_Update", new
			{
				user.UserId,
				user.SiteId,
				user.Provider,
				user.NameIdentifier,
				user.Email,
				user.Password,
				user.Salt,
				user.FirstName,
				user.LastName,
				user.Mobile,
				user.Roles,
				user.TotpSecret
			});
	}

	internal static class FileData
	{
		internal static void Insert(CMSFile file) =>
			// Listed explicitly: CMSFile.Temp is a working value, not a column.
			Db.Execute("cms_File_Insert", new
			{
				file.FileId,
				file.SiteId,
				file.Filename,
				file.Status,
				file.Text,
				file.Tags
			});
	}
}
