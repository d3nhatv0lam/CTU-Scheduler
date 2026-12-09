using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using CTUScheduler.Core.Exceptions;
using CTUScheduler.Core.Networking;
using CTUScheduler.Infrastructure.Sites.CTU.Endpoints;
using CTUScheduler.Infrastructure.Services.Network;
using CTUScheduler.Infrastructure.Sites.CTU.Clients;
using CTUScheduler.Infrastructure.Sites.CTU.Models.Auth;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace CTUScheduler.Tests.Infrastructure.Sites.CTU;

public class LegacyAuthClientTests
{
    private static readonly IOptions<CtuHttpClientOptions> DefaultHttpOptions = Options.Create(new CtuHttpClientOptions());
    private static readonly ICtuHttpHandlerFactory DefaultHandlerFactory = new DefaultCtuHttpHandlerFactory();
    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _handler;

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler)
            => _handler = (request, _) => Task.FromResult(handler(request));

        public StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
            => _handler = handler;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => _handler(request, cancellationToken);
    }

    private sealed class DelegateCtuHttpHandlerFactory(Func<CookieContainer?, HttpMessageHandler> create) : ICtuHttpHandlerFactory
    {
        public HttpMessageHandler CreateHandler(CookieContainer? cookieContainer = null) => create(cookieContainer);
    }

    [Fact]
    public async Task PingAuthServerAsync_WhenCaptchaPageReturned_ReturnsCaptchaBlocked()
    {
        const string captchaHtml = """
            <html>
            <body>
                <form action="/captcha_resp" method="post">
                    <img src="/captcha.gif" />
                    <input type="text" name="captcha_resp_txt" />
                </form>
            </body>
            </html>
            """;
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(captchaHtml, Encoding.UTF8, "text/html")
        });
        var client = new LegacyAuthClient(new HttpClient(handler), NullLogger<LegacyAuthClient>.Instance, DefaultHttpOptions, DefaultHandlerFactory);

        var status = await client.PingAuthServerAsync();

        status.Should().Be(AuthServerStatus.CaptchaBlocked);
    }

    [Fact]
    public async Task PingAuthServerAsync_WhenSuccessWithoutCaptcha_ReturnsHealthy()
    {
        const string redirectHtml = "<html><head><meta http-equiv=\"refresh\" content=\"0;url=...\" /></head></html>";
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(redirectHtml, Encoding.UTF8, "text/html")
        });
        var client = new LegacyAuthClient(new HttpClient(handler), NullLogger<LegacyAuthClient>.Instance, DefaultHttpOptions, DefaultHandlerFactory);

        var status = await client.PingAuthServerAsync();

        status.Should().Be(AuthServerStatus.Healthy);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, AuthServerStatus.Maintenance)]
    [InlineData(HttpStatusCode.BadGateway, AuthServerStatus.Maintenance)]
    [InlineData(HttpStatusCode.NotFound, AuthServerStatus.Unreachable)]
    public async Task PingAuthServerAsync_WhenHttpErrorReturned_ReturnsExpectedStatus(
        HttpStatusCode httpStatus,
        AuthServerStatus expected)
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(httpStatus));
        var client = new LegacyAuthClient(new HttpClient(handler), NullLogger<LegacyAuthClient>.Instance, DefaultHttpOptions, DefaultHandlerFactory);

        var status = await client.PingAuthServerAsync();

        status.Should().Be(expected);
    }

    [Fact]
    public async Task AuthenticateAsync_WhenTokenBootstrapPostReturnsCaptcha_ThrowsCaptchaBlockedException()
    {
        const string captchaHtml = "<html><body><form action=\"/captcha_resp\"><img src=\"/captcha.gif\" /></form></body></html>";
        var requests = new List<(HttpMethod Method, Uri? Uri)>();
        var pingClient = new HttpClient(new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
        var client = new LegacyAuthClient(
            pingClient,
            NullLogger<LegacyAuthClient>.Instance,
            DefaultHttpOptions,
            new DelegateCtuHttpHandlerFactory(_ => new StubHttpMessageHandler(req =>
            {
                requests.Add((req.Method, req.RequestUri));
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(captchaHtml, Encoding.UTF8, "text/html")
                };
            })));

        var act = () => client.AuthenticateAsync("B2000001", "secret");

        await act.Should().ThrowAsync<CaptchaBlockedException>();
        requests.Should().Equal((HttpMethod.Post, HtqlEndpoints.LegacyLogin));
    }

    [Fact]
    public async Task AuthenticateAsync_WhenLoginPostReturnsCaptcha_ThrowsCaptchaBlockedException()
    {
        const string captchaHtml = "<html><body><form action=\"/captcha_resp\"><img src=\"/captcha.gif\" /></form></body></html>";
        var requests = new List<(HttpMethod Method, Uri? Uri)>();
        int legacyAttempt = 0;
        var pingClient = new HttpClient(new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
        var client = new LegacyAuthClient(
            pingClient,
            NullLogger<LegacyAuthClient>.Instance,
            DefaultHttpOptions,
            new DelegateCtuHttpHandlerFactory(_ => new StubHttpMessageHandler(req =>
            {
                requests.Add((req.Method, req.RequestUri));
                legacyAttempt++;
                string html = legacyAttempt == 1 ? CreateLegacyTokenHtml() : captchaHtml;
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(html, Encoding.UTF8, "text/html")
                };
            })));

        var act = () => client.AuthenticateAsync("B2000001", "secret");

        await act.Should().ThrowAsync<CaptchaBlockedException>();
        requests.Should().Equal(
            (HttpMethod.Post, HtqlEndpoints.LegacyLogin),
            (HttpMethod.Post, HtqlEndpoints.LegacyLogin));
    }

    [Fact]
    public async Task AuthenticateAsync_WhenLoginTokenMissingInBootstrapHtml_ThrowsInvalidOperationException()
    {
        var requests = new List<(HttpMethod Method, Uri? Uri)>();
        var pingClient = new HttpClient(new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
        var client = new LegacyAuthClient(
            pingClient,
            NullLogger<LegacyAuthClient>.Instance,
            DefaultHttpOptions,
            new DelegateCtuHttpHandlerFactory(_ => new StubHttpMessageHandler(req =>
            {
                requests.Add((req.Method, req.RequestUri));
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("<html><body><form><input name=\"__ncforminfo\" value=\"abc\" /></form></body></html>", Encoding.UTF8, "text/html")
                };
            })));

        var act = () => client.AuthenticateAsync("B2303830", "secret");

        await act.Should().ThrowAsync<InvalidOperationException>();
        requests.Should().Equal((HttpMethod.Post, HtqlEndpoints.LegacyLogin));
    }

    [Theory]
    [InlineData("""
        <script>
            alert('Ban da nhap sai ma so sinh vien hoac mat khau!');
            location.href = '../logout.php';
        </script>
        """)]
    [InlineData("""
        <script>
            alert('Ma so sinh vien hoac mat khau khong dung!');
            location.href='../logout.php';
        </script>
        """)]
    [InlineData("""
        <script>
            alert('Sai tên đăng nhập hoặc mật khẩu!');
            location.href='../logout.php';
        </script>
        """)]
    public async Task AuthenticateAsync_WhenLoginPostReturnsInvalidCredentialsScript_ThrowsInvalidCredentialsImmediately(
        string invalidHtml)
    {
        var requests = new List<(HttpMethod Method, Uri? Uri)>();
        int legacyAttempt = 0;
        var pingClient = new HttpClient(new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
        var client = new LegacyAuthClient(
            pingClient,
            NullLogger<LegacyAuthClient>.Instance,
            DefaultHttpOptions,
            new DelegateCtuHttpHandlerFactory(_ => new StubHttpMessageHandler(req =>
            {
                requests.Add((req.Method, req.RequestUri));
                legacyAttempt++;
                string html = legacyAttempt == 1 ? CreateLegacyTokenHtml() : invalidHtml;
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(html, Encoding.UTF8, "text/html")
                };
            })));

        var act = () => client.AuthenticateAsync("B2303830", "wrong-pass");

        await act.Should().ThrowAsync<InvalidCredentialsException>()
            .WithMessage("Mã số đăng nhập hoặc Mật khẩu không đúng.");
        requests.Should().Equal(
            (HttpMethod.Post, HtqlEndpoints.LegacyLogin),
            (HttpMethod.Post, HtqlEndpoints.LegacyLogin));
    }

    [Fact]
    public async Task OrchestratorPingAuthServerAsync_WhenSsoCaptchaBlockedAndLegacyUnreachable_PreservesCaptchaBlocked()
    {
        var ssoCaptchaHandler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("<form action=\"/captcha_resp\"></form>", Encoding.UTF8, "text/html")
        });
        var legacyUnreachableHandler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));

        var httpClientFactory = Substitute.For<IHttpClientFactory>();
        httpClientFactory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(ssoCaptchaHandler));

        var ssoClient = new AuthClient(
            httpClientFactory,
            new HttpClient(ssoCaptchaHandler),
            NullLogger<AuthClient>.Instance,
            DefaultHttpOptions,
            DefaultHandlerFactory);
        var legacyClient = new LegacyAuthClient(
            new HttpClient(legacyUnreachableHandler),
            NullLogger<LegacyAuthClient>.Instance,
            DefaultHttpOptions,
            DefaultHandlerFactory);
        var orchestrator = new AuthClientOrchestrator(
            ssoClient,
            legacyClient,
            NullLogger<AuthClientOrchestrator>.Instance);

        var status = await orchestrator.PingAuthServerAsync();

        status.Should().Be(AuthServerStatus.CaptchaBlocked);
    }

    [Fact]
    public async Task AuthenticateAsync_WhenLegacyLoginSucceeds_WarmsUpStudentHomeBeforeDkmhLogin()
    {
        var requests = new List<(HttpMethod Method, Uri? Uri)>();
        var legacyPostPayloads = new List<Dictionary<string, string>>();
        int legacyAttempt = 0;
        string testJwt = CreateTestJwt("B2303830");

        var pingClient = new HttpClient(new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
        var client = new LegacyAuthClient(
            pingClient,
            NullLogger<LegacyAuthClient>.Instance,
            DefaultHttpOptions,
            new DelegateCtuHttpHandlerFactory(cookies => new StubHttpMessageHandler(async (req, ct) =>
            {
                requests.Add((req.Method, req.RequestUri));

                if (req.RequestUri == HtqlEndpoints.LegacyLogin)
                {
                    legacyPostPayloads.Add(await ReadFormFieldsAsync(req, ct));
                    legacyAttempt++;

                    if (legacyAttempt == 1)
                    {
                        return new HttpResponseMessage(HttpStatusCode.OK)
                        {
                            Content = new StringContent(
                                CreateLegacyTokenHtml("abc123", "xyz789", "nc-info&amp;part&#43;1"),
                                Encoding.UTF8,
                                "text/html")
                        };
                    }

                    cookies!.Add(new Cookie("PHPSESSID", "php-sess-1", "/", HtqlEndpoints.LegacyLogin.Host));
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("<script>location.href = 'hindex.php';</script>", Encoding.UTF8, "text/html")
                    };
                }

                if (req.RequestUri == HtqlEndpoints.StudentHome)
                {
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("<html><body><form name=\"frmDuLieuDindex\"></form></body></html>", Encoding.UTF8, "text/html")
                    };
                }

                if (req.RequestUri == DkmhEndpoints.Login)
                {
                    cookies!.Add(DkmhEndpoints.BaseDomain, new Cookie("access_token", testJwt));
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("<html><body>OK</body></html>", Encoding.UTF8, "text/html")
                    };
                }

                return new HttpResponseMessage(HttpStatusCode.NotFound);
            })));

        var session = await client.AuthenticateAsync("B2303830", "secret");

        requests.Should().Equal(
            (HttpMethod.Post, HtqlEndpoints.LegacyLogin),
            (HttpMethod.Post, HtqlEndpoints.LegacyLogin),
            (HttpMethod.Get, HtqlEndpoints.StudentHome),
            (HttpMethod.Post, DkmhEndpoints.Login));
        legacyPostPayloads.Should().HaveCount(2);
        legacyPostPayloads[0].Should().Equal(new Dictionary<string, string>
        {
            ["txtDinhDanh"] = "B2303830",
            ["txtMatKhau"] = "secret",
            ["login"] = string.Empty
        });
        legacyPostPayloads[1].Should().Equal(new Dictionary<string, string>
        {
            ["txtDinhDanh"] = "B2303830",
            ["txtMatKhau"] = "secret",
            ["login"] = string.Empty,
            ["_lg_token"] = "abc123xyz789",
            ["__ncforminfo"] = "nc-info&part+1"
        });
        session.StudentId.Should().Be("B2303830");
        session.Htql.Should().NotBeNull();
        session.Htql!.Cookies.Should().ContainKey("PHPSESSID").WhoseValue.Should().Be("php-sess-1");
    }

    [Fact]
    public async Task AuthenticateAsync_WhenNcFormInfoMissingAndMultiPartSingleQuotedToken_OmitsNcFormInfoAndAuthenticates()
    {
        var legacyPostPayloads = new List<Dictionary<string, string>>();
        int legacyAttempt = 0;
        string testJwt = CreateTestJwt("B2303830");
        const string tokenHtmlWithoutNcFormInfo = """
            <html>
            <body>
                <form method="post">
                    <input type="hidden" id="_lgt" name="_lg_token" value="" />
                </form>
                <script>
                    document.getElementById('_lgt').value = 'part1' + 'part2' + 'part3';
                </script>
            </body>
            </html>
            """;

        var pingClient = new HttpClient(new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
        var client = new LegacyAuthClient(
            pingClient,
            NullLogger<LegacyAuthClient>.Instance,
            DefaultHttpOptions,
            new DelegateCtuHttpHandlerFactory(cookies => new StubHttpMessageHandler(async (req, ct) =>
            {
                if (req.RequestUri == HtqlEndpoints.LegacyLogin)
                {
                    legacyPostPayloads.Add(await ReadFormFieldsAsync(req, ct));
                    legacyAttempt++;

                    if (legacyAttempt == 1)
                    {
                        return new HttpResponseMessage(HttpStatusCode.OK)
                        {
                            Content = new StringContent(tokenHtmlWithoutNcFormInfo, Encoding.UTF8, "text/html")
                        };
                    }

                    cookies!.Add(new Cookie("PHPSESSID", "php-sess-2", "/", HtqlEndpoints.LegacyLogin.Host));
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("<script>location.href = 'hindex.php';</script>", Encoding.UTF8, "text/html")
                    };
                }

                if (req.RequestUri == HtqlEndpoints.StudentHome)
                {
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("<html><body>OK</body></html>", Encoding.UTF8, "text/html")
                    };
                }

                if (req.RequestUri == DkmhEndpoints.Login)
                {
                    cookies!.Add(DkmhEndpoints.BaseDomain, new Cookie("access_token", testJwt));
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("<html><body>OK</body></html>", Encoding.UTF8, "text/html")
                    };
                }

                return new HttpResponseMessage(HttpStatusCode.NotFound);
            })));

        var session = await client.AuthenticateAsync("B2303830", "secret");

        legacyPostPayloads.Should().HaveCount(2);
        legacyPostPayloads[1].Should().Equal(new Dictionary<string, string>
        {
            ["txtDinhDanh"] = "B2303830",
            ["txtMatKhau"] = "secret",
            ["login"] = string.Empty,
            ["_lg_token"] = "part1part2part3"
        });
        session.StudentId.Should().Be("B2303830");
    }

    [Fact]
    public async Task AuthenticateAsync_WhenStudentHomeReturnsServerError_ContinuesGracefully()
    {
        int legacyAttempt = 0;
        string testJwt = CreateTestJwt("B2303830");
        var pingClient = new HttpClient(new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
        var client = new LegacyAuthClient(
            pingClient,
            NullLogger<LegacyAuthClient>.Instance,
            DefaultHttpOptions,
            new DelegateCtuHttpHandlerFactory(cookies => new StubHttpMessageHandler(req =>
            {
                if (req.RequestUri == HtqlEndpoints.LegacyLogin)
                {
                    legacyAttempt++;
                    if (legacyAttempt == 1)
                    {
                        return new HttpResponseMessage(HttpStatusCode.OK)
                        {
                            Content = new StringContent(CreateLegacyTokenHtml(), Encoding.UTF8, "text/html")
                        };
                    }

                    cookies!.Add(new Cookie("PHPSESSID", "php-sess-1", "/", HtqlEndpoints.LegacyLogin.Host));
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("<script>location.href = 'hindex.php';</script>", Encoding.UTF8, "text/html")
                    };
                }

                if (req.RequestUri == HtqlEndpoints.StudentHome)
                {
                    return new HttpResponseMessage(HttpStatusCode.InternalServerError);
                }

                if (req.RequestUri == DkmhEndpoints.Login)
                {
                    cookies!.Add(DkmhEndpoints.BaseDomain, new Cookie("access_token", testJwt));
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent("<html><body>OK</body></html>", Encoding.UTF8, "text/html")
                    };
                }

                return new HttpResponseMessage(HttpStatusCode.NotFound);
            })));

        var session = await client.AuthenticateAsync("B2303830", "secret");

        session.StudentId.Should().Be("B2303830");
        session.Dkmh.AccessToken.Should().Be(testJwt);
    }

    [Fact]
    public async Task AuthenticateAsync_WhenStudentHomeReturnsCaptcha_ThrowsCaptchaBlockedException()
    {
        const string captchaHtml = "<html><body><form action=\"/captcha_resp\"><img src=\"/captcha.gif\" /></form></body></html>";
        int legacyAttempt = 0;
        var pingClient = new HttpClient(new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
        var client = new LegacyAuthClient(
            pingClient,
            NullLogger<LegacyAuthClient>.Instance,
            DefaultHttpOptions,
            new DelegateCtuHttpHandlerFactory(_ => new StubHttpMessageHandler(req =>
            {
                if (req.RequestUri == HtqlEndpoints.LegacyLogin)
                {
                    legacyAttempt++;
                    string html = legacyAttempt == 1
                        ? CreateLegacyTokenHtml()
                        : "<script>location.href = 'hindex.php';</script>";
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent(html, Encoding.UTF8, "text/html")
                    };
                }

                if (req.RequestUri == HtqlEndpoints.StudentHome)
                {
                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent(captchaHtml, Encoding.UTF8, "text/html")
                    };
                }

                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("<html><body>OK</body></html>", Encoding.UTF8, "text/html")
                };
            })));

        var act = () => client.AuthenticateAsync("B2303830", "secret");

        await act.Should().ThrowAsync<CaptchaBlockedException>();
    }

    [Fact]
    public async Task AuthClient_CompleteAuthenticationAsync_WarmsUpStudentHomeAfterSsoPost()
    {
        var requests = new List<(HttpMethod Method, Uri? Uri)>();
        using var httpClient = new HttpClient(new StubHttpMessageHandler(req =>
        {
            requests.Add((req.Method, req.RequestUri));
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("<html><body>OK</body></html>", Encoding.UTF8, "text/html")
            };
        }));

        bool result = await AuthClient.CompleteAuthenticationAsync(
            httpClient,
            new SamlLoginContext("saml-payload"),
            NullLogger.Instance);

        result.Should().BeTrue();
        requests.Should().Equal(
            (HttpMethod.Post, HtqlEndpoints.SsoAuth),
            (HttpMethod.Get, HtqlEndpoints.StudentHome));
    }

    [Fact]
    public async Task AuthClient_AuthenticateAsync_UsesInjectedHttpHandlerFactory()
    {
        CookieContainer? receivedCookies = null;
        var handlerFactory = Substitute.For<ICtuHttpHandlerFactory>();
        handlerFactory.CreateHandler(Arg.Any<CookieContainer?>())
            .Returns(call =>
            {
                receivedCookies = call.Arg<CookieContainer?>();
                return new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            });

        var client = new AuthClient(
            Substitute.For<IHttpClientFactory>(),
            new HttpClient(new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK))),
            NullLogger<AuthClient>.Instance,
            DefaultHttpOptions,
            handlerFactory);

        var act = () => client.AuthenticateAsync("B2303830", "secret");

        await act.Should().ThrowAsync<HttpRequestException>();
        handlerFactory.Received(1).CreateHandler(Arg.Any<CookieContainer?>());
        receivedCookies.Should().NotBeNull();
    }

    [Fact]
    public async Task LegacyAuthClient_AuthenticateAsync_UsesInjectedHttpHandlerFactory()
    {
        CookieContainer? receivedCookies = null;
        var handlerFactory = Substitute.For<ICtuHttpHandlerFactory>();
        handlerFactory.CreateHandler(Arg.Any<CookieContainer?>())
            .Returns(call =>
            {
                receivedCookies = call.Arg<CookieContainer?>();
                return new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            });

        var client = new LegacyAuthClient(
            new HttpClient(new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK))),
            NullLogger<LegacyAuthClient>.Instance,
            DefaultHttpOptions,
            handlerFactory);

        var act = () => client.AuthenticateAsync("B2303830", "secret");

        await act.Should().ThrowAsync<HttpRequestException>();
        handlerFactory.Received(1).CreateHandler(Arg.Any<CookieContainer?>());
        receivedCookies.Should().NotBeNull();
    }

    private static string CreateLegacyTokenHtml(
        string tokenPart1 = "tok-part-1",
        string tokenPart2 = "tok-part-2",
        string? ncFormInfo = "nc-form-token")
    {
        string ncInput = ncFormInfo is null
            ? string.Empty
            : $"<input type=\"hidden\" name=\"__ncforminfo\" value=\"{ncFormInfo}\" />";

        return $$"""
            <html>
            <body>
                <form method="post">
                    <input type="hidden" id="_lgt" name="_lg_token" value="" />
                    {{ncInput}}
                </form>
                <script>
                    document.getElementById("_lgt").value = "{{tokenPart1}}" + "{{tokenPart2}}";
                </script>
            </body>
            </html>
            """;
    }

    private static async Task<Dictionary<string, string>> ReadFormFieldsAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        string body = request.Content is null
            ? string.Empty
            : await request.Content.ReadAsStringAsync(cancellationToken);

        var parsed = HttpUtility.ParseQueryString(body);
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string? key in parsed.AllKeys)
        {
            if (key is not null)
            {
                result[key] = parsed[key] ?? string.Empty;
            }
        }

        return result;
    }

    private static string CreateTestJwt(string studentId)
    {
        string profileJson = JsonSerializer.Serialize(new
        {
            sys_manguoidung = studentId,
            sys_hoten = "Test Student",
            sys_malop = "DI23V7A1",
            sys_tennganh = "Kỹ thuật phần mềm",
            sys_tendonvi = "CNTT&TT",
            sys_khoahoc = 49,
            sys_sotinchidat = 100,
            sys_namhocht = 2026,
            sys_hockyht = 1,
            sys_tcmaxhockychinh = 24,
            sys_tcmaxhockyhe = 12
        });

        using var ms = new MemoryStream();
        using (var zlib = new ZLibStream(ms, CompressionMode.Compress, leaveOpen: true))
        {
            byte[] profileBytes = Encoding.UTF8.GetBytes(profileJson);
            zlib.Write(profileBytes, 0, profileBytes.Length);
        }

        string compressedUserInfo = Convert.ToBase64String(ms.ToArray());
        string payloadJson = JsonSerializer.Serialize(new
        {
            exp = DateTimeOffset.UtcNow.AddHours(12).ToUnixTimeSeconds(),
            user_info = compressedUserInfo
        });
        string payloadEncoded = Base64Url.EncodeToString(Encoding.UTF8.GetBytes(payloadJson));

        return $"eyJhbGciOiJub25lIn0.{payloadEncoded}.sig";
    }
}
