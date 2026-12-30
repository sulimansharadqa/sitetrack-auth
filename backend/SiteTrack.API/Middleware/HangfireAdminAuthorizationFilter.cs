using DocumentFormat.OpenXml.Office2016.Drawing.ChartDrawing;
using Hangfire.Dashboard;
using Microsoft.IdentityModel.Tokens;
using SiteTrack.Infra.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
namespace SiteTrack.API.Middleware;

/// <summary>
/// Restricts access to the Hangfire dashboard (/hangfire) to authenticated Admin users only.
/// Supports Bearer authentication, ?access_token=&lt;jwt&gt;, and a short-lived HttpOnly cookie for browser navigation.
/// </summary>
public sealed class HangfireAdminAuthorizationFilter : IDashboardAuthorizationFilter
{
    private const string CookieName = "SiteTrack.Hangfire.Auth";

    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();

        if (httpContext.User.Identity?.IsAuthenticated == true
            && httpContext.User.IsInRole("Admin"))
        {
            return true;
        }

        var queryToken = httpContext.Request.Query["access_token"].FirstOrDefault();
        var token = !string.IsNullOrWhiteSpace(queryToken)
            ? queryToken
            : httpContext.Request.Cookies[CookieName];

        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        var configuration = httpContext.RequestServices.GetRequiredService<IConfiguration>();
        if (!TryValidateAdminJwt(token, configuration, httpContext.RequestServices))
        {
            if (httpContext.Request.Cookies.ContainsKey(CookieName))
            {
                httpContext.Response.Cookies.Delete(CookieName, new CookieOptions { Path = "/hangfire" });
            }
            return false;
        }

        if (!string.IsNullOrWhiteSpace(queryToken))
        {
            httpContext.Response.Cookies.Append(
                CookieName,
                queryToken,
                new CookieOptions
                {
                    HttpOnly = true,
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax,
                    Secure = httpContext.Request.IsHttps,
                    Path = "/hangfire",
                    Expires = DateTimeOffset.UtcNow.AddMinutes(30)
                });
        }

        return true;
    }

    private static bool TryValidateAdminJwt(string token, IConfiguration configuration, IServiceProvider services)
    {
        var jwtKey = configuration["Jwt:Key"];
        var issuer = configuration["Jwt:Issuer"];
        var audience = configuration["Jwt:Audience"];

        if (string.IsNullOrWhiteSpace(jwtKey) ||
            string.IsNullOrWhiteSpace(issuer) ||
            string.IsNullOrWhiteSpace(audience))
        {
            return false;
        }

        try
        {
            var handler = new JwtSecurityTokenHandler();
            var principal = handler.ValidateToken(
                token,
                new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(jwtKey)),
                    ValidateIssuer = true,
                    ValidIssuer = issuer,
                    ValidateAudience = true,
                    ValidAudience = audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                },
                out _);

            // The token alone is not enough: the account must still be an active Admin.
            return int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
                && services.GetRequiredService<AppDbContext>().Users
                    .Any(u => u.Id == userId && u.IsActive && u.Role.Name == "Admin");
        }
        catch
        {
            return false;
        }
    }
}
