using System.Text;

namespace dabrelCMS.blocks
{
	/// <summary>Text only: titles and the block's Data. Also the fallback for unknown types.</summary>
	public sealed class TextBlock : BlockTypeBase
	{
		public override string Key => "text";
		public override string Name => "Text";
		public override string Description => "titles and text";
		public override bool UsesItems => false;

		protected override void RenderBody(BlockContext ctx, StringBuilder sb) => RenderContent(ctx.Block, sb);
	}

	/// <summary>Custom form. Not built yet: renders its titles and text for now.</summary>
	public sealed class FormBlock : BlockTypeBase
	{
		public override string Key => "form";
		public override string Name => "Form";
		public override string Description => "custom form";
		public override bool UsesItems => false;

		protected override void RenderBody(BlockContext ctx, StringBuilder sb) => RenderContent(ctx.Block, sb);
	}

	/// <summary>Blog entries: the newest items by date. Settings: {"count":5}.</summary>
	public sealed class BlogBlock : BlockTypeBase
	{
		public override string Key => "entries";
		public override IReadOnlyList<string> Aliases => ["blog"];
		public override string Name => "Blog Entries";
		public override string Description => "list or calendar of blog entries";
		public override bool UsesItems => true;

		public override string SettingsFields(CMSBlock block) => CountField(block, "Entries to show", 5);
		public override string? SaveSettings(CMSBlock block, IFormCollection form) => SaveCount(block, form);

		protected override void RenderBody(BlockContext ctx, StringBuilder sb)
		{
			RenderContent(ctx.Block, sb);
			int count = BlockSettings.From(ctx.Block).GetInt("count", 5);
			RenderItemList(ItemData.ListRecentByBlock(ctx.Block.BlockId, count), sb);
		}
	}

	/// <summary>News articles: like the blog, with the date shown first. Settings: {"count":5}.</summary>
	public sealed class NewsBlock : BlockTypeBase
	{
		public override string Key => "news";
		public override string Name => "News";
		public override string Description => "list of news articles";
		public override bool UsesItems => true;

		public override string SettingsFields(CMSBlock block) => CountField(block, "Articles to show", 5);
		public override string? SaveSettings(CMSBlock block, IFormCollection form) => SaveCount(block, form);

		protected override void RenderBody(BlockContext ctx, StringBuilder sb)
		{
			RenderContent(ctx.Block, sb);
			int count = BlockSettings.From(ctx.Block).GetInt("count", 5);
			RenderItemList(ItemData.ListRecentByBlock(ctx.Block.BlockId, count), sb, dateFirst: true);
		}
	}

	/// <summary>A plain list of every published item, in the order set in admin.</summary>
	public sealed class ItemsBlock : BlockTypeBase
	{
		public override string Key => "items";
		public override string Name => "Items";
		public override string Description => "list of items";
		public override bool UsesItems => true;

		protected override void RenderBody(BlockContext ctx, StringBuilder sb)
		{
			RenderContent(ctx.Block, sb);
			RenderItemList(ItemData.ListByBlock(ctx.Block.BlockId), sb);
		}
	}
}
