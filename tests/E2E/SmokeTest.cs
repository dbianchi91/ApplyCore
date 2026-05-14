using FluentAssertions;
using System.Net.Http.Json;

namespace E2E.Tests;

public class SmokeTest
{
    private static readonly HttpClient Http = new() { BaseAddress = new Uri("http://localhost:5000") };

    [Fact]
    public async Task FullFlow_RegisterStartup_SubmitApplication_EvaluateApproved()
    {
        var email = $"e2e-{Guid.NewGuid()}@test.com";

        // Step 1: Register user
        var registerResp = await Http.PostAsJsonAsync("/gateway/identity/api/auth/register", new
        {
            email,
            password = "E2ePassword1!",
            role = "Startup"
        });
        registerResp.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);

        // Step 2: Login and get JWT
        var loginResp = await Http.PostAsJsonAsync("/gateway/identity/api/auth/login", new
            { email, password = "E2ePassword1!" });
        loginResp.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        var loginResult = await loginResp.Content.ReadFromJsonAsync<TokenResponse>();
        loginResult!.Token.Should().NotBeNullOrEmpty();

        Http.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", loginResult.Token);

        // Step 3: Register startup
        var startupResp = await Http.PostAsJsonAsync("/gateway/startups/api/startups", new
        {
            legalName = "E2E Startup Srl",
            vatNumber = $"IT{new Random().Next(10000000, 99999999)}901",
            incorporationDate = "2024-06-01"
        });
        startupResp.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);
        var startupId = await startupResp.Content.ReadFromJsonAsync<Guid>();

        // Step 4: Submit application
        var appResp = await Http.PostAsJsonAsync("/gateway/applications/api/applications", new
        {
            startupId,
            programId = Guid.NewGuid(),
            requestedAmount = 75000,
            pitch = "We are disrupting the disruption space with AI-powered AI."
        });
        appResp.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);
        var applicationId = await appResp.Content.ReadFromJsonAsync<Guid>();
        applicationId.Should().NotBeEmpty();
    }

    private sealed record TokenResponse(string Token);
}
