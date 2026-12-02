using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

// Small helper classes for the web server itself (not shop logic).
namespace BacchusShipping.Services
{
    /// <summary>Turns a <see cref="ShopException"/> into a JSON error with its status code.</summary>
    /// <remarks>
    /// An "exception filter" runs whenever a controller method throws an exception (an error).
    /// Our own code throws <see cref="ShopException"/> for expected problems ("out of stock", "too young", ...),
    /// and this filter turns them into an answer like <c>{ "message": "Out of stock" }</c> with the right status code.
    /// Other exceptions are left alone, so they become a normal "500 server error".
    /// </remarks>
    public class ShopExceptionFilter : IExceptionFilter
    {
        public void OnException(ExceptionContext context)
        {
            // "is ShopException shop" checks the type AND, if it matches, puts it in the variable "shop".
            if (context.Exception is ShopException shop)
            {
                context.Result = new ObjectResult(new { message = shop.Message }) { StatusCode = shop.StatusCode };
                // Tell ASP.NET Core we dealt with the error, so it does not treat it as a crash.
                context.ExceptionHandled = true;
            }
        }
    }

    /// <summary>The React app's routes (keep in step with client/src/App.tsx).</summary>
    public static class ClientRoutes
    {
        // A regular expression (a text pattern) that matches every page address the React app knows.
        // ^ = start, $ = end, | = "or", \d+ = one or more digits (an id), /? = an optional slash at the end.
        // "Compiled" makes it faster, "IgnoreCase" lets /Shop match /shop.
        private static readonly System.Text.RegularExpressions.Regex Known = new(
            @"^/(|age-check|shop|products|products/\d+|campaigns|login|register|cart|checkout|orders|orders/\d+/confirmation|profile|staff|driver|admin|privacy|terms)/?$",
            System.Text.RegularExpressions.RegexOptions.Compiled | System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        /// <summary>True if the path is a page the React app has (so it should not get a 404 status).</summary>
        public static bool IsKnown(PathString path) => Known.IsMatch(path.Value ?? "/");
    }

    /// <summary>Security headers for every response (the React app is served from the same origin).</summary>
    /// <remarks>
    /// "Middleware" is a step in the request pipeline (see Startup.Configure). This one adds
    /// HTTP headers that tell the browser to switch on extra security protections.
    /// </remarks>
    public class SecurityHeadersMiddleware
    {
        // No inline scripts (the client is built with INLINE_RUNTIME_CHUNK=false), no third-party hosts:
        // there are no API keys or tracking scripts in the front end.
        // 'self' means "only from this same website". This stops injected scripts from other sites from running.
        private const string ContentSecurityPolicy =
            "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; " +
            "font-src 'self'; connect-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'; object-src 'none'";

        // The next step in the pipeline. Each middleware calls the next one when it is done.
        private readonly RequestDelegate _next;

        public SecurityHeadersMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        // Called once for every request.
        public Task Invoke(HttpContext context)
        {
            var headers = context.Response.Headers;
            headers["Content-Security-Policy"] = ContentSecurityPolicy;
            // Don't let the browser guess a file's type; trust the Content-Type we send.
            headers["X-Content-Type-Options"] = "nosniff";
            // Don't allow other sites to show our pages inside a frame (protects against "clickjacking").
            headers["X-Frame-Options"] = "DENY";
            // When following a link to another site, only tell it our domain, not the full page address.
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            // The site never needs the camera, microphone, location or payment features, so turn them off.
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
            // Keep our pages in their own browser "group", separate from windows opened by other sites.
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
            // Pass the request on to the next step.
            return _next(context);
        }
    }
}
