using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Blazored.SessionStorage;
using Microsoft.AspNetCore.Components.Authorization;
using AssetManagement_FrontEnd.Auth;

public class JwtInterceptor : DelegatingHandler
{
    private readonly ISessionStorageService _sessionStorage;
    private readonly IHttpClientFactory _httpFactory;
    private readonly AuthenticationStateProvider _authState;

    public JwtInterceptor(
        ISessionStorageService sessionStorage,
        IHttpClientFactory httpFactory,
        AuthenticationStateProvider authState)
    {
        _sessionStorage = sessionStorage;
        _httpFactory = httpFactory;
        _authState = authState;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        // Header cho ngrok (không ảnh hưởng logic)
        request.Headers.TryAddWithoutValidation(
            "ngrok-skip-browser-warning", "true");

        var path = request.RequestUri?.AbsolutePath ?? "";

        // ===============================
        // 1️⃣ GẮN ACCESS TOKEN (TRỪ LOGIN / REFRESH)
        // ===============================
        if (!path.Contains("/Auth/Login", StringComparison.OrdinalIgnoreCase) &&
            !path.Contains("/Auth/Refresh", StringComparison.OrdinalIgnoreCase))
        {
            var accessToken =
                await _sessionStorage.GetItemAsync<string>("token");

            if (!string.IsNullOrWhiteSpace(accessToken))
            {
                request.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }
        }

        // ===============================
        // 2️⃣ GỬI REQUEST LẦN 1
        // ===============================
        var response = await base.SendAsync(request, cancellationToken);

        // ===============================
        // 3️⃣ NẾU 401 → THỬ REFRESH TOKEN
        // ===============================
        if (response.StatusCode == HttpStatusCode.Unauthorized &&
            !path.Contains("/Auth/Login", StringComparison.OrdinalIgnoreCase) &&
            !path.Contains("/Auth/Refresh", StringComparison.OrdinalIgnoreCase))
        {
            var refreshToken =
                await _sessionStorage.GetItemAsync<string>("refreshToken");

            if (!string.IsNullOrWhiteSpace(refreshToken))
            {
                var refreshed =
                    await RefreshTokenInternalAsync(refreshToken);

                if (refreshed)
                {
                    // Gắn lại access token mới
                    var newAccessToken =
                        await _sessionStorage.GetItemAsync<string>("token");

                    request.Headers.Authorization =
                        new AuthenticationHeaderValue("Bearer", newAccessToken);

                    // Retry request
                    response = await base.SendAsync(request, cancellationToken);
                }
            }
        }

        return response;
    }

    // ======================================================
    // REFRESH TOKEN (DÙNG HTTP CLIENT KHÔNG CÓ INTERCEPTOR)
    // ======================================================
    private async Task<bool> RefreshTokenInternalAsync(string refreshToken)
    {
        try
        {
            var http = _httpFactory.CreateClient("AuthAPI");

            var response = await http.PostAsJsonAsync(
                "api/Auth/Refresh",
                new { token = refreshToken } // ⚠️ PHẢI LÀ token
            );

            if (!response.IsSuccessStatusCode)
                return false;

            var result =
                await response.Content.ReadFromJsonAsync<LoginResponse>();

            if (result == null || string.IsNullOrWhiteSpace(result.AccessToken))
                return false;

            // ===============================
            // LƯU TOKEN MỚI
            // ===============================
            await _sessionStorage.SetItemAsync("token", result.AccessToken);
            await _sessionStorage.SetItemAsync("refreshToken", result.RefreshToken);
            await _sessionStorage.SetItemAsync("expiresIn", result.ExpiresIn);
            await _sessionStorage.SetItemAsync("loginTime", DateTime.UtcNow);

            // ===============================
            // CẬP NHẬT AUTH STATE
            // ===============================
            ((JwtAuthStateProvider)_authState)
                .NotifyUserAuthentication(result.AccessToken);

            return true;
        }
        catch
        {
            return false;
        }
    }
}

// ======================================================
// MODEL RESPONSE LOGIN / REFRESH
// ======================================================
public class LoginResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public int ExpiresIn { get; set; }
}
