using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Shared;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(options => options.AddPolicy("spa", policy => policy.WithOrigins("http://localhost:5174").AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = AuthConstants.Issuer,
            ValidAudience = AuthConstants.ResourceBApiAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:SigningKey"] ?? "development-signing-key-change-in-production-32")),
            ValidateIssuerSigningKey = true
        };
    });

builder.Services.AddAuthorization(options =>
    options.AddPolicy("ResourceBScope", policy => policy.RequireAuthenticatedUser().RequireAssertion(ctx => HasScope(ctx.User, AuthConstants.ResourceBScope))));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("spa");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { service = "resource-b-api", status = "ok" }));

app.MapGet("/api/b/profile", (ClaimsPrincipal user) => Results.Ok(new
{
    subject = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub"),
    name = user.FindFirstValue("name") ?? user.Identity?.Name,
    scopes = user.FindAll("scp").Select(x => x.Value)
})).RequireAuthorization("ResourceBScope");

app.MapGet("/api/b/data", () => Results.Ok(new { resource = "B", items = new[] { "B-101", "B-102", "B-103" } }))
    .RequireAuthorization("ResourceBScope");

app.MapGet("/api/b/internal-data", (ClaimsPrincipal user) => Results.Ok(new
{
    resource = "B",
    internalData = new[] { "machine-to-machine", "client-credentials" },
    clientId = user.FindFirstValue("client_id")
})).RequireAuthorization("ResourceBScope");

app.Run();

static bool HasScope(ClaimsPrincipal user, string scope) => user.FindAll("scp").Any(x => x.Value == scope) ||
    user.FindAll("scope").SelectMany(x => x.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Contains(scope);

