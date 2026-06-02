using System.Net.Http.Headers;
using System.Text.Json.Serialization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Shared;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(options => options.AddPolicy("spa", policy => policy.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddHttpClient("resource-b", client => client.BaseAddress = new Uri(builder.Configuration["ResourceB:BaseUrl"] ?? "http://localhost:5002"));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = AuthConstants.Issuer,
            ValidAudience = AuthConstants.ResourceAApiAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:SigningKey"] ?? "development-signing-key-change-in-production-32")),
            ValidateIssuerSigningKey = true
        };
    });

builder.Services.AddAuthorization(options =>
    options.AddPolicy("ResourceAScope", policy => policy.RequireAuthenticatedUser().RequireAssertion(ctx => HasScope(ctx.User, AuthConstants.ResourceAScope))));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("spa");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { service = "resource-a-api", status = "ok" }));

app.MapGet("/api/a/profile", (ClaimsPrincipal user) => Results.Ok(new
{
    subject = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub"),
    name = user.FindFirstValue("name") ?? user.Identity?.Name,
    scopes = user.FindAll("scp").Select(x => x.Value)
})).RequireAuthorization("ResourceAScope");

app.MapGet("/api/a/data", () => Results.Ok(new { resource = "A", items = new[] { "A-001", "A-002", "A-003" } }))
    .RequireAuthorization("ResourceAScope");

app.MapPost("/api/a/call-resource-b", async (IHttpClientFactory factory, IConfiguration config) =>
{
    using var tokenClient = new HttpClient { BaseAddress = new Uri(config["IdentityServer:BaseUrl"] ?? AuthConstants.Issuer) };
    var tokenResponse = await tokenClient.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
    {
        ["grant_type"] = "client_credentials",
        ["client_id"] = "resource-a-api-client",
        ["client_secret"] = config["ResourceAClient:Secret"] ?? "resource-a-api-secret",
        ["scope"] = AuthConstants.ResourceBScope
    }));

    var tokenPayload = await tokenResponse.Content.ReadFromJsonAsync<TokenResponse>();
    if (!tokenResponse.IsSuccessStatusCode || tokenPayload?.AccessToken is null)
    {
        var tokenError = await tokenResponse.Content.ReadAsStringAsync();
        return Results.Problem($"Unable to get client credentials token from IdentityServer. Status: {(int)tokenResponse.StatusCode}. Body: {tokenError}");
    }

    var resourceB = factory.CreateClient("resource-b");
    resourceB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenPayload.AccessToken);
    var payload = await resourceB.GetFromJsonAsync<object>("/api/b/internal-data");
    return Results.Ok(new { called = "ResourceB.Api", payload });
}).RequireAuthorization("ResourceAScope");

app.Run();

static bool HasScope(ClaimsPrincipal user, string scope) => user.FindAll("scp").Any(x => x.Value == scope) ||
    user.FindAll("scope").SelectMany(x => x.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Contains(scope);

public sealed record TokenResponse(
    [property: JsonPropertyName("access_token")] string? AccessToken,
    [property: JsonPropertyName("token_type")] string? TokenType,
    [property: JsonPropertyName("expires_in")] int ExpiresIn);
