using System.Globalization;
using Microsoft.Extensions.Localization;

// "Localization" means showing the app in the user's own language (here English or Swedish).
namespace BacchusShipping.Services
{
    /// <summary>
    /// English / Swedish messages. The English text in the code is the key; <see cref="SwedishText"/> holds the Swedish.
    /// The language comes from the request's Accept-Language header (the client sends "en" or "sv"); anything else is English.
    /// It is kept per request (async flow), not in the thread culture, so number and date formatting are unaffected.
    /// </summary>
    /// <example>
    /// <c>Text.T("Out of stock")</c> gives "Out of stock" in English and the Swedish text for a Swedish request.
    /// </example>
    public static class Text
    {
        // AsyncLocal keeps a separate value for each request, even though many requests run at the same time.
        // So one user's Swedish setting never leaks into another user's answer.
        private static readonly AsyncLocal<bool> CurrentIsSwedish = new();

        /// <summary>True when the current request wants Swedish.</summary>
        public static bool Swedish
        {
            get => CurrentIsSwedish.Value;
            set => CurrentIsSwedish.Value = value;
        }

        /// <summary>The message in the request's language (English if there is no Swedish for it).</summary>
        // TryGetValue looks the English text up in the Swedish dictionary; "out var swedish" receives the result.
        public static string T(string english) =>
            Swedish && SwedishText.Messages.TryGetValue(english, out var swedish) ? swedish : english;

        /// <summary><see cref="T"/> with string.Format placeholders: {0}, {1:0}, ...</summary>
        /// <example><c>Text.F("Only {0} left", 3)</c> gives "Only 3 left".</example>
        public static string F(string englishFormat, params object[] args) =>
            string.Format(CultureInfo.InvariantCulture, T(englishFormat), args);

        /// <summary>A database text with an optional Swedish version.</summary>
        /// <remarks>Uses the Swedish column if the request is Swedish and the column is filled in; otherwise the English one.</remarks>
        public static string Pick(string english, string swedish) =>
            Swedish && !string.IsNullOrWhiteSpace(swedish) ? swedish : english;
    }

    /// <summary>Reads the language for this request. Runs first, so every later message uses it.</summary>
    public class LanguageMiddleware
    {
        // The next step in the request pipeline.
        private readonly RequestDelegate _next;

        public LanguageMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context)
        {
            // The browser/client says which language it wants, for example "sv" or "en-GB,en;q=0.9".
            var header = context.Request.Headers.AcceptLanguage.ToString();
            Text.Swedish = header.TrimStart().StartsWith("sv", StringComparison.OrdinalIgnoreCase);
            // Answers differ by language, so caches must keep one copy per language.
            context.Response.Headers.Append("Vary", "Accept-Language");
            // Continue with the rest of the pipeline (the actual work of the request).
            await _next(context);
        }
    }

    /// <summary>Translates the ErrorMessage of validation attributes ([Required(ErrorMessage = "...")] and so on).</summary>
    /// <remarks>
    /// ASP.NET Core asks an <see cref="IStringLocalizer"/> to translate validation messages.
    /// This one simply passes the text on to <see cref="Text.T"/>.
    /// </remarks>
    public class ShopStringLocalizer : IStringLocalizer
    {
        // An "indexer": lets you write localizer["Some text"] to get the translated text.
        public LocalizedString this[string name] => new(name, Text.T(name), resourceNotFound: false);

        // The same, but with placeholders such as {0} filled in from "arguments".
        public LocalizedString this[string name, params object[] arguments] =>
            new(name, string.Format(CultureInfo.CurrentCulture, Text.T(name), arguments), resourceNotFound: false);

        // Required by the interface but not needed here, so it returns an empty list.
        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
    }
}
