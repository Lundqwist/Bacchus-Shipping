using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BacchusShipping.Services
{
    /// <summary>Turns a <see cref="ShopException"/> into a JSON error with its status code.</summary>
    public class ShopExceptionFilter : IExceptionFilter
    {
        public void OnException(ExceptionContext context)
        {
            if (context.Exception is ShopException shop)
            {
                context.Result = new ObjectResult(new { message = shop.Message }) { StatusCode = shop.StatusCode };
                context.ExceptionHandled = true;
            }
        }
    }

    /// <summary>The React app's routes (keep in step with client/src/App.tsx).</summary>
    public static class ClientRoutes
    {
        private static readonly System.Text.RegularExpressions.Regex Known = new(
            @"^/(|age-check|shop|products|products/\d+|campaigns|login|register|cart|checkout|orders|orders/\d+/confirmation|profile|staff|driver|admin|privacy|terms)/?$",
            System.Text.RegularExpressions.RegexOptions.Compiled | System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        public static bool IsKnown(PathString path) => Known.IsMatch(path.Value ?? "/");
    }

    /// <summary>Security headers for every response (the React app is served from the same origin).</summary>
    public class SecurityHeadersMiddleware
    {
        // No inline scripts (the client is built with INLINE_RUNTIME_CHUNK=false), no third-party hosts:
        // there are no API keys or tracking scripts in the front end.
        private const string ContentSecurityPolicy =
            "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; " +
            "font-src 'self'; connect-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'; object-src 'none'";

        private readonly RequestDelegate _next;

        public SecurityHeadersMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public Task Invoke(HttpContext context)
        {
            var headers = context.Response.Headers;
            headers["Content-Security-Policy"] = ContentSecurityPolicy;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
            return _next(context);
        }
    }
}
