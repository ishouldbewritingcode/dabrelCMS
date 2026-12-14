namespace dabrelCMS.blocks
{
	/// <summary>
	/// One kind of block (blog, events, ...). The <see cref="Key"/> is the value stored in
	/// CMSBlocks.BlockType. Register new types in <see cref="BlockTypes"/>.
	/// </summary>
	public interface IBlockType
	{
		/// <summary>Value stored in CMSBlocks.BlockType, e.g. "events".</summary>
		string Key { get; }

		/// <summary>Older keys that should also map to this type.</summary>
		IReadOnlyList<string> Aliases => [];

		/// <summary>Button label in the admin add-block dialog.</summary>
		string Name { get; }

		/// <summary>Note shown in the add-block dialog.</summary>
		string Description { get; }

		/// <summary>Whether admin shows the block's item list and Add Item.</summary>
		bool UsesItems { get; }

		/// <summary>
		/// Query string keys this type reads (e.g. "month"). The page cache varies on these,
		/// so each value gets its own cached copy.
		/// </summary>
		IReadOnlyList<string> QueryKeys => [];

		/// <summary>The block's public HTML.</summary>
		string Render(BlockContext ctx);

		/// <summary>
		/// Extra fields this type adds to the admin block settings dialog (e.g. how many entries to show).
		/// Values are stored as JSON settings in CMSBlock.Data.
		/// </summary>
		string SettingsFields(CMSBlock block) => string.Empty;

		/// <summary>Reads those fields from the posted form into the block. Returns an error message, or null when fine.</summary>
		string? SaveSettings(CMSBlock block, IFormCollection form) => null;
	}

	/// <summary>Everything a block type may need to render itself.</summary>
	public record BlockContext(CMSSite Site, CMSPage Page, CMSBlock Block, CMSPageBlock Placement, HttpContext Http);
}
