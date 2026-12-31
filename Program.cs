using CareConnectEgypt.Data;
using CareConnectEgypt.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CareConnectEgypt
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Local secrets (gitignored) override appsettings.json
            builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

            // Cloud hosts (Render/Railway/Fly) provide PORT instead of ASPNETCORE_URLS
            var port = Environment.GetEnvironmentVariable("PORT");
            if (!string.IsNullOrWhiteSpace(port) &&
                string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
            {
                builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
            }

            // Resolve SQLite path (DB_PATH env var overrides connection string) and create its folder
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=careconnect.db";
            var dbPath = Environment.GetEnvironmentVariable("DB_PATH");
            if (!string.IsNullOrWhiteSpace(dbPath))
            {
                connectionString = $"Data Source={dbPath}";
            }

            var dataSourceMatch = System.Text.RegularExpressions.Regex.Match(connectionString, @"Data Source\s*=\s*([^;]+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            string? dataDirectory = null;
            if (dataSourceMatch.Success)
            {
                var filePath = dataSourceMatch.Groups[1].Value.Trim();
                if (!filePath.StartsWith(":memory:", StringComparison.OrdinalIgnoreCase))
                {
                    dataDirectory = Path.GetDirectoryName(Path.GetFullPath(filePath));
                    if (!string.IsNullOrEmpty(dataDirectory))
                        Directory.CreateDirectory(dataDirectory);
                }
            }

            // CSRF: every unsafe request needs an antiforgery token (form field
            // or RequestVerificationToken header for JSON calls like chat).
            builder.Services.AddControllersWithViews(options =>
                options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
            builder.Services.AddAntiforgery(options =>
            {
                options.HeaderName = "RequestVerificationToken";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                // SameAsRequest: Secure=Always here throws on plain-http
                // requests; the session cookie below carries the strict policy.
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            });
            builder.Services.AddHttpClient();
            builder.Services.AddAuthorization();
            builder.Services.AddDbContext<CareConnectContext>(options =>
                options.UseSqlite(connectionString));

            // National identity & refill module adapters (swap to official gateways via DI)
            builder.Services.AddScoped<ICivilRegistryAdapter, SimulatedNationalAdapters>();
            builder.Services.AddScoped<IHealthInsuranceAdapter, SimulatedNationalAdapters>();
            builder.Services.AddScoped<ISmsGateway, SimulatedNationalAdapters>();
            builder.Services.AddScoped<IShippingGateway, SimulatedNationalAdapters>();
            builder.Services.AddScoped<AuditService>();
            builder.Services.AddScoped<RefillGuardService>();

            // Persist data-protection keys so login sessions survive restarts
            var keysDirectory = Environment.GetEnvironmentVariable("DP_KEYS_PATH")
                ?? (!string.IsNullOrWhiteSpace(dbPath)
                    ? Path.Combine(Path.GetDirectoryName(dbPath) ?? "/data", "keys")
                    : Path.Combine(AppContext.BaseDirectory, "App_Data", "keys"));
            Directory.CreateDirectory(keysDirectory);
            builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keysDirectory));

            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(60);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                // Secure=Always in real Production (demo off); SameAsRequest in
                // demo/local http so presentation testing keeps working.
                options.Cookie.SecurePolicy = builder.Environment.IsProduction() && !DemoMode.IsEnabled
                    ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
            });

            var app = builder.Build();

            // Ensure DB created. Demo data is seeded only when explicitly
            // allowed (SEED_DEMO_DATA=true, or Development by default).
            using (var scope = app.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<CareConnectContext>();
                if (DemoMode.SeedDemoData)
                {
                    DbSeeder.Seed(context);
                }
                else
                {
                    context.Database.EnsureCreated();
                    NationalDbSeeder.EnsureNationalSchema(context);
                }
            }

            app.UseForwardedHeaders(new ForwardedHeadersOptions
            {
                ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
            });

            // Optional Basic auth for requests arriving through a public Cloudflare Tunnel.
            // LAN access (without Cloudflare headers) stays open for local testing.
            var tunnelUser = Environment.GetEnvironmentVariable("TUNNEL_AUTH_USER");
            var tunnelPass = Environment.GetEnvironmentVariable("TUNNEL_AUTH_PASS");
            if (!string.IsNullOrWhiteSpace(tunnelUser) && !string.IsNullOrWhiteSpace(tunnelPass))
            {
                app.Use(async (context, next) =>
                {
                    var fromTunnel = context.Request.Headers.ContainsKey("Cf-Connecting-Ip") ||
                                     context.Request.Headers.ContainsKey("Cf-Ray");
                    if (fromTunnel)
                    {
                        var authorized = false;
                        var header = context.Request.Headers["Authorization"].ToString();
                        if (header.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
                        {
                            try
                            {
                                var decoded = System.Text.Encoding.UTF8.GetString(
                                    Convert.FromBase64String(header.Substring(6).Trim()));
                                var parts = decoded.Split(':', 2);
                                authorized = parts.Length == 2 &&
                                             string.Equals(parts[0], tunnelUser, StringComparison.Ordinal) &&
                                             string.Equals(parts[1], tunnelPass, StringComparison.Ordinal);
                            }
                            catch (FormatException)
                            {
                                authorized = false;
                            }
                        }

                        if (!authorized)
                        {
                            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            context.Response.Headers["WWW-Authenticate"] = "Basic realm=\"CareConnect Egypt\"";
                            return;
                        }
                    }

                    await next();
                });
            }

            app.UseSession();

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();
            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
