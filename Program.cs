global using dabrelCMS.blocks;
global using dabrelCMS.code;
global using dabrelCMS.data;
global using dabrelCMS.models;
global using System;
using dabrelCMS;
using Microsoft.Extensions.FileProviders;
using Serilog;
using System.Globalization;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
	.ReadFrom.Configuration(builder.Configuration)
	.Enrich.FromLogContext()
	.CreateLogger();

builder.Host.UseSerilog();

CMSConfig.ConStr = builder.Configuration.GetConnectionString("DefaultConnection");
CMSConfig.JwtKey = builder.Configuration["Jwt:Key"];

// Apply pending schema migrations and refresh stored procedures before serving requests.
if (!DatabaseUpgrader.Upgrade(CMSConfig.ConStr))
{
	Log.CloseAndFlush();
	Environment.Exit(1);
}

// Add services to the container
builder.Services.AddMemoryCache();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
	app.UseExceptionHandler("/Error");
	// The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
	app.UseHsts();
}

// Get logger for error handling
var logger = app.Services.GetRequiredService<ILogger<Program>>();

app.Use(async (context, next) =>
{
	try
	{
		await next.Invoke();
	}
	catch (Exception ex)
	{
		logger.LogError(ex, "Unhandled exception in request");
		throw;
	}
});

// ACME (Let's Encrypt) HTTP-01 challenges. The certificate client writes extensionless token
// files to .well-known/acme-challenge under the site's physical folder (the app root) or wwwroot.
// Served before the HTTPS redirect, so validation works over plain HTTP, and never reaches the CMS.
var acmeProviders = new[] { app.Environment.ContentRootPath, app.Environment.WebRootPath }
	.Where(root => !string.IsNullOrEmpty(root))
	.Select(root => Path.Combine(root!, ".well-known", "acme-challenge"))
	.Distinct(StringComparer.OrdinalIgnoreCase)
	.Where(dir =>
	{
		// The app pool identity may not be allowed to create folders; use what already exists.
		try { Directory.CreateDirectory(dir); }
		catch (Exception ex) { Log.Warning(ex, "Could not create ACME challenge folder {Dir}", dir); }
		return Directory.Exists(dir);
	})
	.Select(dir => (IFileProvider)new PhysicalFileProvider(dir))
	.ToArray();

app.UseStaticFiles(new StaticFileOptions
{
	RequestPath = "/.well-known/acme-challenge",
	FileProvider = new CompositeFileProvider(acmeProviders),
	ServeUnknownFileTypes = true,
	DefaultContentType = "text/plain"
});

app.UseHttpsRedirection();
app.UseStaticFiles();

// Uploaded files: /uploads/{path} from this site's uploads folder (see UploadServer).
app.Map("/uploads", uploads => uploads.Run(UploadServer.Serve));

app.UseCMSUploaderMiddleware();

app.UseCMSMiddleware();

var testLogger = app.Services.GetRequiredService<ILogger<Program>>();
testLogger.LogInformation("===== APPLICATION STARTED - Serilog is working! =====");

// Make web versions (_w) of any uploaded images that don't have one yet, e.g. ones uploaded
// before resizing existed. Runs in the background so startup isn't held up.
_ = Task.Run(() =>
{
	try
	{
		int made = ImageResizer.CreateMissing(UploadServer.UploadsRoot);
		if (made > 0)
			Log.Information("Created {Count} missing web versions of uploaded images", made);
	}
	catch (Exception ex)
	{
		Log.Warning(ex, "Checking uploaded images for missing web versions failed");
	}
});

app.Run();
