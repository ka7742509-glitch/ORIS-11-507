using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.Framework.Results;

public static class ErrorPage
{
    private static readonly IHtmlTemplateRenderer Renderer = new HtmlTemplateRenderer();

    public static string Render(int code, string message, string path)
    {
        var settings = ConfigurationManager.Instance.Settings;
        var model = new
        {
            Code = code,
            Title = TitleFor(code),
            Message = message,
            Path = path,
            HomePath = settings.HomePagePath
        };

        try
        {
            string fullPath = Path.Combine(AppContext.BaseDirectory, "Templates", "NotFound.html");
            return Renderer.RenderFromFile(fullPath, model);
        }
        catch
        {
            return Fallback(code, message, settings.HomePagePath);
        }
    }

    private static string TitleFor(int code) => code switch
    {
        404 => "WE GOT A LITTLE LOST...",
        400 => "BAD REQUEST...",
        401 => "ACCESS RESTRICTED...",
        409 => "CONFLICT...",
        503 => "DATABASE UNAVAILABLE...",
        _ => "SOMETHING WENT WRONG..."
    };

    private static string Fallback(int code, string message, string home)
    {
        string safe = System.Net.WebUtility.HtmlEncode(message);
        return "<!DOCTYPE html><html lang=\"ru\"><head><meta charset=\"utf-8\">" +
               $"<title>{code}</title></head><body style=\"background:#0a0014;color:#fff;font-family:sans-serif;text-align:center;padding:6rem 2rem\">" +
               $"<h1 style=\"font-size:4rem\">{code}</h1><p>{safe}</p>" +
               $"<p><a style=\"color:#abc4e9\" href=\"{home}\">Go to Homepage</a></p></body></html>";
    }
}