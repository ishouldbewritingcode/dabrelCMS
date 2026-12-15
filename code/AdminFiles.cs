using System.Net;
using System.Text;

namespace dabrelCMS.code
{
	public static class AdminFiles
	{
		public static string GetFilesForm()
		{
			string filesformPath = $"{Common.WebRootPath}\\designs\\admin\\dialogfiles.htm";
			string html = Common.GetFileText(filesformPath);
			html = html.Replace("{{currentfolder}}", ".");
			return html;
		}

		/// <summary>
		/// The body of the editor's image picker for one folder: a path bar, the sub folders,
		/// and a thumbnail of each image. Picking an image inserts its web version (_w).
		/// </summary>
		public static string GetImagePicker(Guid siteId, string? dir)
		{
			string? path = UploadServer.ResolveDir(siteId, dir);
			if (path == null || (!Directory.Exists(path) && !string.IsNullOrEmpty(dir)))
				return "<p class=\"error\">Folder not found.</p>";
			Directory.CreateDirectory(path); // the site's root folder may not exist before the first upload

			string root = UploadServer.SiteRoot(siteId);
			string relative = Path.GetRelativePath(root, path).Replace('\\', '/');
			if (relative == ".")
				relative = "";

			StringBuilder sb = new StringBuilder();
			sb.Append($"<div id=\"imagepickerdir\" data-dir=\"{WebUtility.HtmlEncode(relative)}\" hidden></div>");

			// path bar: Uploads / a / b
			sb.Append("<nav class=\"pickerpath\"><button type=\"button\" data-dir=\"\">Uploads</button>");
			string walked = "";
			foreach (string part in relative.Split('/', StringSplitOptions.RemoveEmptyEntries))
			{
				walked = walked.Length == 0 ? part : walked + "/" + part;
				sb.Append($" / <button type=\"button\" data-dir=\"{WebUtility.HtmlEncode(walked)}\">{WebUtility.HtmlEncode(part)}</button>");
			}
			sb.Append("</nav>");

			DirectoryInfo folder = new DirectoryInfo(path);
			List<DirectoryInfo> subfolders = folder.EnumerateDirectories().OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase).ToList();
			if (subfolders.Count > 0)
			{
				sb.Append("<ul class=\"pickerfolders\">");
				foreach (DirectoryInfo sub in subfolders)
				{
					string subPath = relative.Length == 0 ? sub.Name : relative + "/" + sub.Name;
					sb.Append($"<li><button type=\"button\" data-dir=\"{WebUtility.HtmlEncode(subPath)}\"><i class=\"fa-regular fa-folder\"></i> {WebUtility.HtmlEncode(sub.Name)}</button></li>");
				}
				sb.Append("</ul>");
			}

			List<string> names = folder.EnumerateFiles().Select(f => f.Name).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
			HashSet<string> nameSet = new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
			List<string> images = names.Where(n => ImageResizer.IsImage(n) && !ImageResizer.IsWebVersion(n, nameSet)).ToList();
			if (images.Count == 0)
			{
				sb.Append("<p class=\"pickerempty\">No images in this folder yet.</p>");
				return sb.ToString();
			}

			sb.Append("<ul class=\"pickerimages\">");
			foreach (string name in images)
			{
				string webName = Path.GetFileName(ImageResizer.WebPath(name));
				string url = UploadServer.Url(relative, nameSet.Contains(webName) ? webName : name);
				string attrUrl = WebUtility.HtmlEncode(url);
				string attrName = WebUtility.HtmlEncode(name);
				sb.Append($"<li><button type=\"button\" class=\"pickerimage\" data-src=\"{attrUrl}\" title=\"{attrName}\">");
				sb.Append($"<img src=\"{attrUrl}\" alt=\"\" loading=\"lazy\" /><span>{attrName}</span></button></li>");
			}
			sb.Append("</ul>");
			return sb.ToString();
		}
	}
}
