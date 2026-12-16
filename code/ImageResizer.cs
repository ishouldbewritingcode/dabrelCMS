using SkiaSharp;

namespace dabrelCMS.code
{
	/// <summary>
	/// Makes the web version of an uploaded image: "photo.jpg" gets "photo_w.jpg" beside it,
	/// shrunk to fit within MaxSize x MaxSize, turned upright, and without EXIF data (such as
	/// the GPS location phones record). The original is kept as uploaded. Pages show the _w file.
	/// Formats Skia can't write back with the same extension (GIF, BMP) and SVG are copied as is.
	/// </summary>
	public static class ImageResizer
	{
		private static readonly Serilog.ILogger _log = Serilog.Log.ForContext(typeof(ImageResizer));

		public const int MaxSize = 1000;
		public const string WebSuffix = "_w";
		private const int Quality = 82;

		private static readonly HashSet<string> _resized = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };
		private static readonly HashSet<string> _copied = new(StringComparer.OrdinalIgnoreCase) { ".gif", ".bmp", ".svg" };

		public static bool IsImage(string filename)
		{
			string ext = Path.GetExtension(filename);
			return _resized.Contains(ext) || _copied.Contains(ext);
		}

		/// <summary>"dir/photo.jpg" → "dir/photo_w.jpg"</summary>
		public static string WebPath(string path) =>
			Path.Combine(Path.GetDirectoryName(path) ?? "", Path.GetFileNameWithoutExtension(path) + WebSuffix + Path.GetExtension(path));

		/// <summary>
		/// True for a file that is the web version of another file in the same folder,
		/// e.g. "photo_w.jpg" when "photo.jpg" is in <paramref name="namesInFolder"/>.
		/// </summary>
		public static bool IsWebVersion(string filename, ISet<string> namesInFolder)
		{
			string stem = Path.GetFileNameWithoutExtension(filename);
			if (!IsImage(filename) || !stem.EndsWith(WebSuffix, StringComparison.OrdinalIgnoreCase))
				return false;
			string original = stem[..^WebSuffix.Length] + Path.GetExtension(filename);
			return namesInFolder.Contains(original);
		}

		/// <summary>
		/// An uploaded image whose name already ends in "_w" would clash with a web version,
		/// so "logo_w.png" is saved as "logo-w.png". Other names are returned unchanged.
		/// </summary>
		public static string SafeUploadName(string filename)
		{
			string stem = Path.GetFileNameWithoutExtension(filename);
			if (!IsImage(filename) || !stem.EndsWith(WebSuffix, StringComparison.OrdinalIgnoreCase))
				return filename;
			return stem[..^WebSuffix.Length] + "-w" + Path.GetExtension(filename);
		}

		/// <summary>Creates (or replaces) the web version of the image at <paramref name="originalPath"/>.</summary>
		public static void MakeWebVersion(string originalPath)
		{
			string webPath = WebPath(originalPath);
			string ext = Path.GetExtension(originalPath);
			if (_resized.Contains(ext))
			{
				try
				{
					byte[]? encoded = Resize(originalPath, ext);
					if (encoded != null)
					{
						WriteReplacing(webPath, encoded);
						return;
					}
					_log.Warning("Could not decode image {Path}; copying it as the web version", originalPath);
				}
				catch (Exception e)
				{
					_log.Warning(e, "Could not resize image {Path}; copying it as the web version", originalPath);
				}
			}
			File.Copy(originalPath, webPath, overwrite: true);
		}

		/// <summary>Deletes the web version of <paramref name="originalPath"/>, if there is one.</summary>
		public static void DeleteWebVersion(string originalPath)
		{
			if (!IsImage(originalPath))
				return;
			string webPath = WebPath(originalPath);
			if (File.Exists(webPath))
				File.Delete(webPath);
		}

