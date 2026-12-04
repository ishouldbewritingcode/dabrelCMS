using System.Data;

namespace dabrelCMS.data
{
	internal static class PageData
	{
		internal static CMSPage? GetById(Guid pageId) =>
			Db.QueryFirst<CMSPage>("cms_Page_GetById", new { PageId = pageId });

		/// <summary>Finds a page by shortcut within one site. The home page has an empty shortcut.</summary>
		internal static CMSPage? GetByShortcut(Guid siteId, string shortcut, bool onlyPublished = false) =>
			Db.QueryFirst<CMSPage>("cms_Page_GetByShortcut", new { SiteId = siteId, Shortcut = shortcut, OnlyPublished = onlyPublished });

		/// <summary>The page a block is placed on, if any.</summary>
		internal static CMSPage? GetFirstForBlock(Guid blockId) =>
			Db.QueryFirst<CMSPage>("cms_Page_GetFirstForBlock", new { BlockId = blockId });

		/// <summary>All pages in a site, ordered by ParentId then Sort (for building navigation).</summary>
		internal static List<CMSPage> ListBySite(Guid siteId) =>
			Db.Query<CMSPage>("cms_Page_ListBySite", new { SiteId = siteId });

		/// <summary>Published pages in a site matching the search text in their own text or their blocks' items.</summary>
		internal static List<CMSPage> Search(Guid siteId, string searchText) =>
			Db.Query<CMSPage>("cms_Page_Search", new { SiteId = siteId, SearchText = searchText });

		/// <summary>Inserts the page if it is new, otherwise updates every column.</summary>
		internal static void Save(CMSPage page, IDbConnection? connection = null, IDbTransaction? transaction = null) =>
			Db.Execute("cms_Page_Save", page, connection, transaction);

		/// <summary>Deletes the page and its block placements (the blocks are kept).</summary>
		internal static void Delete(Guid pageId) =>
			Db.Execute("cms_Page_Delete", new { PageId = pageId });
	}
}
