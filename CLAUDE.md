# dabrelCMS

A custom ASP.NET Core 10.0 CMS with multi-site support, HTMX-driven frontend, and SQL Server storage.

## Build & Run

```bash
dotnet build
dotnet run
```

The database schema is brought up to date automatically at startup (see **Data Access** below); there is no separate migration command.

## Architecture

### Request Pipeline

All web traffic flows through two custom middleware classes in order:

1. **`CMSUploaderMiddleware`** — handles file uploads at `/adminupload`, passes everything else through
2. **`CMSMiddleware`** — calls `Site.GetSite(context)` and writes the returned HTML string to the response

Before both, `app.Map("/uploads", ...)` sends uploaded-file requests to `UploadServer.Serve` (see **Uploaded Images**).

There are no controllers or Razor Pages. Every request is handled by `Site.GetSite()`, which switches on the normalized path and returns a complete HTML string.

### Non-DI Pattern

Business logic classes (`Site`, `Admin`, `SiteManager`, `Uploader`, etc.) are **not registered in DI** — they are instantiated with `new`. This is intentional.

- Do NOT add constructor injection to these classes
- For logging, use `Serilog.Log.ForContext<T>()` as a `private static readonly` field
- For `IMemoryCache`, resolve via `context.RequestServices.GetRequiredService<IMemoryCache>()`

```csharp
private static readonly Serilog.ILogger _log = Serilog.Log.ForContext<MyClass>();
```

The middleware classes (`CMSMiddleware`, `CMSUploaderMiddleware`) DO use DI constructor injection since ASP.NET Core manages them.

### Path Routing

`Site.GetSite()` normalizes the request path and switches on it:

| Path | Handler |
|------|---------|
| `admin/*` | `Admin.GetPage()` (requires auth) |
| `sitemanager/*` | `SiteManager.GetPage()` (requires sitemanager role) |
| `auth` | Login / TOTP flow |
| `search` | Full-text search across pages and items |
| anything else | Public page lookup by shortcut |

### Designs (Templating)

Pages are rendered by loading an HTML template from `wwwroot/designs/{design}/{design}.htm` and doing string replacements on `{{placeholder}}` tokens. Leftover `{{...}}` tokens are stripped by regex before returning.

Available designs: `superbee`, `theblues`, `mountain`, `icanfixit`
Admin UI design lives in `wwwroot/designs/admin/`

### Block Types

Each kind of block (blog, events, news, ...) is a class in `code/Blocks/` implementing `IBlockType`, usually by deriving from `BlockTypeBase`. The base class draws the shared `<section>`/`<fieldset>` wrapper and titles, and has an item-list helper. A type overrides only `RenderBody`.

