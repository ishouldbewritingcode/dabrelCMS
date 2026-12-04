using System.Text.Json;

namespace dabrelCMS.blocks
{
	/// <summary>
	/// Reads per-type settings stored as a JSON object in CMSBlock.Data,
	/// e.g. {"view":"calendar","count":10}. Anything that isn't a JSON object is treated as content.
	/// </summary>
	public sealed class BlockSettings
	{
		private static readonly Serilog.ILogger _log = Serilog.Log.ForContext<BlockSettings>();
		private static readonly BlockSettings Empty = new(null);
		private readonly JsonElement? _root;

		private BlockSettings(JsonElement? root) => _root = root;

		internal static bool IsJson(string? data) => data != null && data.TrimStart().StartsWith('{');

		internal static BlockSettings From(CMSBlock block)
		{
			if (!IsJson(block.Data))
				return Empty;
			try
			{
				using var doc = JsonDocument.Parse(block.Data!);
				return new BlockSettings(doc.RootElement.Clone());
			}
			catch (JsonException e)
			{
				_log.Warning("Block {BlockId} has invalid settings JSON: {Error}", block.BlockId, e.Message);
				return Empty;
			}
		}

		internal string? GetString(string name) =>
			_root is { } r && r.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

		internal int GetInt(string name, int fallback) =>
			_root is { } r && r.TryGetProperty(name, out var v) && v.TryGetInt32(out int i) ? i : fallback;
	}
}
