namespace Shared;

public static class AuthConstants
{
    public const string Issuer = "http://localhost:5000";
    public const string ResourceAApiAudience = "resource-a-api";
    public const string ResourceBApiAudience = "resource-b-api";
    public const string ResourceAScope = "resource_a_api";
    public const string ResourceBScope = "resource_b_api";
    public const string AdminRole = "Administrator";

    public static readonly string[] DefaultScopes =
    [
        "openid",
        "profile",
        "email",
        "offline_access",
        ResourceAScope,
        ResourceBScope
    ];
}