- `BlockTypes` is a static registry keyed by the value stored in `CMSBlocks.BlockType`. An `Aliases` entry maps older values to a type (`blog` → `entries`). Unknown values render as `TextBlock` and log a warning once.
- To add a type, write the class and add one `Add(new MyBlock())` line in the `BlockTypes` constructor. Public rendering, the admin item list (`UsesItems`) and the add-block dialog buttons all come from the registry. Don't hard-code types in `dialogaddblock.htm`.
- Per-type settings live in `CMSBlock.Data` as a JSON object (e.g. `{"view":"calendar","count":10}`), read with `BlockSettings.From(block)` and written with `BlockSettings.Update(block, s => ...)`. Data that isn't a JSON object is shown as the block's text; once settings are saved, that text moves to the `"text"` setting.
- A type adds its own fields to the admin block settings dialog (`dialogblock.htm`, opened by the block's gear button) by overriding `SettingsFields` and `SaveSettings`. `SaveSettings` returns an error message or null. The dialog edits only the block name and these settings; a block's type never changes after it is created.
- A type that reads the query string must list the keys in `QueryKeys`. The page cache key includes those values (see `BlockTypes.CacheVary`), and nothing else from the query string.
- Each type loads its own items through `ItemData`.

### Multi-Site

The CMS is domain-aware. Each request resolves its site by looking up `CMSSiteUrls` by hostname. All content (pages, blocks, items, users) belongs to a `SiteId`.

## Data Model

```
CMSSite
  └── CMSSiteUrl (one per hostname)
  └── CMSPage
        └── CMSPageBlock (join table, ordered by Sort)
              └── CMSBlock
                    └── CMSItem (sorted by Start desc, top 5 shown)
  └── CMSUser (has Salt/Password hash, optional TotpSecret, RoleList)
  └── CMSFile
```

Page shortcuts are only unique within a site. Always look pages up by `SiteId` + `Shortcut` (`PageData.GetByShortcut`), never by shortcut alone; every site's home page has an empty shortcut.

## Data Access

Dapper + stored procedures + DbUp. There is no ORM and no inline SQL in C#.

- **Every query is a stored procedure** in `Database/Procedures/`, one `CREATE OR ALTER PROCEDURE dbo.cms_<Entity>_<Action>` per file. DbUp re-applies all of them on every startup, so changing a procedure means editing its file.
- **Schema changes** are numbered scripts in `Database/Migrations/` (`0003_Description.sql`, ...). Each runs once and is recorded in `dbo.SchemaVersions`. Never edit an applied script; add a new one. The `/migrate` command walks through this.
- **`DatabaseUpgrader.Upgrade()`** (`code/Data/DatabaseUpgrader.cs`) runs both sets from `Program.cs` before the app starts serving. It creates the database if missing, and a failed script stops startup.
- **C# access** goes through static classes in `code/Data/` (`SiteData`, `SiteUrlData`, `PageData`, `BlockData`, `ItemData`, `UserData`, `FileData`), built on the `Db` helper:
  ```csharp
  CMSPage? page = PageData.GetByShortcut(site.SiteId, shortcut);
  page.Title = "New title";
  PageData.Save(page);   // procedures write every column; load, modify, save
  ```
- **Parameters:** Dapper passes every public property of a parameter object to a procedure. Pass an entity only when its procedure takes all of its columns; otherwise pass an anonymous object (see `UserData.Update`, since `CMSUser.RoleList` is computed).
- **Multi-step writes** belong in one procedure with a transaction (see `cms_Block_Delete`), or in C# using `Db.Open()` + `BeginTransaction()` (see `SiteData.Create`).
- **Foreign keys** are enforced on every `SiteId`/`PageId`/`BlockId`, so new rows must carry a real `SiteId`.

## Uploaded Images

Every uploaded image gets a web version beside it: `photo.jpg` → `photo_w.jpg` (`code/ImageResizer.cs`, SkiaSharp). Pages always show the `_w` file; the original is kept as uploaded.

- JPEG, PNG and WebP are shrunk to fit 1000×1000 (never enlarged), turned upright from the EXIF orientation, and saved without EXIF, which drops phone GPS data. GIF, BMP and SVG are copied unchanged.
- Uploading the same name again replaces both files; deleting the original deletes its `_w`. The admin file list hides `_w` files and marks originals that have one.
- An uploaded image already named `x_w.ext` is saved as `x-w.ext`, so it can't clash with a web version.
- At startup, a background pass makes any missing `_w` files (e.g. for images uploaded before this existed).
- **Serving:** `/uploads/{path}` streams `uploads/{siteId}/{path}` for the request's domain (ETag/304, 1-hour cache). An original that has a `_w` is served only to the site's logged-in users, since it keeps its EXIF/GPS data. Build URLs with `UploadServer.Url`, and resolve admin-supplied folders with `UploadServer.ResolveDir`, which refuses paths outside the site's folder.
- **Editor picker:** the `cmsimage` Trumbowyg button (registered in `admin.js`, replacing the default `insertImage`) opens `#imagepicker` (`admin.htm`), filled by `/admin/getimagepicker?dir=`. It inserts `<img class="cms-img" src="/uploads/..._w.ext" alt="...">`; `global.css` shows `.cms-img` at 30% width floated left (its container gets `display: flow-root` to contain it), and full width, unfloated, at 680px and below. Editors with their own `btns` list must include `['cmsimage']`.

## Caching

Public pages are cached in `IMemoryCache` inside `Site.GetSite()`, keyed by `page:{domain}:{path}:{full|htmx}`, plus `:{key}={value}` for any query keys a block type declares (e.g. `:month=2027-01`). Full-page and HTMX partial responses are cached separately. Caching is off in Debug builds, so test caching with `-c Release`.

**Not cached:** admin, sitemanager, auth, search, private pages, non-GET requests.

`CMSCache` (root namespace) manages per-domain `CancellationTokenSource` objects. Call `CMSCache.InvalidateSite(_domain)` after any content-modifying DB save to evict all cached pages for that domain at once. This is already wired into `Admin.cs` for all save operations.

## Authentication

- Cookie-based JWT (`token` cookie), validated per request in `Site.GetSite()`
- Optional TOTP (two-factor) via `totp_pending` cookie intermediate step
- `TotpReplayCache` prevents code reuse within the TOTP window
- Admin access requires a valid JWT; sitemanager access additionally requires `"sitemanager"` in `authUser.RoleList`

## Logging

Serilog is configured via `appsettings.json`. In Development, logs go to both Console and `App_Logs/log-{date}.txt`. In Production, file only.

Use structured logging with message templates — not string interpolation:
```csharp
_log.Information("Page saved: {PageId} {Shortcut}", page.PageId, page.Shortcut); // correct
_log.Information($"Page saved: {page.PageId}");  // avoid — loses structured data
```

## Key Files

| File | Purpose |
|------|---------|
| `Program.cs` | App startup, Serilog config, service registration |
| `CMSMiddleware.cs` | Main request handler — calls `Site.GetSite()` |
| `CMSUploaderMiddleware.cs` | File upload handler |
| `CMSCache.cs` | Per-domain cache invalidation token management |
| `code/Site.cs` | Core request router — public pages, auth, search |
| `code/Admin.cs` | Admin CRUD — pages, blocks, items, files, site settings |
| `code/SiteManager.cs` | Site manager UI |
| `code/Uploader.cs` | File upload processing |
| `code/ImageResizer.cs` | Web versions (`_w`) of uploaded images |
| `code/UploadServer.cs` | Serves `/uploads/...` per site; upload path helpers |
| `code/Blocks/` | Block types (`IBlockType`, `BlockTypeBase`, the `BlockTypes` registry, one class per type) |
| `code/JwtUtils.cs` | JWT generation and validation |
| `code/Common.cs` | Shared helpers (404, login page, file reading) |
| `code/Data/` | Data access: `Db` (Dapper helper), per-entity data classes, `DatabaseUpgrader` |
| `Database/Migrations/` | DbUp schema scripts (run once each) |
| `Database/Procedures/` | Stored procedures (re-applied every startup) |
| `tools/MigrateSqliteToSqlServer.cs` | One-time copy from a 1.x SQLite database (`dotnet run --file ...`) |
| `appsettings.json` | Connection string, JWT key, Serilog (file sink) |
| `appsettings.Development.json` | Serilog overrides (adds console sink) |
