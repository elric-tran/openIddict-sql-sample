using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Shared;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<IdentityServerDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection") ??
        "Data Source=localhost;Initial Catalog=IdentityServerDb;Integrated Security=True;Persist Security Info=False;Pooling=False;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=True;"));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Lockout.AllowedForNewUsers = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<IdentityServerDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.LoginPath = "/login";
    options.LogoutPath = "/connect/logout";
});

builder.Services.AddAuthorization(options =>
    options.AddPolicy("AdminOnly", policy => policy.RequireRole(AuthConstants.AdminRole)));

builder.Services.AddCors(options =>
{
    options.AddPolicy("spa", policy => policy
        .WithOrigins("http://localhost:5173", "http://localhost:5174")
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<IdentityServerDbContext>();
    await db.Database.MigrateAsync();
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

if (args.Contains("--migrate-only", StringComparer.OrdinalIgnoreCase))
{
    app.Logger.LogInformation("IdentityServer database migrations completed. Exiting because --migrate-only was specified.");
    return;
}

app.UseCors("spa");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Redirect("/admin"));

app.MapGet("/login", async (HttpContext http, string? returnUrl) =>
{
    if (http.User.Identity?.IsAuthenticated == true)
    {
        return Results.Redirect(returnUrl ?? "/admin");
    }

    return Results.Content($$"""
        <html><body><main style="font-family:system-ui;max-width:460px;margin:4rem auto">
        <h1>IdentityServer Login</h1>
        <form method="post" action="/login">
            <input type="hidden" name="returnUrl" value="{{Html(returnUrl ?? "/admin")}}" />
            <label>Email <input name="email" value="admin@example.com" /></label><br/><br/>
            <label>Password <input name="password" type="password" value="Admin123!" /></label><br/><br/>
            <button type="submit">Login</button>
        </form>
        <p>Default admin: admin@example.com / Admin123!</p>
        </main></body></html>
        """, "text/html");
});

app.MapPost("/login", async (HttpContext http, SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager) =>
{
    var form = await http.Request.ReadFormAsync();
    var email = form["email"].ToString();
    var password = form["password"].ToString();
    var returnUrl = form["returnUrl"].ToString();
    var user = await userManager.FindByEmailAsync(email);

    if (user is null)
    {
        return Results.Unauthorized();
    }

    var result = await signInManager.PasswordSignInAsync(user, password, true, lockoutOnFailure: true);
    if (!result.Succeeded)
    {
        await Audit(http, "Login failure", email);
        return Results.Unauthorized();
    }

    await Audit(http, "Login success", email);
    return Results.Redirect(string.IsNullOrWhiteSpace(returnUrl) ? "/admin" : returnUrl);
});

app.MapGet("/admin", async (UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles, IdentityServerDbContext db) =>
{
    var userList = await users.Users.OrderBy(x => x.Email).ToListAsync();
    var roleList = await roles.Roles.OrderBy(x => x.Name).ToListAsync();
    var apps = await db.ClientApplications.OrderBy(x => x.ClientId).ToListAsync();
    var scopes = await db.ApiScopes.OrderBy(x => x.Name).ToListAsync();
    var tokens = await db.TokenRecords.OrderByDescending(x => x.CreatedAt).Take(50).ToListAsync();
    var audits = await db.AuditLogs.OrderByDescending(x => x.CreatedAt).Take(50).ToListAsync();

    return Results.Content($$"""
        <html><body><main style="font-family:system-ui;margin:2rem">
        <h1>Admin UI</h1>
        <p><a href="/connect/logout">Logout</a></p>
        <section><h2>Users</h2>{{Table(userList.Select(u => new[] { u.Email ?? "", u.EmailConfirmed.ToString(), u.LockoutEnd?.ToString() ?? "Enabled" }))}}</section>
        <section><h2>Roles</h2>{{Table([..new List<string[]> { new string[] { "Name" } } , ..roleList.Select(r => new[] { r.Name ?? "" })])}}</section>
        <section><h2>Clients</h2>{{Table([
            ..new List<string[]> { new string[] { "ClientId", "DisplayName", "Type", "AllowedGrantTypes", "AllowedScopes", "Enabled" } },
            ..apps.Select(c => new[] { c.ClientId, c.DisplayName, c.ClientType, c.AllowedGrantTypes, c.AllowedScopes, c.Enabled.ToString() })])}}</section>
        <section><h2>Scopes</h2>{{Table([
            ..new List<string[]> { new string[] { "Name", "DisplayName" } },
            ..scopes.Select(s => new[] { s.Name, s.DisplayName })])}}</section>
        <section><h2>Recent Tokens</h2>{{Table([
            ..new List<string[]> { new string[] { "ClientId", "Subject", "Status", "CreatedAt" } },
            ..tokens.Select(t => new[] { t.ClientId, t.Subject ?? "", t.Status, t.CreatedAt.ToString("O") })])}}</section>
        <section><h2>Audit Logs</h2>{{Table(audits.Select(a => new[] { a.Action, a.Actor ?? "", a.CreatedAt.ToString("O") }))}}</section>
        </main></body></html>
        """, "text/html");
}).RequireAuthorization("AdminOnly");

app.MapGet("/connect/authorize", async (HttpContext http, UserManager<ApplicationUser> userManager, IdentityServerDbContext db) =>
{
    if (http.User.Identity?.IsAuthenticated != true)
    {
        return Results.Redirect("/login?returnUrl=" + Uri.EscapeDataString(http.Request.Path + http.Request.QueryString));
    }

    var query = http.Request.Query;
    var clientId = query["client_id"].ToString();
    var redirectUri = query["redirect_uri"].ToString();
    var state = query["state"].ToString();
    var scope = query["scope"].ToString();
    var codeChallenge = query["code_challenge"].ToString();
    var appClient = await db.ClientApplications.FirstOrDefaultAsync(x => x.ClientId == clientId && x.Enabled);

    if (appClient is null || !appClient.RedirectUris.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(redirectUri))
    {
        return Results.BadRequest("Invalid client or redirect URI.");
    }

    var user = await userManager.GetUserAsync(http.User);
    if (user is null)
    {
        return Results.Unauthorized();
    }

    var code = Guid.NewGuid().ToString("N");
    db.AuthorizationCodes.Add(new AuthorizationCodeRecord
    {
        Code = code,
        ClientId = clientId,
        Subject = user.Id,
        RedirectUri = redirectUri,
        Scope = scope,
        CodeChallenge = codeChallenge,
        ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5)
    });
    await db.SaveChangesAsync();

    var separator = redirectUri.Contains('?') ? "&" : "?";
    return Results.Redirect($"{redirectUri}{separator}code={Uri.EscapeDataString(code)}&state={Uri.EscapeDataString(state)}");
});

app.MapPost("/connect/token", async (HttpContext http, UserManager<ApplicationUser> userManager, IdentityServerDbContext db, IConfiguration config) =>
{
    var form = await http.Request.ReadFormAsync();
    var grantType = form["grant_type"].ToString();
    var clientId = form["client_id"].ToString();
    var client = await db.ClientApplications.FirstOrDefaultAsync(x => x.ClientId == clientId && x.Enabled);

    if (client is null)
    {
        return Results.BadRequest(new { error = "invalid_client" });
    }

    if (grantType == "authorization_code")
    {
        var code = form["code"].ToString();
        var redirectUri = form["redirect_uri"].ToString();
        var record = await db.AuthorizationCodes.FirstOrDefaultAsync(x => x.Code == code && !x.Consumed && x.ExpiresAt > DateTimeOffset.UtcNow);
        if (record is null || record.ClientId != clientId || record.RedirectUri != redirectUri)
        {
            return Results.BadRequest(new { error = "invalid_grant" });
        }

        record.Consumed = true;
        var user = await userManager.FindByIdAsync(record.Subject);
        if (user is null)
        {
            return Results.BadRequest(new { error = "invalid_grant" });
        }

        var token = TokenFactory.CreateUserToken(config, user, clientId, record.Scope);
        db.TokenRecords.Add(new TokenRecord { ClientId = clientId, Subject = user.Id, Status = "Issued", CreatedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();
        await Audit(http, "Token issued", clientId);
        return Results.Json(token);
    }

    if (grantType == "client_credentials")
    {
        if (client.ClientSecret != form["client_secret"].ToString())
        {
            return Results.BadRequest(new { error = "invalid_client" });
        }

        var requestedScope = form["scope"].ToString();
        var token = TokenFactory.CreateClientToken(config, clientId, requestedScope);
        db.TokenRecords.Add(new TokenRecord { ClientId = clientId, Status = "Issued", CreatedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();
        await Audit(http, "Client credentials token issued", clientId);
        return Results.Json(token);
    }

    if (grantType == "urn:ietf:params:oauth:grant-type:device_code")
    {
        return Results.BadRequest(new { error = "authorization_pending" });
    }

    return Results.BadRequest(new { error = "unsupported_grant_type" });
});

app.MapPost("/connect/device", async (HttpContext http, IdentityServerDbContext db) =>
{
    var form = await http.Request.ReadFormAsync();
    var device = new DeviceCodeRecord
    {
        ClientId = form["client_id"].ToString(),
        Scope = form["scope"].ToString(),
        DeviceCode = Guid.NewGuid().ToString("N"),
        UserCode = Random.Shared.Next(100000, 999999).ToString(),
        ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(10)
    };
    db.DeviceCodes.Add(device);
    await db.SaveChangesAsync();

    return Results.Json(new
    {
        device_code = device.DeviceCode,
        user_code = device.UserCode,
        verification_uri = "http://localhost:5000/connect/verify",
        expires_in = 600,
        interval = 5
    });
});

app.MapGet("/connect/verify", () => Results.Content("""
    <html><body><main style="font-family:system-ui;max-width:460px;margin:4rem auto">
    <h1>Device Verification</h1>
    <form method="post"><label>User code <input name="userCode" /></label><button>Approve</button></form>
    </main></body></html>
    """, "text/html"));

app.MapPost("/connect/verify", async (HttpContext http, IdentityServerDbContext db) =>
{
    var form = await http.Request.ReadFormAsync();
    var userCode = form["userCode"].ToString();
    var device = await db.DeviceCodes.FirstOrDefaultAsync(x => x.UserCode == userCode && x.ExpiresAt > DateTimeOffset.UtcNow);
    if (device is null) return Results.BadRequest("Invalid code.");
    device.Approved = true;
    await db.SaveChangesAsync();
    return Results.Content("Device approved.", "text/plain");
});

app.MapGet("/connect/userinfo", (ClaimsPrincipal user) => Results.Json(new
{
    sub = user.FindFirstValue(ClaimTypes.NameIdentifier),
    name = user.Identity?.Name,
    email = user.FindFirstValue(ClaimTypes.Email)
})).RequireAuthorization();

app.MapGet("/connect/logout", async (HttpContext http) =>
{
    await http.SignOutAsync(IdentityConstants.ApplicationScheme);
    await Audit(http, "Logout", http.User.Identity?.Name);
    return Results.Redirect("/login");
});

app.MapPost("/connect/revocation", async (HttpContext http, IdentityServerDbContext db) =>
{
    await Audit(http, "Token revoked", http.User.Identity?.Name);
    return Results.Ok();
});

app.MapPost("/connect/introspect", () => Results.Json(new { active = true }));

app.MapGet("/.well-known/openid-configuration", () => Results.Json(new
{
    issuer = AuthConstants.Issuer,
    authorization_endpoint = AuthConstants.Issuer + "/connect/authorize",
    token_endpoint = AuthConstants.Issuer + "/connect/token",
    userinfo_endpoint = AuthConstants.Issuer + "/connect/userinfo",
    revocation_endpoint = AuthConstants.Issuer + "/connect/revocation",
    introspection_endpoint = AuthConstants.Issuer + "/connect/introspect",
    device_authorization_endpoint = AuthConstants.Issuer + "/connect/device",
    response_types_supported = new[] { "code" },
    grant_types_supported = new[] { "authorization_code", "client_credentials", "urn:ietf:params:oauth:grant-type:device_code" },
    token_endpoint_auth_methods_supported = new[] { "client_secret_post", "none" },
    scopes_supported = AuthConstants.DefaultScopes,
    code_challenge_methods_supported = new[] { "S256" }
}));

app.Run();

static string Html(string value) => System.Net.WebUtility.HtmlEncode(value);

static string Table(IEnumerable<string[]> rows) => "<table border='1' cellpadding='6' cellspacing='0'>" +
    string.Join("", rows.Select(row => "<tr>" + string.Join("", row.Select(cell => $"<td>{Html(cell)}</td>")) + "</tr>")) + "</table>";

static async Task Audit(HttpContext http, string action, string? actor)
{
    var db = http.RequestServices.GetRequiredService<IdentityServerDbContext>();
    db.AuditLogs.Add(new AuditLog { Action = action, Actor = actor, CreatedAt = DateTimeOffset.UtcNow });
    await db.SaveChangesAsync();
}

public class ApplicationUser : IdentityUser
{
    public bool Disabled { get; set; }
}

public class IdentityServerDbContext(DbContextOptions<IdentityServerDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<ClientApplication> ClientApplications => Set<ClientApplication>();
    public DbSet<ApiScope> ApiScopes => Set<ApiScope>();
    public DbSet<TokenRecord> TokenRecords => Set<TokenRecord>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AuthorizationCodeRecord> AuthorizationCodes => Set<AuthorizationCodeRecord>();
    public DbSet<DeviceCodeRecord> DeviceCodes => Set<DeviceCodeRecord>();
}

public class ClientApplication
{
    public int Id { get; set; }
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string RedirectUris { get; set; } = "";
    public string PostLogoutRedirectUris { get; set; } = "";
    public string AllowedGrantTypes { get; set; } = "";
    public string AllowedScopes { get; set; } = "";
    public string ConsentType { get; set; } = "implicit";
    public string ClientType { get; set; } = "public";
    public bool Enabled { get; set; } = true;
}

public class ApiScope
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string DisplayName { get; set; } = "";
}

public class TokenRecord
{
    public int Id { get; set; }
    public string ClientId { get; set; } = "";
    public string? Subject { get; set; }
    public string Status { get; set; } = "Issued";
    public DateTimeOffset CreatedAt { get; set; }
}

public class AuditLog
{
    public int Id { get; set; }
    public string Action { get; set; } = "";
    public string? Actor { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class AuthorizationCodeRecord
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string ClientId { get; set; } = "";
    public string Subject { get; set; } = "";
    public string RedirectUri { get; set; } = "";
    public string Scope { get; set; } = "";
    public string CodeChallenge { get; set; } = "";
    public bool Consumed { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}

public class DeviceCodeRecord
{
    public int Id { get; set; }
    public string ClientId { get; set; } = "";
    public string Scope { get; set; } = "";
    public string DeviceCode { get; set; } = "";
    public string UserCode { get; set; } = "";
    public bool Approved { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}

public static class TokenFactory
{
    public static object CreateUserToken(IConfiguration config, ApplicationUser user, string clientId, string scopes)
    {
        var accessToken = CreateJwt(config, user.Id, user.Email ?? user.UserName ?? user.Id, clientId, scopes);
        var idToken = CreateJwt(config, user.Id, user.Email ?? user.UserName ?? user.Id, clientId, "openid profile email");
        return new { token_type = "Bearer", access_token = accessToken, id_token = idToken, expires_in = 3600, refresh_token = Guid.NewGuid().ToString("N") };
    }

    public static object CreateClientToken(IConfiguration config, string clientId, string scopes)
    {
        var accessToken = CreateJwt(config, clientId, clientId, clientId, scopes);
        return new { token_type = "Bearer", access_token = accessToken, expires_in = 3600 };
    }

    private static string CreateJwt(IConfiguration config, string subject, string name, string clientId, string scopes)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:SigningKey"] ?? "development-signing-key-change-in-production-32"));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, subject),
            new(JwtRegisteredClaimNames.Name, name),
            new("client_id", clientId),
            new("scope", scopes)
        };
        claims.AddRange(scopes.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(scope => new Claim("scp", scope)));
        var token = new JwtSecurityToken(AuthConstants.Issuer, AudienceFor(scopes), claims, expires: DateTime.UtcNow.AddHours(1), signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string AudienceFor(string scopes) => scopes.Contains(AuthConstants.ResourceBScope) ? AuthConstants.ResourceBApiAudience : AuthConstants.ResourceAApiAudience;
}

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var db = services.GetRequiredService<IdentityServerDbContext>();

        if (!await roles.RoleExistsAsync(AuthConstants.AdminRole))
        {
            await roles.CreateAsync(new IdentityRole(AuthConstants.AdminRole));
        }

        var admin = await users.FindByEmailAsync("admin@example.com");
        if (admin is null)
        {
            admin = new ApplicationUser { UserName = "admin@example.com", Email = "admin@example.com", EmailConfirmed = true };
            await users.CreateAsync(admin, "Admin123!");
            await users.AddToRoleAsync(admin, AuthConstants.AdminRole);
        }

        if (!await db.ApiScopes.AnyAsync())
        {
            db.ApiScopes.AddRange(AuthConstants.DefaultScopes.Select(s => new ApiScope { Name = s, DisplayName = s.Replace('_', ' ') }));
        }

        if (!await db.ClientApplications.AnyAsync())
        {
            db.ClientApplications.AddRange(
                new ClientApplication { ClientId = "resource-a-spa", DisplayName = "Resource A SPA", RedirectUris = "http://localhost:5173/callback", PostLogoutRedirectUris = "http://localhost:5173", AllowedGrantTypes = "authorization_code refresh_token", AllowedScopes = "openid profile email offline_access resource_a_api", ClientType = "public" },
                new ClientApplication { ClientId = "resource-b-spa", DisplayName = "Resource B SPA", RedirectUris = "http://localhost:5174/callback", PostLogoutRedirectUris = "http://localhost:5174", AllowedGrantTypes = "authorization_code refresh_token", AllowedScopes = "openid profile email offline_access resource_b_api", ClientType = "public" },
                new ClientApplication { ClientId = "resource-a-api-client", ClientSecret = "resource-a-api-secret", DisplayName = "Resource A API Client", AllowedGrantTypes = "client_credentials", AllowedScopes = "resource_b_api", ClientType = "confidential" },
                new ClientApplication { ClientId = "device-client", DisplayName = "Device Client", AllowedGrantTypes = "urn:ietf:params:oauth:grant-type:device_code", AllowedScopes = "openid profile email resource_a_api", ClientType = "public" });
        }

        await db.SaveChangesAsync();
    }
}

