using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json.Nodes;

namespace Neuround.Store.Web.Services;

public sealed class ApiException(HttpStatusCode status, string? message = null) : Exception(message)
{
    public HttpStatusCode Status { get; } = status;
}

public sealed class ApiSession
{
    public string AccessToken { get; set; } = "";
    public DateTime AccessExpiresUtc { get; set; }
    public string RefreshToken { get; set; } = "";
    public SemaphoreSlim Gate { get; } = new(1, 1);
}

// Токены живут только в памяти сервера: после перезапуска Web нужно войти заново.
public sealed class SessionStore : ConcurrentDictionary<string, ApiSession>;

public sealed class ApiClient(HttpClient http, SessionStore sessions)
{
    public const string SessionClaim = "sid";

    public async Task<string> LoginAsync(string email, string password)
    {
        var json = await SendRawAsync(HttpMethod.Post, "api/v1/auth/login",
            new JsonObject { ["email"] = email, ["password"] = password });
        var session = new ApiSession();
        Store(session, json!);
        var id = Guid.NewGuid().ToString("N");
        sessions[id] = session;
        return id;
    }

    public async Task LogoutAsync(ClaimsPrincipal user)
    {
        if (!sessions.TryRemove(user.FindFirstValue(SessionClaim) ?? "", out var session))
            return;
        try
        {
            await SendRawAsync(HttpMethod.Post, "api/v1/auth/logout",
                new JsonObject { ["refreshToken"] = session.RefreshToken });
        }
        catch (Exception e) when (e is ApiException or HttpRequestException)
        {
            // Локальный выход выполняется, даже если API недоступен.
        }
    }

    public async Task<JsonNode?> SendAsync(
        ClaimsPrincipal user, HttpMethod method, string url, JsonNode? body = null)
    {
        var id = user.FindFirstValue(SessionClaim) ?? "";
        if (!sessions.TryGetValue(id, out var session))
            throw new ApiException(HttpStatusCode.Unauthorized);

        // Один refresh на сессию: повторное использование токена отзывает всю сессию.
        await session.Gate.WaitAsync();
        try
        {
            if (session.AccessExpiresUtc <= DateTime.UtcNow.AddMinutes(1))
            {
                try
                {
                    Store(session, (await SendRawAsync(HttpMethod.Post, "api/v1/auth/refresh",
                        new JsonObject { ["refreshToken"] = session.RefreshToken }))!);
                }
                catch (ApiException e) when (e.Status == HttpStatusCode.Unauthorized)
                {
                    sessions.TryRemove(id, out _);
                    throw;
                }
            }
        }
        finally
        {
            session.Gate.Release();
        }

        return await SendRawAsync(method, url, body, session.AccessToken);
    }

    private static void Store(ApiSession session, JsonNode json)
    {
        session.AccessToken = json["accessToken"]!.GetValue<string>();
        session.RefreshToken = json["refreshToken"]!.GetValue<string>();
        session.AccessExpiresUtc = json["expiresAtUtc"]!.GetValue<DateTimeOffset>().UtcDateTime;
    }

    private async Task<JsonNode?> SendRawAsync(
        HttpMethod method, string url, JsonNode? body = null, string? token = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        JsonNode? json = null;
        try { json = text.Length > 0 ? JsonNode.Parse(text) : null; }
        catch (System.Text.Json.JsonException) { }

        if (response.IsSuccessStatusCode)
            return json;

        var message = json?["message"]?.ToString();
        if (message is null && json?["errors"] is JsonObject errors)
            message = string.Join(" ", errors.SelectMany(e => e.Value!.AsArray()).Select(x => x!.ToString()));
        throw new ApiException(response.StatusCode, message);
    }
}
