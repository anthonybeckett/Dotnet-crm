namespace Crm.Api.Tests.Infrastructure;

public static class AntiforgeryExtensions
{
    public static async Task RefreshAntiforgeryTokenAsync(this HttpClient client)
    {
        var response = await client.GetAsync( "/api/identity/antiforgery");

        response.EnsureSuccessStatusCode();

        var cookies = response.Headers.GetValues("Set-Cookie");

        var xsrfCookie = cookies.Single(cookie => cookie.StartsWith("XSRF-TOKEN=", StringComparison.Ordinal));

        var token = xsrfCookie.Split(';', 2)[0]["XSRF-TOKEN=".Length..];

        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");

        client.DefaultRequestHeaders.Add( "X-XSRF-TOKEN", Uri.UnescapeDataString(token));
    }
}