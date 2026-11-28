using System.Net;
using System.Text;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.Handlers;

public sealed class NotFoundHandler : RequestHandler
{
    public override async Task HandleAsync(HttpListenerContext context)
    {
        string requestedPath = context.Request.Url?.LocalPath ?? "/";
        string message = $"We're sorry, but we can't find the page you were looking for ({requestedPath}). In the meantime, try one of these options:";

        byte[] buffer = Encoding.UTF8.GetBytes(ErrorPage.Render(404, message, requestedPath));

        var response = context.Response;
        response.StatusCode = 404;
        response.ContentType = "text/html; charset=utf-8";
        response.ContentLength64 = buffer.Length;
        response.Headers["Server"] = "MiniHttpServer/1.0";
        await response.OutputStream.WriteAsync(buffer);
    }
}