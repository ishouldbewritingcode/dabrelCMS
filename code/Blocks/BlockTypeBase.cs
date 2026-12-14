using System.Text;

namespace dabrelCMS.blocks
{
	/// <summary>
	/// Shared markup for block types: the section/fieldset wrapper and the item list.
	/// A type overrides <see cref="RenderBody"/> and inherits the rest.
	/// </summary>
	public abstract class BlockTypeBase : IBlockType
	{
		public abstract string Key { get; }
		public virtual IReadOnlyList<string> Aliases => [];
		public abstract string Name { get; }
		public abstract string Description { get; }
		public abstract bool UsesItems { get; }
		public virtual IReadOnlyList<string> QueryKeys => [];

		public string Render(BlockContext ctx)
		{
			CMSBlock block = ctx.Block;
			StringBuilder sb = new();
			sb.Append($"<section><div class=\"block\" data-block-id=\"{block.BlockId}\">");
			sb.Append($"<fieldset><legend>{block.Title1}</legend>");
			if (!string.IsNullOrEmpty(block.Title2))
				sb.Append($"<h3>{block.Title2}</h3>");
			RenderBody(ctx, sb);
			sb.Append("</fieldset></div></section>");
			return sb.ToString();
		}

		/// <summary>Everything inside the fieldset after the titles.</summary>
		protected abstract void RenderBody(BlockContext ctx, StringBuilder sb);

		/// <summary>Extra fields for the admin block settings dialog. None by default.</summary>
		public virtual string SettingsFields(CMSBlock block) => string.Empty;

		/// <summary>Reads the settings fields back into the block. Returns an error message, or null when fine.</summary>
		public virtual string? SaveSettings(CMSBlock block, IFormCollection form) => null;

		/// <summary>
		/// The block's own text: CMSBlock.Data when it holds plain text, or the "text" setting
		/// when Data holds settings.
		/// </summary>
		protected static void RenderContent(CMSBlock block, StringBuilder sb)
		{
			string? text = BlockSettings.IsJson(block.Data) ? BlockSettings.From(block).GetString("text") : block.Data;
			if (!string.IsNullOrEmpty(text))
				sb.Append($"<div class=\"block-content\">{text}</div>");
		}

		/// <summary>A number field for the "count" setting, shared by list-style blocks.</summary>
		protected static string CountField(CMSBlock block, string label, int fallback) =>
			$"<div><label for=\"blockcount\">{label}</label><input type=\"number\" id=\"blockcount\" name=\"count\" min=\"1\" max=\"{MaxCount}\" value=\"{BlockSettings.From(block).GetInt("count", fallback)}\" required /></div>";

		/// <summary>Saves the "count" field. Returns an error message, or null when fine.</summary>
		protected static string? SaveCount(CMSBlock block, IFormCollection form)
		{
			if (!int.TryParse(form["count"].ToString(), out int count) || count < 1 || count > MaxCount)
				return $"error: the number of entries must be between 1 and {MaxCount}";
			BlockSettings.Update(block, s => s["count"] = count);
			return null;
		}

		private const int MaxCount = 50;

		/// <summary>Published items as a list. Writes nothing when there are none.</summary>
		protected static void RenderItemList(IEnumerable<CMSItem> items, StringBuilder sb, bool dateFirst = false)
		{
			var published = items.Where(i => i.Status == "published").ToList();
			if (published.Count == 0)
				return;

			sb.Append("<div class=\"block-items\">");
			foreach (var item in published)
			{
				sb.Append("<div class=\"item\">");
				if (dateFirst)
					AppendDate(item, sb);
				sb.Append($"<h4>{item.Title1}</h4>");
				if (!string.IsNullOrEmpty(item.Title2))
					sb.Append($"<p class=\"item-subtitle\">{item.Title2}</p>");
				if (!dateFirst)
					AppendDate(item, sb);
				if (!string.IsNullOrEmpty(item.Data))
					sb.Append($"<div class=\"item-content\">{item.Data}</div>");
				sb.Append("</div>");
			}
			sb.Append("</div>");
		}

		private static void AppendDate(CMSItem item, StringBuilder sb)
		{
			if (item.Start.HasValue)
				sb.Append($"<p class=\"item-date\">{item.Start:MMM dd, yyyy}</p>");
		}
	}
}
