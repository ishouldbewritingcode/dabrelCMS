using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Net.Http.Headers;

namespace dabrelCMS.code
{
	/// <summary>
	/// Serves uploaded files: /uploads/{path} is read from uploads/{siteId}/{path}, where the site
	/// comes from the request's domain, so each site only ever sees its own files.
	/// An original image that has a web version (photo.jpg beside photo_w.jpg) is only served to
	/// the site's logged-in users, since originals keep their EXIF data, such as phone GPS location.
	/// </summary>
	public static class UploadServer
	{
		private static readonly FileExtensionContentTypeProvider _types = new();

		/// <summary>The folder holding every site's uploads.</summary>
		public static string UploadsRoot => Path.Combine(Directory.GetCurrentDirectory(), "uploads");

		/// <summary>The folder holding one site's uploads.</summary>
		public static string SiteRoot(Guid siteId) => Path.GetFullPath(Path.Combine(UploadsRoot, siteId.ToString()));

		/// <summary>
		/// The full path of a folder inside the site's uploads, or null if <paramref name="relative"/>
		/// points outside them (e.g. "../other-site").
		/// </summary>
		public static string? ResolveDir(Guid siteId, string? relative)
		{
			string root = SiteRoot(siteId);
			string full = string.IsNullOrEmpty(relative) ? root : Path.GetFullPath(Path.Combine(root, relative));
			return IsWithin(full, root) ? full : null;
		}

		public static bool IsWithin(string fullPath, string root) =>
			fullPath.Equals(root, StringComparison.OrdinalIgnoreCase)
			|| fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

		/// <summary>"/uploads/" + each part of the path, URL-encoded.</summary>
		public static string Url(string relativeDir, string filename)
		{
			IEnumerable<string> parts = relativeDir.Split('/', '\\', StringSplitOptions.RemoveEmptyEntries).Append(filename);
			return "/uploads/" + string.Join("/", parts.Select(Uri.EscapeDataString));
		}

		/// <summary>Handles a request under /uploads (the prefix is already stripped from Request.Path).</summary>
		public static async Task Serve(HttpContext context)
		{
			if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
			{
				context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
				return;
			}

			string domain = context.Request.Host.Host.ToLowerInvariant();
			IMemoryCache cache = context.RequestServices.GetRequiredService<IMemoryCache>();
			Guid? siteId = cache.GetOrCreate($"uploadsite:{domain}", entry =>
			{
				entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
				return SiteUrlData.GetByUrl(domain)?.SiteId;
			});

			string relative = (context.Request.Path.Value ?? "").TrimStart('/');
			if (siteId == null || relative.Length == 0)
			{
				context.Response.StatusCode = StatusCodes.Status404NotFound;
				return;
			}

			string root = SiteRoot(siteId.Value);
			string full = Path.GetFullPath(Path.Combine(root, relative));
			if (!IsWithin(full, root) || !File.Exists(full) || !_types.TryGetContentType(full, out string? contentType))
			{
				context.Response.StatusCode = StatusCodes.Status404NotFound;
				return;
			}

			bool isOriginal = ImageResizer.IsImage(full) && File.Exists(ImageResizer.WebPath(full));
			if (isOriginal && !IsSiteUser(context, domain, siteId.Value))
			{
				context.Response.StatusCode = StatusCodes.Status404NotFound;
				return;
			}

			FileInfo info = new FileInfo(full);
			var etag = new EntityTagHeaderValue($"\"{info.Length:x}-{info.LastWriteTimeUtc.Ticks:x}\"");
			// Re-uploading replaces a file under the same name, so browsers re-check after an hour.
			context.Response.Headers.CacheControl = isOriginal ? "private, no-cache" : "public, max-age=3600";
			context.Response.Headers.XContentTypeOptions = "nosniff";
			// An SVG opened on its own runs any script inside it; this keeps it to a plain picture.
			if (contentType == "image/svg+xml")
				context.Response.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; sandbox";

			await TypedResults.PhysicalFile(full, contentType, lastModified: info.LastWriteTimeUtc, entityTag: etag, enableRangeProcessing: true)
				.ExecuteAsync(context);
		}

		/// <summary>Same check as the admin pages: a valid token for this domain, from a user of this site.</summary>
		private static bool IsSiteUser(HttpContext context, string domain, Guid siteId)
		{
			Guid? userId = new JwtUtils().ValidateToken(context.Request.Cookies["token"], CMSConfig.JwtKey, domain);
			CMSUser? user = userId == null ? null : UserData.GetById(userId.Value);
			return user != null && user.SiteId == siteId;
		}
	}
}
