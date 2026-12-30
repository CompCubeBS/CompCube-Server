using System.Net;
using System.Security.Claims;
using System.Text;
using System.Web;
using CompCube_Server.Config;
using CompCube_Server.Data;
using CompCube_Server.Data.Schema;
using CompCube_Server.Interfaces;
using CompCube_Server.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace CompCube_Server.Api.Controllers;

[ApiController]
public class AuthenticationApiController(
    AuthData authData, 
    BeatKhanaService beatKhanaService, 
    ILogger<AuthenticationApiController> logger,
    UserData userData,
    ConfigHelper config) : ControllerBase
{
    private static readonly Random Random = new();

    [Route("/oauth/login/steam")]
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [AllowAnonymous]
    public IResult Login(string returnTo) => Results.Challenge(new AuthenticationProperties
    {
        RedirectUri = "/oauth/login/steam/callback?returnTo=" + returnTo,
    }, ["Steam"]);
    
    [Route("/oauth/login/steam/callback")]
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Callback(string returnTo)
    {
        var result = await HttpContext.AuthenticateAsync("SteamTemp");

        if (!result.Succeeded)
            return Unauthorized();

        var id = result.Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (id == null)
            return BadRequest();

        var steamId = ulong.Parse(id.Split('/').Last());

        await HttpContext.SignOutAsync("SteamTemp");

        var token = CreateNewToken();
        var refreshToken = CreateNewToken();
        
        authData.AddAuthToken(token, steamId, AuthenticationContext.AuthenticationProvider.Steam, returnTo);
        
        authData.AddRefreshToken(refreshToken, steamId);
        
        Response.Cookies.Append("cc_auth_token", token, new CookieOptions()
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            MaxAge = TimeSpan.FromMinutes(15),
            Domain = config.AuthCookieDomain
        });
        
        Response.Cookies.Append("cc_refresh_token", refreshToken, new CookieOptions()
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            MaxAge = TimeSpan.FromDays(365),
            Path = "/",
            Domain = config.AuthCookieDomain
        });
        
        var redirect = new UriBuilder(new Uri(new Uri(config.WebsiteUrl), returnTo));
        
        return Redirect(redirect.ToString());
    }

    [HttpGet]
    [Route("/oauth/refresh")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh()
    {
        if (!Request.Cookies.TryGetValue("cc_auth_token", out var token))
            return Unauthorized();
        
        if (!authData.ConsumeRefreshToken(token, out var platformId))
            return Unauthorized();
        
        var newToken = CreateNewToken();
        
        authData.AddRefreshToken(newToken, platformId);

        HttpContext.Response.Cookies.Append("cc_refresh_token", newToken, new CookieOptions()
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            MaxAge = TimeSpan.FromDays(365),
            Domain = config.AuthCookieDomain
        });
        
        return Ok();
    }
    
    [HttpPost]
    [Route("/oauth/logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Logout()
    {
        Response.Cookies.Delete("cc_auth_token");
        Response.Cookies.Delete("cc_refresh_token");
        return NoContent();
    }

    private string CreateNewToken()
    {
        var bytes = new byte[32];
        Random.NextBytes(bytes);
        return WebEncoders.Base64UrlEncode(bytes);
    }
    
}