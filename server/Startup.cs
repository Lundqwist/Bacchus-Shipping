using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using BacchusShipping.Models;
using BacchusShipping.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;

namespace BacchusShipping
{
    /// <summary>
    /// Configures the web server. It has two jobs:
    /// <list type="number">
    /// <item><see cref="ConfigureServices"/> registers the "services" (helpers) the app can use, such as the database.</item>
    /// <item><see cref="Configure"/> sets up the "middleware pipeline": the list of steps every web request passes through.</item>
    /// </list>
    /// </summary>
    public class Startup
    {
        // A constant name for the CORS rule below, so the same text is used in both places.
        private const string ClientCorsPolicy = "ClientApp";

        // The constructor runs when the class is created. .NET passes in the configuration
        // (settings from appsettings.json and environment variables) and the environment (Development/Production).
        public Startup(IConfiguration configuration, IWebHostEnvironment environment)
        {
            Configuration = configuration;
            Environment = environment;
        }

        // Properties that keep the values given to the constructor, so the methods below can use them.
        public IConfiguration Configuration { get; }
        public IWebHostEnvironment Environment { get; }

        /// <summary>
        /// Registers services in the "dependency injection" container. Later, when a class (such as a controller)
        /// asks for one of these services in its constructor, .NET creates it and hands it over automatically.
        /// </summary>
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddLocalization();
            // Controllers are the classes that answer API requests (see the Controllers folder).
            // ShopExceptionFilter turns our own errors into tidy JSON answers.
            services.AddControllers(options => options.Filters.Add<ShopExceptionFilter>())
                // Validation messages ([Required(ErrorMessage = ...)] etc.) in the request's language.
                .AddDataAnnotationsLocalization(options =>
                    options.DataAnnotationLocalizerProvider = (_, _) => new ShopStringLocalizer())
                // Settings for turning C# objects into JSON text.
                .AddJsonOptions(options =>
                {
                    // If two objects point at each other (an Order has Items, an Item has its Order),
                    // skip the loop instead of crashing.
                    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
                    // Always include every property, even when its value is null.
                    options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
                });

