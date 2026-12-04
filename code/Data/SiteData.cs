using System.Data;

namespace dabrelCMS.data
{
	internal static class SiteData
	{
		internal static CMSSite? GetById(Guid siteId) =>
			Db.QueryFirst<CMSSite>("cms_Site_GetById", new { SiteId = siteId });

		internal static List<CMSSite> ListAll() =>
			Db.Query<CMSSite>("cms_Site_ListAll");

		internal static void Update(CMSSite site) =>
			Db.Execute("cms_Site_Update", site);

		/// <summary>Creates a site with its primary URL and home page in one transaction.</summary>
		internal static void Create(CMSSite site, CMSSiteUrl url, CMSPage homePage)
		{
			using var connection = Db.Open();
			using var transaction = connection.BeginTransaction();
			Db.Execute("cms_Site_Insert", site, connection, transaction);
			SiteUrlData.Insert(url, connection, transaction);
			PageData.Save(homePage, connection, transaction);
			transaction.Commit();
		}

		/// <summary>
		/// Deletes the site along with its URLs, users, file records and blocks.
		/// Returns false (and deletes nothing) while the site still has pages.
		/// </summary>
		internal static bool Delete(Guid siteId) =>
			Db.Scalar<bool>("cms_Site_Delete", new { SiteId = siteId });
	}

	internal static class SiteUrlData
	{
		internal static CMSSiteUrl? GetByUrl(string url) =>
			Db.QueryFirst<CMSSiteUrl>("cms_SiteUrl_GetByUrl", new { Url = url });

		internal static CMSSiteUrl? GetPrimary(Guid siteId) =>
			Db.QueryFirst<CMSSiteUrl>("cms_SiteUrl_GetPrimary", new { SiteId = siteId });

		internal static List<CMSSiteUrl> ListAll() =>
			Db.Query<CMSSiteUrl>("cms_SiteUrl_ListAll");

		/// <summary>Adds a URL; when it is primary, the site's previous primary URL is demoted.</summary>
		internal static void Insert(CMSSiteUrl url, IDbConnection? connection = null, IDbTransaction? transaction = null) =>
			Db.Execute("cms_SiteUrl_Insert", url, connection, transaction);

		internal static void Delete(Guid siteUrlId) =>
			Db.Execute("cms_SiteUrl_Delete", new { SiteUrlId = siteUrlId });
	}
}
