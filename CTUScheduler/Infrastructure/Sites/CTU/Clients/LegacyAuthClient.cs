// =========================================================================================
// LegacyAuthClient.cs
// Created: 2026-11-16
// Context: Emergency fallback authentication client created during CTU SSO WSO2 maintenance.
// Reason:  CTU temporarily reverted from centralized WSO2 SAML SSO (accounts.ctu.edu.vn)
// Flow:    1. Initial POST to /htql/sinhvien/dang_nhap.php -> receives _lg_token, __ncforminfo & initial cookies.
//          2. Authenticated POST to /htql/sinhvien/dang_nhap.php with tokens -> receives PHPSESSID & WAF cookies.
//          3. Direct POST to /htql/dkmh/student/dang_nhap.php -> receives JWT access_token directly.
// Note:    Isolated from AuthClient.cs to preserve clean SSO architecture and prevent regressions.
// =========================================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CTUScheduler.Core.Exceptions;
using CTUScheduler.Core.Networking;
using CTUScheduler.Infrastructure.Sites.CTU.Endpoints;
using CTUScheduler.Infrastructure.Services.Network;
using CTUScheduler.Infrastructure.Sites.CTU.Abstractions;
using CTUScheduler.Infrastructure.Sites.CTU.Helpers;
using CTUScheduler.Infrastructure.Sites.CTU.Models.Auth;
using HtmlAgilityPack;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CTUScheduler.Infrastructure.Sites.CTU.Clients;

internal sealed partial class LegacyAuthClient : IAuthClient
{
    private readonly record struct LegacyLoginTokens(string LgToken, string? NcFormInfo);

    [GeneratedRegex(
        @"getElementById\([""']_lgt[""']\)\.value\s*=\s*[""'](?<part>[^""']+)[""'](?:\s*\+\s*[""'](?<part>[^""']+)[""'])*",
        RegexOptions.CultureInvariant)]
    private static partial Regex LegacyLoginTokenRegex();
    private readonly HttpClient _pingHttpClient;
    private readonly ILogger<LegacyAuthClient> _logger;
    private readonly ICtuHttpHandlerFactory _handlerFactory;
    private readonly CtuHttpClientOptions _httpOptions;

    public LegacyAuthClient(
        HttpClient pingHttpClient,
        ILogger<LegacyAuthClient> logger,
        IOptions<CtuHttpClientOptions> httpOptions,
        ICtuHttpHandlerFactory handlerFactory)
    {
        ArgumentNullException.ThrowIfNull(pingHttpClient);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(httpOptions);
        ArgumentNullException.ThrowIfNull(handlerFactory);

        _pingHttpClient = pingHttpClient;
        _logger = logger;
        _httpOptions = httpOptions.Value;
        _handlerFactory = handlerFactory;
    }

