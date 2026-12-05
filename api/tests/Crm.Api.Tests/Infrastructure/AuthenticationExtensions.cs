using System.Net.Http.Json;

namespace Crm.Api.Tests.Infrastructure;

public static class AuthenticationExtensions
{
    public static async Task LoginAsync(this HttpClient client, TestUser user)
    {
        await client.RefreshAntiforgeryTokenAsync();

        using var response = await client.PostAsJsonAsync("/api/identity/login?useCookies=true", new
        {
            user.Email,
            user.Password
        });

        response.EnsureSuccessStatusCode();

        await client.RefreshAntiforgeryTokenAsync();
    }
}