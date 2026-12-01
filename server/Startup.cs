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
    public class Startup
    {
        private const string ClientCorsPolicy = "ClientApp";

        public Startup(IConfiguration configuration, IWebHostEnvironment environment)
        {
            Configuration = configuration;
            Environment = environment;
        }

        public IConfiguration Configuration { get; }
        public IWebHostEnvironment Environment { get; }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddLocalization();
            services.AddControllers(options => options.Filters.Add<ShopExceptionFilter>())
                // Validation messages ([Required(ErrorMessage = ...)] etc.) in the request's language.
                .AddDataAnnotationsLocalization(options =>
                    options.DataAnnotationLocalizerProvider = (_, _) => new ShopStringLocalizer())
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
                    options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
                });

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(Configuration.GetConnectionString("DefaultConnection")));

            services.Configure<ShopOptions>(Configuration.GetSection("Shop"));
            services.AddSingleton(TimeProvider.System);

            services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.Cookie.Name = "bacchus.auth";
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax;
                    // Outside development the cookie is only ever sent over HTTPS.
                    options.Cookie.SecurePolicy = Environment.IsDevelopment()
                        ? CookieSecurePolicy.SameAsRequest
                        : CookieSecurePolicy.Always;
                    options.ExpireTimeSpan = TimeSpan.FromDays(7);
                    options.SlidingExpiration = true;
                    // This is an API: answer with status codes instead of redirecting to a login page.
                    options.Events.OnRedirectToLogin = context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        return Task.CompletedTask;
                    };
                    options.Events.OnRedirectToAccessDenied = context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        return Task.CompletedTask;
                    };
                });
            services.AddAuthorization();

            services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
            services.AddScoped<UserService>();
            services.AddScoped<OrderService>();

            // Spam and brute-force protection for forms: per IP address.
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = async (context, token) =>
                {
                    await context.HttpContext.Response.WriteAsJsonAsync(
                        new { message = Text.T("Too many attempts. Please wait a minute and try again.") }, token);
                };
                options.AddPolicy("forms", context => RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
                options.AddPolicy("analytics", context => RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1) }));
            });

            services.AddResponseCompression(options =>
            {
                options.EnableForHttps = true;
                options.Providers.Add<BrotliCompressionProvider>();
                options.Providers.Add<GzipCompressionProvider>();
                options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[] { "image/svg+xml" });
            });
            services.Configure<BrotliCompressionProviderOptions>(options => options.Level = System.IO.Compression.CompressionLevel.Optimal);
            services.Configure<GzipCompressionProviderOptions>(options => options.Level = System.IO.Compression.CompressionLevel.Optimal);

            services.AddHsts(options =>
            {
                options.MaxAge = TimeSpan.FromDays(365);
                options.IncludeSubDomains = true;
            });
            services.AddHttpsRedirection(options => options.RedirectStatusCode = StatusCodes.Status308PermanentRedirect);

            // Allow the React dev server to call this API directly (normally it goes through the dev proxy).
            services.AddCors(options =>
                options.AddPolicy(ClientCorsPolicy, policy =>
                    policy.WithOrigins("http://localhost:3110")
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .AllowCredentials()));
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            // First, so every message below (errors, rate limits, validation) is in the request's language.
            app.UseMiddleware<LanguageMiddleware>();

            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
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
            var contentTypes = new FileExtensionContentTypeProvider();
            contentTypes.Mappings[".webmanifest"] = "application/manifest+json";
            app.UseStaticFiles(new StaticFileOptions
            {
                ContentTypeProvider = contentTypes,
                OnPrepareResponse = context =>
                {
                    var path = context.Context.Request.Path.Value ?? "";
                    context.Context.Response.Headers[HeaderNames.CacheControl] =
                        path.StartsWith("/static/") ? "public, max-age=31536000, immutable" // file names contain a hash
                        : path.EndsWith(".html") ? "no-cache"
                        : "public, max-age=604800";
                },
            });

            app.UseRouting();
            app.UseCors(ClientCorsPolicy);
            app.UseRateLimiter();
            app.UseAuthentication();
            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapGet("/api", () => Results.Ok(new { name = "Bacchus Shipping API" }));
                // Unknown API paths answer with JSON, not the React page.
                endpoints.Map("/api/{**rest}", () => Results.NotFound(new { message = Text.T("No such API endpoint.") }));

                // Every other path gets the React app. Paths the app doesn't know get status 404,
                // so search engines don't index the "page not found" page as a real page.
                var index = Path.Combine(env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot"), "index.html");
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
