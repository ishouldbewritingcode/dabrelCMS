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
			if (block.BlockType == "entries" || block.BlockType == "blog")
			{
				return AdminItem.GetBlockItems(block.BlockId);
			}
			// Add other block type renderers here
			return string.Empty;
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
			return html;
		}

		public static string GetBlockConfig(CMSBlock block)
		{
			string pageformPath = $"{Common.WebRootPath}\\designs\\{Common.AdminDesign}\\dialogblock.htm";
			string html = Common.GetFileText(pageformPath);
			html = html.Replace("{{blockid}}", block.BlockId.ToString());
			html = html.Replace("{{blocktype}}", block.BlockType);
			html = html.Replace("{{status}}", block.Status);
			html = html.Replace("{{title1}}", block.Title1);
			html = html.Replace("{{title2}}", block.Title2);
			html = html.Replace("{{data}}", block.Data);
			html = html.Replace("{{tags}}", block.Tags);
			return html;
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