    public async Task<AuthServerStatus> PingAuthServerAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Ping CTU Legacy Auth Server ({Url})...", HtqlEndpoints.LegacyLogin);
        try
        {
            using var response = await _pingHttpClient.GetAsync(HtqlEndpoints.LegacyLogin, cancellationToken)
                .ConfigureAwait(false);
            if ((int)response.StatusCode >= 500)
            {
                _logger.LogWarning("CTU Legacy Server trả về mã lỗi {StatusCode}", response.StatusCode);
                return AuthServerStatus.Maintenance;
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("CTU Legacy Server trả về mã lỗi {StatusCode}", response.StatusCode);
                return AuthServerStatus.Unreachable;
            }

            var html = await response.Content.ReadAsStringAsync(cancellationToken)
                .ConfigureAwait(false);

            if (CtuCaptchaDetector.IsCaptcha(html))
            {
                _logger.LogWarning("CTU Legacy Captcha detected!");
                return AuthServerStatus.CaptchaBlocked;
            }

            return AuthServerStatus.Healthy;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Lỗi kết nối khi ping máy chủ CTU Legacy.");
            return AuthServerStatus.Unreachable;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Lỗi không xác định khi ping máy chủ CTU Legacy.");
            return AuthServerStatus.Unreachable;
        }
    }

    public async Task<CtuSession> AuthenticateAsync(string username, string password,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Bắt đầu xác thực cơ chế cũ (Legacy Direct Form) cho tài khoản {Username}...", username);

        var cookiesContainer = new CookieContainer();
        using var httpHandler = _handlerFactory.CreateHandler(cookiesContainer);
        using var httpClient = new HttpClient(httpHandler);
        _httpOptions.ApplyBrowserHeaders(httpClient.DefaultRequestHeaders);

        // Gửi POST lấy token
        var loginTokens = await FetchLoginTokensAsync(httpClient, username, password, cancellationToken)
            .ConfigureAwait(false);

        // đăng nhập
        var loginFormFields = new Dictionary<string, string>
        {
            { "txtDinhDanh", username },
            { "txtMatKhau", password },
            { "login", string.Empty },
            { "_lg_token", loginTokens.LgToken }
        };

        if (!string.IsNullOrEmpty(loginTokens.NcFormInfo))
        {
            loginFormFields["__ncforminfo"] = loginTokens.NcFormInfo;
        }

        using var loginRequest = new HttpRequestMessage(HttpMethod.Post, HtqlEndpoints.LegacyLogin);
        loginRequest.Content = new FormUrlEncodedContent(loginFormFields);

        using var loginResponse = await httpClient.SendAsync(loginRequest, cancellationToken).ConfigureAwait(false);
        loginResponse.EnsureSuccessStatusCode();

        var loginHtml = await loginResponse.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (CtuCaptchaDetector.IsCaptcha(loginHtml))
        {
            _logger.LogWarning("Phát hiện Captcha CTU khi gửi form đăng nhập Legacy.");
            throw new CaptchaBlockedException("Kẹt Captcha, hãy bật VPN hoặc đổi mạng");
        }

        if (IsInvalidCredentialsResponse(loginResponse, loginHtml))
        {
            _logger.LogWarning("Đăng nhập Legacy thất bại do sai MSSV hoặc mật khẩu cho tài khoản {Username}.", username);
            throw new InvalidCredentialsException("Mã số đăng nhập hoặc Mật khẩu không đúng.");
        }

        await AuthClient.WarmupStudentHomeAsync(httpClient, _logger, cancellationToken).ConfigureAwait(false);

        // Kích hoạt phiên trên phân hệ ĐKMH để nhận cookie access_token (JWT) trực tiếp
        using var jwtRequest = new HttpRequestMessage(HttpMethod.Post, DkmhEndpoints.Login);
        jwtRequest.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            { "txtTaiKhoan", username },
            { "txtMatKhau", "p" }
        });

        using var jwtResponse = await httpClient.SendAsync(jwtRequest, cancellationToken).ConfigureAwait(false);
        jwtResponse.EnsureSuccessStatusCode();

        var jwtHtml = await jwtResponse.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (CtuCaptchaDetector.IsCaptcha(jwtHtml))
        {
            _logger.LogWarning("Phát hiện Captcha CTU khi lấy token ĐKMH từ luồng Legacy.");
            throw new CaptchaBlockedException("Kẹt Captcha, hãy bật VPN hoặc đổi mạng");
        }

        // Trích xuất access_token (JWT)
        var targetDomains = new[]
        {
            DkmhEndpoints.BaseDomain,
            HtqlEndpoints.BaseDomain
        };

        string dkmhJwtToken = targetDomains
            .SelectMany(domain => cookiesContainer.GetCookies(domain))
            .FirstOrDefault(c => c.Name.Equals("access_token", StringComparison.OrdinalIgnoreCase))
            ?.Value ?? string.Empty;

        if (string.IsNullOrEmpty(dkmhJwtToken))
        {
            throw new InvalidOperationException(
                "Không tìm thấy Cookie 'access_token' trong CookieContainer sau khi đăng nhập cơ chế cũ.");
        }

        // Tái sử dụng logic trích xuất legacy cookies và parse JWT từ AuthClient
        var (legacyCookies, cookiesExpiresAt) = AuthClient.ExtractLegacyCookies(cookiesContainer, targetDomains);
        var (studentProfile, dkmhJwtExpiresAt) = AuthClient.ParseJwt(dkmhJwtToken);

        _logger.LogInformation("Xác thực Legacy thành công cho sinh viên {StudentName} ({StudentId})!",
            studentProfile.Name, studentProfile.Mssv);

        return new CtuSession(
            Dkmh: new DkmhSession(dkmhJwtToken, dkmhJwtExpiresAt, studentProfile),
            Htql: new HtqlSession(legacyCookies, cookiesExpiresAt)
        );
    }

    public async Task<bool> PingSessionAsync(CancellationToken cancellationToken = default)
    {
        using var response = await _pingHttpClient.GetAsync(HtqlEndpoints.StudentHome, cancellationToken);
        if (!response.IsSuccessStatusCode) return false;

        var htmlContent = await response.Content.ReadAsStringAsync(cancellationToken);
        return !htmlContent.Contains("location.href='../logout.php'");
    }

    public Task<CtuSession?> TrySilentReAuthAsync(CtuSession currentSession,
        CancellationToken cancellationToken = default)
    {
        // Cơ chế cũ không có cookie trung gian SSO (SESSISID) để xin lại session bằng mật khẩu rỗng.
        // Trả về null để Coordinator xử lý Graceful Degradation (vô hiệu hóa HTQL nhưng vẫn giữ JWT).
        return Task.FromResult<CtuSession?>(null);
    }

    private async Task<LegacyLoginTokens> FetchLoginTokensAsync(
        HttpClient httpClient,
        string username,
        string password,
        CancellationToken cancellationToken)
    {
        using var tokenRequest = new HttpRequestMessage(HttpMethod.Post, HtqlEndpoints.LegacyLogin);
        tokenRequest.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            { "txtDinhDanh", username },
            { "txtMatKhau", password },
            { "login", string.Empty }
        });

        using var tokenResponse = await httpClient.SendAsync(tokenRequest, cancellationToken).ConfigureAwait(false);
        tokenResponse.EnsureSuccessStatusCode();

        var tokenHtml = await tokenResponse.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var doc = new HtmlDocument();
        doc.LoadHtml(tokenHtml);

        if (CtuCaptchaDetector.IsCaptcha(doc))
        {
            _logger.LogWarning("Phát hiện Captcha CTU khi lấy token đăng nhập Legacy.");
            throw new CaptchaBlockedException("Kẹt Captcha, hãy bật VPN hoặc đổi mạng");
        }

        return ExtractLoginTokens(tokenHtml, doc);
    }

    private static LegacyLoginTokens ExtractLoginTokens(string html, HtmlDocument doc)
    {
        var tokenMatch = LegacyLoginTokenRegex().Match(html);
        if (!tokenMatch.Success)
        {
            throw new InvalidOperationException(
                "Không tìm thấy '_lg_token' trong trang phản hồi đăng nhập Legacy.");
        }

        string lgToken = string.Concat(tokenMatch.Groups["part"].Captures.Select(capture => capture.Value));
        if (string.IsNullOrEmpty(lgToken))
        {
            throw new InvalidOperationException("'_lg_token' trích xuất từ trang đăng nhập Legacy bị rỗng.");
        }

        var ncFormInfoNode = doc.DocumentNode.SelectSingleNode("//input[@name='__ncforminfo']");
        string? rawNcFormInfo = ncFormInfoNode?.GetAttributeValue("value", string.Empty);
        string? ncFormInfo = string.IsNullOrEmpty(rawNcFormInfo)
            ? null
            : HtmlEntity.DeEntitize(rawNcFormInfo);

        return new LegacyLoginTokens(lgToken, ncFormInfo);
    }

    private static bool IsInvalidCredentialsResponse(HttpResponseMessage response, string html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return false;
        }

        bool hasLogoutRedirect = html.Contains("logout.php", StringComparison.OrdinalIgnoreCase)
            || (response.RequestMessage?.RequestUri?.AbsolutePath.EndsWith("/logout.php", StringComparison.OrdinalIgnoreCase) ?? false);

        if (!hasLogoutRedirect)
        {
            return false;
        }

        return html.Contains("mat khau", StringComparison.OrdinalIgnoreCase)
            || html.Contains("mật khẩu", StringComparison.OrdinalIgnoreCase);
    }
}
