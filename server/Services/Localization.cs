using System.Globalization;
using Microsoft.Extensions.Localization;

namespace BacchusShipping.Services
{
    /// <summary>
    /// English / Swedish messages. The English text in the code is the key; <see cref="SwedishText"/> holds the Swedish.
    /// The language comes from the request's Accept-Language header (the client sends "en" or "sv"); anything else is English.
    /// It is kept per request (async flow), not in the thread culture, so number and date formatting are unaffected.
    /// </summary>
    public static class Text
    {
        private static readonly AsyncLocal<bool> CurrentIsSwedish = new();

        public static bool Swedish
        {
            get => CurrentIsSwedish.Value;
            set => CurrentIsSwedish.Value = value;
        }

        /// <summary>The message in the request's language (English if there is no Swedish for it).</summary>
        public static string T(string english) =>
            Swedish && SwedishText.Messages.TryGetValue(english, out var swedish) ? swedish : english;

        /// <summary><see cref="T"/> with string.Format placeholders: {0}, {1:0}, ...</summary>
        public static string F(string englishFormat, params object[] args) =>
            string.Format(CultureInfo.InvariantCulture, T(englishFormat), args);

        /// <summary>A database text with an optional Swedish version.</summary>
        public static string Pick(string english, string swedish) =>
            Swedish && !string.IsNullOrWhiteSpace(swedish) ? swedish : english;
    }

    /// <summary>Reads the language for this request. Runs first, so every later message uses it.</summary>
    public class LanguageMiddleware
    {
        private readonly RequestDelegate _next;

        public LanguageMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context)
        {
            var header = context.Request.Headers.AcceptLanguage.ToString();
            Text.Swedish = header.TrimStart().StartsWith("sv", StringComparison.OrdinalIgnoreCase);
            // Answers differ by language, so caches must keep one copy per language.
            context.Response.Headers.Append("Vary", "Accept-Language");
            await _next(context);
        }
    }

    /// <summary>Translates the ErrorMessage of validation attributes ([Required(ErrorMessage = "...")] and so on).</summary>
    public class ShopStringLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, Text.T(name), resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, string.Format(CultureInfo.CurrentCulture, Text.T(name), arguments), resourceNotFound: false);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
    }
}
