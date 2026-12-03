using System.Net;
using System.Net.Http;
using CTUScheduler.Infrastructure.Services.Network;
using Xamarin.Android.Net;

namespace CTUScheduler.Android.Services;

public sealed class AndroidCtuHttpHandlerFactory : ICtuHttpHandlerFactory
{
    public HttpMessageHandler CreateHandler(CookieContainer? cookieContainer = null)
    {
        var handler = new AndroidMessageHandler();
        if (cookieContainer is not null)
        {
            handler.CookieContainer = cookieContainer;
        }

        return handler;
    }
}
