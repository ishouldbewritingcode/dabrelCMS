using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace dabrelCMS.blocks
{
	/// <summary>
	/// Registry of block types, keyed by CMSBlocks.BlockType.
	/// To add a type: write a class (usually deriving from <see cref="BlockTypeBase"/>) and add it below.
	/// It then renders on public pages and appears in the admin add-block dialog.
	/// </summary>
	internal static class BlockTypes
	{
		private static readonly Serilog.ILogger _log = Serilog.Log.ForContext(typeof(BlockTypes));
		private static readonly Dictionary<string, IBlockType> _byKey = new(StringComparer.OrdinalIgnoreCase);
		private static readonly List<IBlockType> _all = [];
		private static readonly ConcurrentDictionary<string, bool> _warned = new(StringComparer.OrdinalIgnoreCase);
		private static readonly IBlockType _fallback;

		static BlockTypes()
		{
			// Order here is the order of the buttons in the add-block dialog.
			Add(new ItemsBlock());
			Add(new EventsBlock());
			Add(new NewsBlock());
			Add(new BlogBlock());
			Add(new FormBlock());
			Add(_fallback = new TextBlock());
		}

		private static void Add(IBlockType type)
		{
			_byKey.Add(type.Key, type);
			foreach (string alias in type.Aliases)
				_byKey.Add(alias, type);
			_all.Add(type);
		}

		internal static IReadOnlyList<IBlockType> All => _all;

		/// <summary>The type for a stored BlockType value. Unknown or empty values render as text.</summary>
		internal static IBlockType Get(string? key)
		{
			if (!string.IsNullOrEmpty(key) && _byKey.TryGetValue(key, out IBlockType? type))
				return type;

			if (_warned.TryAdd(key ?? string.Empty, true))
				_log.Warning("Unknown block type {BlockType}; rendering as text", key);
			return _fallback;
		}

		/// <summary>
		/// The query values block types read, as a cache key suffix. Values that couldn't be
		/// meaningful are dropped so junk query strings can't fill the cache.
		/// </summary>
		internal static string CacheVary(HttpContext context)
		{
			StringBuilder sb = new();
			foreach (string key in _all.SelectMany(t => t.QueryKeys).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.Ordinal))
			{
				string value = context.Request.Query[key].ToString();
				if (value.Length is > 0 and <= 20 && value.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'))
					sb.Append($":{key}={value}");
			}
			return sb.ToString();
		}

		/// <summary>Buttons for the admin add-block dialog.</summary>
		internal static string AdminButtons()
		{
			StringBuilder sb = new();
			foreach (IBlockType type in _all.Where(t => t != _fallback))
				sb.Append($"<button class=\"blocktype\" type=\"button\" blockname=\"{type.Key}\" note=\"{WebUtility.HtmlEncode(type.Description)}\">{WebUtility.HtmlEncode(type.Name)}</button>\n\t\t");
			return sb.ToString().TrimEnd();
		}
	}
}
