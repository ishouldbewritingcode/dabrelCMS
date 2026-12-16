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

app.UseCMSUploaderMiddleware();

app.UseCMSMiddleware();

var testLogger = app.Services.GetRequiredService<ILogger<Program>>();
testLogger.LogInformation("===== APPLICATION STARTED - Serilog is working! =====");

app.Run();
