using System.Net;
using System.Text;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace dabrelCMS.code
{
	public static class AdminPage
	{
		public static string GetPageForm(CMSPage page)
		{
			string pageformPath = $"{Common.WebRootPath}\\designs\\{Common.AdminDesign}\\pageform.htm";
			string html = Common.GetFileText(pageformPath);
			html = html.Replace("{{pageid}}", page.PageId.ToString());
			html = html.Replace("{{parentoptions}}", ParentOptions(PageData.ListBySite(page.SiteId), page));
			html = html.Replace("{{pageshortcut}}", page.Shortcut);
			html = html.Replace("{{pagesort}}", page.Sort.ToString());
			html = html.Replace("{{pageison}}", page.isOn.ToString());
			html = html.Replace("{{pageisprivate}}", page.isPrivate.ToString());
			html = html.Replace("{{pageishidden}}", page.isHidden.ToString());
			html = html.Replace("{{pagetags}}", page.Tags);
			html = html.Replace("{{pagetitle}}", page.Title);
			html = html.Replace("{{navtitle}}", page.NavTitle);
			html = html.Replace("{{content}}", page.Summary);
			html = html.Replace("{{pagehero}}", page.HeroImage);
			return html;
		}
		public static string GetPageConfig(CMSPage page)
		{
			string pageformPath = $"{Common.WebRootPath}\\designs\\{Common.AdminDesign}\\dialogpage.htm";
			string html = Common.GetFileText(pageformPath);
			html = html.Replace("{{pageid}}", page.PageId.ToString());
			html = html.Replace("{{parentoptions}}", ParentOptions(PageData.ListBySite(page.SiteId), page));
			html = html.Replace("{{pageshortcut}}", page.Shortcut);
			html = html.Replace("{{pagesort}}", page.Sort.ToString());
			html = html.Replace("{{pageison}}", (page.isOn ? "checked='true'" : ""));
			html = html.Replace("{{pageisprivate}}", (page.isPrivate ? "checked='true'" : ""));
			html = html.Replace("{{pageishidden}}", (page.isHidden ? "checked='true'" : ""));
			html = html.Replace("{{pagetags}}", page.Tags);
			html = html.Replace("{{pagetitle}}", page.Title);
			html = html.Replace("{{navtitle}}", page.NavTitle);
			html = html.Replace("{{pagehero}}", page.HeroImage);
			return html;
		}

		/// <summary>
		/// The options for a page's parent dropdown: "top level", then every page in nav order,
		/// indented by depth. The page itself and its sub pages are left out, since a page
		/// can't be moved under itself.
		/// </summary>
		public static string ParentOptions(List<CMSPage> pages, CMSPage page)
		{
			StringBuilder sb = new StringBuilder();
			sb.Append($"<option value=\"\"{(page.ParentId == null ? " selected" : "")}>(none, top level)</option>");
			AppendParentOptions(pages, null, page, 0, sb);
			return sb.ToString();
		}

		private static void AppendParentOptions(List<CMSPage> pages, Guid? parentId, CMSPage page, int depth, StringBuilder sb)
		{
			if (depth > 20) return; // guards against a parent loop in bad data
			foreach (CMSPage p in pages.Where(x => x.ParentId == parentId))
			{
				if (p.PageId == page.PageId) continue; // skips this page and everything under it
				string indent = string.Concat(Enumerable.Repeat("&nbsp;&nbsp;&nbsp;&nbsp;", depth));
				string marker = depth > 0 ? "\u2514&nbsp;" : "";
				string selected = p.PageId == page.ParentId ? " selected" : "";
				sb.Append($"<option value=\"{p.PageId}\"{selected}>{indent}{marker}{WebUtility.HtmlEncode(p.NavTitle)}</option>");
				AppendParentOptions(pages, p.PageId, page, depth + 1, sb);
			}
		}

		/// <summary>
		/// True when parentId is null or a page in this site that isn't pageId or one of its sub pages.
		/// </summary>
		public static bool IsValidParent(List<CMSPage> pages, Guid pageId, Guid? parentId)
		{
			if (parentId == null) return true;
			Dictionary<Guid, CMSPage> byId = pages.ToDictionary(p => p.PageId);
			if (!byId.ContainsKey(parentId.Value)) return false;
			Guid? cur = parentId;
			for (int i = 0; cur != null && i < 100; i++)
			{
				if (cur == pageId) return false;
				if (!byId.TryGetValue(cur.Value, out CMSPage? p)) break;
				cur = p.ParentId;
			}
			return true;
		}
	}
}
