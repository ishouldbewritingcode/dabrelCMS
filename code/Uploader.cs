namespace dabrelCMS.code
{
	public class Uploader
	{
		private static readonly Serilog.ILogger _log = Serilog.Log.ForContext<Uploader>();

		public async Task<string> UploadFiles(HttpContext context)
		{
			try
			{
				string path = context.Request.Path.ToString().ToLower().Trim().Replace("/", string.Empty);
				if (path != "adminupload")
					return "failed";

				if (!HttpMethods.IsPost(context.Request.Method) || !context.Request.HasFormContentType)
					return "failed";

				string domain = context.Request.Host.ToString().ToLower().Trim();
				// strip off any port numbers that may be involved
				int colonIndex = domain.IndexOf(":");
				if (colonIndex > 0)
					domain = domain.Substring(0, colonIndex);

				CMSSiteUrl? url = SiteUrlData.GetByUrl(domain);
				if (url == null)
					return "failed";
				Guid siteid = url.SiteId;

				// Same session check as the admin pages: a valid token for this domain,
				// belonging to a user of this site.
				Guid? userId = new JwtUtils().ValidateToken(context.Request.Cookies["token"], CMSConfig.JwtKey, domain);
				CMSUser? user = userId == null ? null : UserData.GetById(userId.Value);
				if (user == null || user.SiteId != siteid)
				{
					// The response was already written by CMSMiddleware (the login page), so just refuse.
					_log.Warning("Rejected unauthenticated upload on {Domain} from {RemoteIp}", domain, context.Connection.RemoteIpAddress);
					return "unauthorized";
				}

				var form = await context.Request.ReadFormAsync();

				// Everything must land inside this site's upload folder.
				string siteRoot = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "uploads", siteid.ToString()));
				string savePath = siteRoot;
				string? targetDir = form["targetDirectory"];
				if (!string.IsNullOrEmpty(targetDir))
					savePath = Path.GetFullPath(Path.Combine(siteRoot, targetDir));
				if (!IsWithin(savePath, siteRoot))
				{
					_log.Warning("Rejected upload outside the site folder: {TargetDirectory} by {UserId}", targetDir, user.UserId);
					return "failed";
				}

				Directory.CreateDirectory(savePath);

				foreach (var file in form.Files)
				{
					// Browsers send a bare name, but the header can carry a path; keep only the name.
					string filename = Path.GetFileName(file.FileName);
					if (string.IsNullOrWhiteSpace(filename))
						continue;
					// "x_w.jpg" is reserved for the web version of "x.jpg"
					string safeName = ImageResizer.SafeUploadName(filename);
					if (safeName != filename)
					{
						_log.Information("Renamed upload {Filename} to {SafeName}, since _w marks web versions", filename, safeName);
						filename = safeName;
					}

					string destination = Path.GetFullPath(Path.Combine(savePath, filename));
					if (!IsWithin(destination, siteRoot))
					{
						_log.Warning("Rejected upload file name {Filename} by {UserId}", file.FileName, user.UserId);
						continue;
					}

					string tempfile = Common.CreateTempfilePath();
					try
					{
						// Dispose (and so flush) the temp file before copying it into place.
						await using (var stream = File.Create(tempfile))
							await file.CopyToAsync(stream);
						// Uploading a file again replaces it (and its web version, below).
						File.Copy(tempfile, destination, overwrite: true);
					}
					finally
					{
						File.Delete(tempfile);
					}

					if (ImageResizer.IsImage(filename))
						ImageResizer.MakeWebVersion(destination);

					FileData.Insert(new CMSFile
					{
						FileId = Guid.CreateVersion7(),
						SiteId = siteid,
						Filename = filename
					});
					_log.Information("File uploaded: {Filename} to site {SiteId} by {UserId}", filename, siteid, user.UserId);
				}
				return "success uploading";
			}
			catch (Exception e)
			{
				_log.Error(e, "Upload failed");
				return e.Message;
			}
		}

		private static bool IsWithin(string fullPath, string root) =>
			fullPath.Equals(root, StringComparison.OrdinalIgnoreCase)
			|| fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
	}
}