		/// <summary>
		/// Makes the web version of every image under <paramref name="root"/> that doesn't have one yet.
		/// Returns how many were made. Safe to run repeatedly.
		/// </summary>
		public static int CreateMissing(string root)
		{
			if (!Directory.Exists(root))
				return 0;
			int made = 0;
			foreach (string dir in Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories).Prepend(root))
			{
				// uploads/temp holds files mid-upload
				if (Path.GetFileName(dir).Equals("temp", StringComparison.OrdinalIgnoreCase)
					&& Path.GetDirectoryName(dir)?.TrimEnd(Path.DirectorySeparatorChar) == root.TrimEnd(Path.DirectorySeparatorChar))
					continue;
				var names = new HashSet<string>(Directory.EnumerateFiles(dir).Select(Path.GetFileName)!, StringComparer.OrdinalIgnoreCase);
				foreach (string name in names)
				{
					if (!IsImage(name) || IsWebVersion(name, names) || names.Contains(Path.GetFileName(WebPath(name))))
						continue;
					try
					{
						MakeWebVersion(Path.Combine(dir, name));
						made++;
					}
					catch (Exception e)
					{
						_log.Warning(e, "Could not make the web version of {Path}", Path.Combine(dir, name));
					}
				}
			}
			return made;
		}

		/// <summary>Decodes, shrinks to fit MaxSize, applies the EXIF orientation and re-encodes. Null if it can't be decoded.</summary>
		private static byte[]? Resize(string path, string ext)
		{
			using SKCodec? codec = SKCodec.Create(path);
			if (codec == null)
				return null;
			using SKBitmap? raw = SKBitmap.Decode(codec);
			if (raw == null)
				return null;

			SKEncodedOrigin origin = codec.EncodedOrigin;
			bool swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
			int uprightW = swap ? raw.Height : raw.Width;
			int uprightH = swap ? raw.Width : raw.Height;

			// Shrink only, keeping the shape.
			double scale = Math.Min(1.0, Math.Min((double)MaxSize / uprightW, (double)MaxSize / uprightH));
			int w = Math.Max(1, (int)Math.Round(raw.Width * scale));
			int h = Math.Max(1, (int)Math.Round(raw.Height * scale));

			// 1. Scale (still in the stored orientation). Mipmaps keep large reductions smooth.
			using SKBitmap scaled = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul));
			using (SKCanvas canvas = new SKCanvas(scaled))
			using (SKImage image = SKImage.FromBitmap(raw))
			{
				canvas.Clear(SKColors.Transparent);
				canvas.DrawImage(image, new SKRect(0, 0, w, h), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
			}

			// 2. Turn upright. These are exact quarter turns and flips, so no further resampling.
			int fw = swap ? h : w;
			int fh = swap ? w : h;
			using SKBitmap upright = new SKBitmap(new SKImageInfo(fw, fh, SKColorType.Rgba8888, SKAlphaType.Premul));
			using (SKCanvas canvas = new SKCanvas(upright))
			{
				canvas.Clear(SKColors.Transparent);
				canvas.SetMatrix(OrientationMatrix(origin, w, h));
				using SKImage scaledImage = SKImage.FromBitmap(scaled);
				canvas.DrawImage(scaledImage, 0, 0, new SKSamplingOptions(SKFilterMode.Nearest));
			}

			// 3. Encode in the original's format. The encoder writes no EXIF, which drops location data.
			SKEncodedImageFormat format = ext.ToLowerInvariant() switch
			{
				".png" => SKEncodedImageFormat.Png,
				".webp" => SKEncodedImageFormat.Webp,
				_ => SKEncodedImageFormat.Jpeg
			};
			using SKData? data = upright.Encode(format, format == SKEncodedImageFormat.Png ? 100 : Quality);
			return data?.ToArray();
		}

		/// <summary>Maps a w x h image stored with <paramref name="origin"/> onto an upright canvas.</summary>
		private static SKMatrix OrientationMatrix(SKEncodedOrigin origin, int w, int h) => origin switch
		{
			// new SKMatrix(scaleX, skewX, transX, skewY, scaleY, transY, persp0, persp1, persp2)
			SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),     // flip left-right
			SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1), // turn 180
			SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),   // flip top-bottom
			SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),       // transpose
			SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),     // turn 90 clockwise
			SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1), // transverse
			SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),   // turn 90 counter-clockwise
			_ => SKMatrix.Identity
		};

		/// <summary>Writes to a temp file beside the target, then swaps it in, so a page never sees half a file.</summary>
		private static void WriteReplacing(string path, byte[] bytes)
		{
			string temp = path + ".tmp";
			File.WriteAllBytes(temp, bytes);
			File.Move(temp, path, overwrite: true);
		}
	}
}
