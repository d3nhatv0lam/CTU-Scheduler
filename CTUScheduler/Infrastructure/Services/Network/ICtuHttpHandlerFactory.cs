using System.Net;
using System.Net.Http;

namespace CTUScheduler.Infrastructure.Services.Network;

public interface ICtuHttpHandlerFactory
{
    HttpMessageHandler CreateHandler(CookieContainer? cookieContainer = null);
}

public sealed class DefaultCtuHttpHandlerFactory : ICtuHttpHandlerFactory
{
    public HttpMessageHandler CreateHandler(CookieContainer? cookieContainer = null)
    {
        var handler = new HttpClientHandler();
        if (cookieContainer is not null)
        {
            handler.CookieContainer = cookieContainer;
        }

        return handler;
    }
}
