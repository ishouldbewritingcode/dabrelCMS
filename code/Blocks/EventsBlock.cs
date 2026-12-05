using System.Globalization;
using System.Text;

namespace dabrelCMS.blocks
{
	/// <summary>
	/// Events: items with a Start (and optional End) date.
	/// Settings: {"view":"list"} (default, upcoming events) or {"view":"calendar"}; {"count":10} for the list.
	/// The calendar reads ?month=yyyy-MM to page between months.
	/// </summary>
	public sealed class EventsBlock : BlockTypeBase
	{
		private const string MonthKey = "month";

		public override string Key => "events";
		public override string Name => "Events";
		public override string Description => "list or calendar of events";
		public override bool UsesItems => true;
		public override IReadOnlyList<string> QueryKeys => [MonthKey];

		private const string ListView = "list";
		private const string CalendarView = "calendar";

		private static bool IsCalendar(BlockSettings settings) =>
			string.Equals(settings.GetString("view"), CalendarView, StringComparison.OrdinalIgnoreCase);

		protected override void RenderBody(BlockContext ctx, StringBuilder sb)
		{
			RenderContent(ctx.Block, sb);
			BlockSettings settings = BlockSettings.From(ctx.Block);

			if (IsCalendar(settings))
				RenderCalendar(ctx, sb);
			else
				RenderUpcoming(ctx, sb, settings.GetInt("count", 10));
		}

		public override string SettingsFields(CMSBlock block)
		{
			bool calendar = IsCalendar(BlockSettings.From(block));
			return "<div><label for=\"blockview\">Display</label><select id=\"blockview\" name=\"view\">"
				+ $"<option value=\"{ListView}\"{(calendar ? "" : " selected")}>List of upcoming events</option>"
				+ $"<option value=\"{CalendarView}\"{(calendar ? " selected" : "")}>Calendar month</option>"
				+ "</select></div>";
		}

		public override string? SaveSettings(CMSBlock block, IFormCollection form)
		{
			string view = form["view"].ToString();
			if (view != ListView && view != CalendarView)
				return "error: choose list or calendar";
			BlockSettings.Update(block, s => s["view"] = view);
			return null;
		}

		private static void RenderUpcoming(BlockContext ctx, StringBuilder sb, int count)
		{
			// Anything still running today counts as upcoming.
			var items = ItemData.ListByBlockBetween(ctx.Block.BlockId, DateTime.Today, null)
				.Where(i => i.Status == "published")
				.Take(count);
			RenderItemList(items, sb);
		}

		private static void RenderCalendar(BlockContext ctx, StringBuilder sb)
		{
			DateTime month = ParseMonth(ctx.Http.Request.Query[MonthKey]) ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
			var items = ItemData.ListByBlockBetween(ctx.Block.BlockId, month, month.AddMonths(1))
				.Where(i => i.Status == "published")
				.ToList();

			string path = "/" + ctx.Page.Shortcut;
			sb.Append("<div class=\"calendar-nav\">");
			AppendMonthLink(sb, path, month.AddMonths(-1), "calendar-prev", "&laquo; ");
			AppendMonthLink(sb, path, month.AddMonths(1), "calendar-next", "", " &raquo;");
			sb.Append("</div>");
			sb.Append(new code.Calendar().GenerateMonthCalendar(month.Month, month.Year, items));
		}

		private static void AppendMonthLink(StringBuilder sb, string path, DateTime month, string cssClass, string before, string after = "")
		{
			string url = $"{path}?{MonthKey}={month:yyyy-MM}";
			sb.Append($"<a class=\"{cssClass}\" href=\"{url}\" hx-get=\"{url}\" hx-target=\"#pagecontent\" hx-swap=\"innerHTML\" hx-push-url=\"true\">");
			sb.Append($"{before}{month:MMMM yyyy}{after}</a>");
		}

		/// <summary>yyyy-MM, or null when missing or malformed.</summary>
		internal static DateTime? ParseMonth(string? value) =>
			DateTime.TryParseExact(value, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d) ? d : null;
	}
}
