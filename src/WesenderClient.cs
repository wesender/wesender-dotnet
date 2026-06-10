using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Wesender;

public class WesenderException : Exception
{
    public int StatusCode { get; }
    public WesenderException(string message, int statusCode) : base(message)
        => StatusCode = statusCode;
}

public record SendEmailOptions
{
    [JsonPropertyName("from")]    public required string From    { get; init; }
    [JsonPropertyName("to")]      public required object To      { get; init; } // string of string[]
    [JsonPropertyName("subject")] public required string Subject { get; init; }
    [JsonPropertyName("html")]    public string?  Html    { get; init; }
    [JsonPropertyName("text")]    public string?  Text    { get; init; }
    [JsonPropertyName("cc")]      public string[]? Cc     { get; init; }
    [JsonPropertyName("bcc")]     public string[]? Bcc    { get; init; }
    [JsonPropertyName("attachments")] public Attachment[]? Attachments { get; init; }
}

public record Attachment
{
    [JsonPropertyName("filename")]     public required string Filename    { get; init; }
    [JsonPropertyName("content")]      public required string Content     { get; init; }
    [JsonPropertyName("content_type")] public required string ContentType { get; init; }
}

public record EmailResult
{
    [JsonPropertyName("id")]     public required string Id     { get; init; }
    [JsonPropertyName("status")] public required string Status { get; init; }
}

public record Domain
{
    [JsonPropertyName("id")]         public required string Id       { get; init; }
    [JsonPropertyName("domain")]     public required string Name     { get; init; }
    [JsonPropertyName("spf_ok")]     public bool SpfOk               { get; init; }
    [JsonPropertyName("dkim_ok")]    public bool DkimOk              { get; init; }
    [JsonPropertyName("dmarc_ok")]   public bool DmarcOk             { get; init; }
    [JsonPropertyName("created_at")] public required string CreatedAt { get; init; }
}

public record ApiKey
{
    [JsonPropertyName("id")]         public required string Id        { get; init; }
    [JsonPropertyName("name")]       public required string Name      { get; init; }
    [JsonPropertyName("created_at")] public required string CreatedAt { get; init; }
}

public record ApiKeyCreated : ApiKey
{
    [JsonPropertyName("token")] public required string Token { get; init; }
}

file record ListResponse<T>([property: JsonPropertyName("data")] T[] Data);

public class WesenderClient : IDisposable
{
    private readonly HttpClient _http;
    private readonly bool _ownsClient;

    public WesenderClient(string apiKey, string baseUrl = "https://api.wesender.nl")
    {
        _http = new HttpClient { BaseAddress = new Uri(baseUrl) };
        _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
        _http.DefaultRequestHeaders.Add("User-Agent", "wesender-dotnet/1.0.0");
        _ownsClient = true;
    }

    public WesenderClient(HttpClient httpClient)
    {
        _http = httpClient;
        _ownsClient = false;
    }

    private async Task<T> GetAsync<T>(string path, CancellationToken ct = default)
    {
        var res = await _http.GetAsync(path, ct);
        return await ParseAsync<T>(res, ct);
    }

    private async Task<T> PostAsync<T>(string path, object body, CancellationToken ct = default)
    {
        var res = await _http.PostAsJsonAsync(path, body, ct);
        return await ParseAsync<T>(res, ct);
    }

    private async Task<T> DeleteAsync<T>(string path, CancellationToken ct = default)
    {
        var res = await _http.DeleteAsync(path, ct);
        return await ParseAsync<T>(res, ct);
    }

    private static async Task<T> ParseAsync<T>(HttpResponseMessage res, CancellationToken ct)
    {
        if (!res.IsSuccessStatusCode)
        {
            var err = await res.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
            var msg = err.TryGetProperty("error", out var e) ? e.GetString() : "Onbekende fout";
            throw new WesenderException(msg ?? "Onbekende fout", (int)res.StatusCode);
        }
        return (await res.Content.ReadFromJsonAsync<T>(cancellationToken: ct))!;
    }

    // ── E-mails ──────────────────────────────────────────────────────────────

    public Task<EmailResult> SendEmailAsync(SendEmailOptions opts, CancellationToken ct = default)
        => PostAsync<EmailResult>("emails", opts, ct);

    public Task<JsonElement> GetEmailAsync(string id, CancellationToken ct = default)
        => GetAsync<JsonElement>($"emails/{id}", ct);

    public async Task<IReadOnlyList<JsonElement>> ListEmailsAsync(int limit = 50, CancellationToken ct = default)
    {
        var r = await GetAsync<ListResponse<JsonElement>>($"emails?limit={limit}", ct);
        return r.Data;
    }

    // ── Domeinen ─────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<Domain>> ListDomainsAsync(CancellationToken ct = default)
    {
        var r = await GetAsync<ListResponse<Domain>>("domains", ct);
        return r.Data;
    }

    public Task<JsonElement> CreateDomainAsync(string domain, CancellationToken ct = default)
        => PostAsync<JsonElement>("domains", new { domain }, ct);

    public Task<Domain> VerifyDomainAsync(string id, CancellationToken ct = default)
        => PostAsync<Domain>($"domains/{id}/verify", new { }, ct);

    public Task<JsonElement> DeleteDomainAsync(string id, CancellationToken ct = default)
        => DeleteAsync<JsonElement>($"domains/{id}", ct);

    // ── API-sleutels ─────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<ApiKey>> ListApiKeysAsync(CancellationToken ct = default)
    {
        var r = await GetAsync<ListResponse<ApiKey>>("api-keys", ct);
        return r.Data;
    }

    public Task<ApiKeyCreated> CreateApiKeyAsync(string name, CancellationToken ct = default)
        => PostAsync<ApiKeyCreated>("api-keys", new { name }, ct);

    public Task<JsonElement> DeleteApiKeyAsync(string id, CancellationToken ct = default)
        => DeleteAsync<JsonElement>($"api-keys/{id}", ct);

    public void Dispose() { if (_ownsClient) _http.Dispose(); }
}
