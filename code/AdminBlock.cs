using System.Net;

namespace dabrelCMS.code
{
	public static class AdminBlock
	{
		public static string GetPageBlocks(CMSPage page)
		{
			string html = String.Empty;
			if (page != null)
			{
				string templatePath = $"{Common.WebRootPath}\\designs\\{Common.AdminDesign}\\pageblockadmin.htm";
				string pageblockhtml = Common.GetFileText(templatePath);
				foreach (var (block, pblock) in BlockData.ListForPage(page.PageId))
				{
					string blockHtml = pageblockhtml;
					blockHtml = blockHtml.Replace("{{blockid}}", block.BlockId.ToString());

					if (pblock.AltTitle != null)
						blockHtml = blockHtml.Replace("{{title}}", pblock.AltTitle);
					else
						blockHtml = blockHtml.Replace("{{title}}", block.Title1);

					if (pblock.AltSubtitle != null)
						blockHtml = blockHtml.Replace("{{title2}}", pblock.AltSubtitle);
					else
						blockHtml = blockHtml.Replace("{{title2}}", block.Title2);

					// Render block items based on block type
					string itemsHtml = RenderBlockItems(block);
					blockHtml = blockHtml.Replace("{{items}}", itemsHtml);

					html += blockHtml;
				}
			}
			return html;
		}

		private static string RenderBlockItems(CMSBlock block)
		{
			return BlockTypes.Get(block.BlockType).UsesItems
				? AdminItem.GetBlockItems(block.BlockId)
				: string.Empty;
		}

		public static string GetOtherBlocks(Guid siteId)
		{
			string html = String.Empty;
			if (siteId != Guid.Empty)
			{
				// get all blocks for the site from the database
				foreach (CMSBlock block in BlockData.ListBySite(siteId))
				{
					html += $"<option value=\"{block.BlockId}\">{block.Title1}</option>";
				}
			}
			return html;
		}

		public static string GetAddBlockForm(CMSPage page)
		{
			string pageformPath = $"{Common.WebRootPath}\\designs\\{Common.AdminDesign}\\dialogaddblock.htm";
			string html = Common.GetFileText(pageformPath);
			html = html.Replace("{{pageid}}", page.PageId.ToString());
			html = html.Replace("{{previousblocks}}", GetOtherBlocks(page.SiteId));
			html = html.Replace("{{blocktypes}}", BlockTypes.AdminButtons());
			return html;
		}

		public static string GetBlockConfig(CMSBlock block)
		{
			string pageformPath = $"{Common.WebRootPath}\\designs\\{Common.AdminDesign}\\dialogblock.htm";
			string html = Common.GetFileText(pageformPath);
			html = html.Replace("{{blockid}}", block.BlockId.ToString());
			html = html.Replace("{{title1}}", WebUtility.HtmlEncode(block.Title1));
			html = html.Replace("{{blockheading}}", WebUtility.HtmlEncode(Heading(block.BlockType)));
			html = html.Replace("{{settings}}", BlockTypes.Get(block.BlockType).SettingsFields(block));
			return html;
		}

		/// <summary>"Blog Entries Block", or a note when the stored type isn't registered.</summary>
		private static string Heading(string? key)
		{
			if (string.IsNullOrEmpty(key))
				return "Block (no type, shown as text)";
			IBlockType type = BlockTypes.Get(key);
			bool known = type.Key.Equals(key, StringComparison.OrdinalIgnoreCase)
				|| type.Aliases.Contains(key, StringComparer.OrdinalIgnoreCase);
			return known ? $"{type.Name} Block" : $"Block (unknown type \"{key}\", shown as text)";
		}

		/// <summary>
		/// Saves the block settings dialog: the name, plus whatever settings the block's type adds.
		/// The type itself is never changed here.
		/// </summary>
		public static string SaveBlockConfig(HttpContext context, Guid siteId, out CMSBlock? block)
		{
			block = Guid.TryParse(context.Request.Form["blockid"].ToString(), out Guid blockId)
				? BlockData.GetById(blockId)
				: null;
			if (block == null || block.SiteId != siteId)
			{
				block = null;
				return "error: block not found";
			}

			string title = context.Request.Form["blocktitle"].ToString().Trim();
			if (title.Length == 0)
				return "error: the name can't be empty";

			block.Title1 = title;
			string? settingsError = BlockTypes.Get(block.BlockType).SaveSettings(block, context.Request.Form);
			if (settingsError != null)
				return settingsError;

			BlockData.Update(block);
			return "success";
		}

		public static string DeleteBlock(Guid blockId)
		{
			if (BlockData.GetById(blockId) == null)
				return "error: block not found";

			BlockData.Delete(blockId);
			return "success";
		}

		public static string AddNewBlock(HttpContext context, Guid siteId)
		{
			// build new block here
			Guid id = Guid.Empty;
			string sid = context.Request.Form["pageid"].ToString().Trim();
			bool addToPage = Guid.TryParse(sid, out id);
			CMSBlock block = new()
			{
				BlockId = Guid.CreateVersion7(),
				SiteId = siteId,
				BlockType = context.Request.Form["blocktype"].ToString(),
				Title1 = context.Request.Form["title"].ToString()
			};
			BlockData.Insert(block, addToPage ? id : null);

			CMSPage? page = addToPage ? PageData.GetById(id) : null;
			if (page != null)
				context.Response.Headers["HX-Redirect"] = $"/admin/{page.Shortcut}";

			return "success";
		}
	}
}