            // The database: Entity Framework Core talking to MySQL (local development, the default) or
            // SQL Server (the Azure demo, Database__Provider=SqlServer).
            // The connection string comes from user secrets (Development) or an environment variable,
            // never from a committed file, so each computer keeps its own database password.
            var connectionString = Configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "No database connection string. For local MySQL, in the server folder run: dotnet user-secrets set " +
                    "\"ConnectionStrings:DefaultConnection\" \"Server=127.0.0.1;Port=3306;Database=bacchus_shipping;" +
                    "User ID=bacchus_app;Password=...;\" (or set the ConnectionStrings__DefaultConnection environment variable).");
            }
            var provider = Configuration["Database:Provider"] ?? "MySql";
            if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
            {
                // Code keeps asking for ApplicationDbContext and gets SqlServerDbContext, which owns the
                // SQL Server migrations. The Azure SQL free tier pauses when idle and takes a while to wake up,
                // so failed connections are retried and the command timeout is generous.
                services.AddDbContext<ApplicationDbContext, SqlServerDbContext>(options =>
                    options.UseSqlServer(connectionString, sql =>
                    {
                        sql.EnableRetryOnFailure(maxRetryCount: 6, maxRetryDelay: TimeSpan.FromSeconds(15), errorNumbersToAdd: null);
                        sql.CommandTimeout(60);
                    }));
            }
            else if (provider.Equals("MySql", StringComparison.OrdinalIgnoreCase))
            {
                services.AddDbContext<ApplicationDbContext>(options =>
                    options.UseMySQL(connectionString));
            }
            else
            {
                throw new InvalidOperationException($"Unknown Database:Provider \"{provider}\". Use MySql or SqlServer.");
            }

            // Read the "Shop" section of appsettings.json into a ShopOptions object.
            services.Configure<ShopOptions>(Configuration.GetSection("Shop"));
            // The clock. Asking for a TimeProvider instead of using DateTime.Now directly
            // lets the tests use a fake clock with a fixed time.
            services.AddSingleton(TimeProvider.System);

            // Authentication = finding out WHO is making the request.
            // Here a signed-in user is remembered with a cookie stored in the browser.
            services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.Cookie.Name = "bacchus.auth";
                    // HttpOnly: JavaScript in the page cannot read the cookie (protects against stolen logins).
                    options.Cookie.HttpOnly = true;
                    // Lax: the browser does not send the cookie with most requests started by other websites.
                    options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax;
                    // Outside development the cookie is only ever sent over HTTPS.
                    options.Cookie.SecurePolicy = Environment.IsDevelopment()
                        ? CookieSecurePolicy.SameAsRequest
                        : CookieSecurePolicy.Always;
                    // Stay signed in for 7 days; "sliding" means the 7 days restart while the user keeps using the site.
                    options.ExpireTimeSpan = TimeSpan.FromDays(7);
                    options.SlidingExpiration = true;
                    // This is an API: answer with status codes instead of redirecting to a login page.
                    options.Events.OnRedirectToLogin = context =>
                    {
                        // 401 Unauthorized = "you are not signed in".
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        return Task.CompletedTask;
                    };
                    options.Events.OnRedirectToAccessDenied = context =>
                    {
                        // 403 Forbidden = "you are signed in, but not allowed to do this".
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        return Task.CompletedTask;
                    };
                });
            // Authorization = deciding what a signed-in user is ALLOWED to do (checked by [Authorize] on controllers).
            services.AddAuthorization();

            // Service lifetimes:
            //  - Singleton: one object shared by the whole app for as long as it runs.
            //  - Scoped: a new object for every web request.
            services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
            services.AddScoped<UserService>();
            services.AddScoped<OrderService>();

            // Spam and brute-force protection for forms: per IP address.
            // A "rate limiter" refuses requests when someone sends too many in a short time.
            services.AddRateLimiter(options =>
            {
                // 429 Too Many Requests is the standard status code for this.
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = async (context, token) =>
                {
                    await context.HttpContext.Response.WriteAsJsonAsync(
                        new { message = Text.T("Too many attempts. Please wait a minute and try again.") }, token);
                };
                // "forms": at most 10 requests per minute from the same IP address (used on login, register, etc.).
                options.AddPolicy("forms", context => RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
                // "analytics": at most 120 requests per minute (used for counting product views).
                options.AddPolicy("analytics", context => RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1) }));
            });

            // Compress (zip) the answers so pages load faster. Brotli is tried first, then Gzip.
            services.AddResponseCompression(options =>
            {
                options.EnableForHttps = true;
                options.Providers.Add<BrotliCompressionProvider>();
                options.Providers.Add<GzipCompressionProvider>();
                // Also compress SVG images (they are text, so they shrink a lot).
                options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[] { "image/svg+xml" });
            });
            services.Configure<BrotliCompressionProviderOptions>(options => options.Level = System.IO.Compression.CompressionLevel.Optimal);
            services.Configure<GzipCompressionProviderOptions>(options => options.Level = System.IO.Compression.CompressionLevel.Optimal);

            // HSTS tells browsers "only ever visit this site over HTTPS" for the given time.
            services.AddHsts(options =>
            {
                options.MaxAge = TimeSpan.FromDays(365);
                options.IncludeSubDomains = true;
            });
            // Plain HTTP requests are sent on to the HTTPS address (308 = permanent redirect).
            services.AddHttpsRedirection(options => options.RedirectStatusCode = StatusCodes.Status308PermanentRedirect);

            // Allow the React dev server to call this API directly (normally it goes through the dev proxy).
            // CORS (Cross-Origin Resource Sharing) is the browser rule that blocks pages on one address
            // from calling an API on another address unless the API says it is allowed.
            services.AddCors(options =>
                options.AddPolicy(ClientCorsPolicy, policy =>
                    policy.WithOrigins("http://localhost:3110")
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .AllowCredentials()));
        }

        /// <summary>
        /// Builds the request pipeline. Every incoming request passes through these steps
        /// in the order they are added here, so the order matters.
        /// </summary>
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            // First, so every message below (errors, rate limits, validation) is in the request's language.
            app.UseMiddleware<LanguageMiddleware>();

            if (env.IsDevelopment())
            {
                // While developing, show a detailed error page to help find bugs.
                app.UseDeveloperExceptionPage();
            }
            else
            {
                // On a real server, never show error details to visitors; just send a short message.
                app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
                {
                    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                    await context.Response.WriteAsJsonAsync(new { message = Text.T("Something went wrong on our side.") });
                }));
                // Force HTTPS: redirect plain HTTP and tell browsers to use HTTPS for a year.
                app.UseHsts();
                app.UseHttpsRedirection();
            }

            app.UseResponseCompression();
            app.UseMiddleware<SecurityHeadersMiddleware>();

            // The built React app (client/build copied to wwwroot by scripts/publish.ps1).
            // UseStaticFiles sends files (HTML, JavaScript, CSS, images) straight from the wwwroot folder.
            var contentTypes = new FileExtensionContentTypeProvider();
            // Teach the server what kind of file ".webmanifest" is, so the browser understands it.
            contentTypes.Mappings[".webmanifest"] = "application/manifest+json";
            app.UseStaticFiles(new StaticFileOptions
            {
                ContentTypeProvider = contentTypes,
                // Runs before each file is sent: tells the browser how long it may keep (cache) the file.
                OnPrepareResponse = context =>
                {
                    var path = context.Context.Request.Path.Value ?? "";
                    context.Context.Response.Headers[HeaderNames.CacheControl] =
                        path.StartsWith("/static/") ? "public, max-age=31536000, immutable" // file names contain a hash
                        : path.EndsWith(".html") ? "no-cache"                               // always check for a new version
                        : "public, max-age=604800";                                         // everything else: one week
                },
            });

            // Routing works out which controller method should answer the request's address (URL).
            app.UseRouting();
            app.UseCors(ClientCorsPolicy);
            app.UseRateLimiter();
            // Who is the user? (reads the login cookie) ...
            app.UseAuthentication();
            // ... and are they allowed to do this?
            app.UseAuthorization();

            // Endpoints are the final destinations of requests.
            app.UseEndpoints(endpoints =>
            {
                // All controller classes with [Route] attributes.
                endpoints.MapControllers();
                // A simple check that the API is running: GET /api answers with its name.
                endpoints.MapGet("/api", () => Results.Ok(new { name = "Bacchus Shipping API" }));
                // Unknown API paths answer with JSON, not the React page.
                endpoints.Map("/api/{**rest}", () => Results.NotFound(new { message = Text.T("No such API endpoint.") }));

                // Every other path gets the React app. Paths the app doesn't know get status 404,
                // so search engines don't index the "page not found" page as a real page.
                var index = Path.Combine(env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot"), "index.html");
                // Only when the React app has been built and copied in (not during normal development).
                if (File.Exists(index))
                {
                    endpoints.MapFallback(async context =>
                    {
                        context.Response.StatusCode = ClientRoutes.IsKnown(context.Request.Path)
                            ? StatusCodes.Status200OK
                            : StatusCodes.Status404NotFound;
                        context.Response.ContentType = "text/html; charset=utf-8";
                        context.Response.Headers[HeaderNames.CacheControl] = "no-cache";
                        await context.Response.SendFileAsync(index);
                    });
                }
            });
        }
    }
}
