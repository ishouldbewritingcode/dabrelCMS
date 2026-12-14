using Dapper;
using System.Data;

namespace dabrelCMS.data
{
	internal static class BlockData
	{
		internal static CMSBlock? GetById(Guid blockId) =>
			Db.QueryFirst<CMSBlock>("cms_Block_GetById", new { BlockId = blockId });

		internal static List<CMSBlock> ListBySite(Guid siteId) =>
			Db.Query<CMSBlock>("cms_Block_ListBySite", new { SiteId = siteId });

		/// <summary>The blocks placed on a page in display order, each with its placement row.</summary>
		internal static List<(CMSBlock Block, CMSPageBlock Placement)> ListForPage(Guid pageId)
		{
			using var connection = Db.Open();
			return connection.Query<CMSBlock, CMSPageBlock, (CMSBlock, CMSPageBlock)>(
				"cms_Block_ListForPage",
				(block, placement) => (block, placement),
				new { PageId = pageId },
				splitOn: "PageBlockID",
				commandType: CommandType.StoredProcedure).AsList();
		}

		/// <summary>Creates a block and, when <paramref name="pageId"/> is given, places it on that page.</summary>
		internal static void Insert(CMSBlock block, Guid? pageId) =>
			Db.Execute("cms_Block_Insert", new
			{
				block.BlockId,
				block.SiteId,
				block.BlockType,
				block.Title1,
				PageId = pageId,
				PageBlockId = pageId.HasValue ? Guid.CreateVersion7() : (Guid?)null
			});

		/// <summary>Writes every column of the block (load, modify, save).</summary>
		internal static void Update(CMSBlock block) =>
			Db.Execute("cms_Block_Update", block);

		/// <summary>Deletes the block with its items and every page placement.</summary>
		internal static void Delete(Guid blockId) =>
			Db.Execute("cms_Block_Delete", new { BlockId = blockId });
	}

	internal static class ItemData
	{
		internal static CMSItem? GetById(Guid itemId) =>
			Db.QueryFirst<CMSItem>("cms_Item_GetById", new { ItemId = itemId });

		/// <summary>Every item in a block, highest Sort first (admin editor).</summary>
		internal static List<CMSItem> ListByBlock(Guid blockId) =>
			Db.Query<CMSItem>("cms_Item_ListByBlock", new { BlockId = blockId });

		/// <summary>The newest items in a block by Start date (public site).</summary>
		internal static List<CMSItem> ListRecentByBlock(Guid blockId, int top) =>
			Db.Query<CMSItem>("cms_Item_ListRecentByBlock", new { BlockId = blockId, Top = top });

		/// <summary>Items overlapping [from, to), earliest first. A null <paramref name="to"/> means no end.</summary>
		internal static List<CMSItem> ListByBlockBetween(Guid blockId, DateTime from, DateTime? to) =>
			Db.Query<CMSItem>("cms_Item_ListByBlockBetween", new { BlockId = blockId, From = from, To = to });

		/// <summary>Adds the item at the end of its block; the procedure assigns Sort.</summary>
		internal static void Insert(CMSItem item) =>
			Db.Execute("cms_Item_Insert", new
			{
				item.ItemId,
				item.BlockId,
				item.ItemType,
				item.Status,
				item.Position,
				item.Start,
				item.End,
				item.Shortcut,
				item.Title1,
				item.Title2,
				item.Data,
				item.Tags
			});

		/// <summary>Writes every column of the item.</summary>
		internal static void Update(CMSItem item) =>
			Db.Execute("cms_Item_Update", item);

		internal static void Delete(Guid itemId) =>
			Db.Execute("cms_Item_Delete", new { ItemId = itemId });
	}
}
