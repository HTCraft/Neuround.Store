using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Neuround.Store.Web.Services;

namespace Neuround.Store.Web.Controllers;

public class AccountController(ApiClient api) : Controller
{
    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Login(string? email, string? password, string? returnUrl)
    {
        string sessionId;
        try
        {
            sessionId = await api.LoginAsync(email ?? "", password ?? "");
        }
        catch (Exception e) when (e is ApiException or HttpRequestException)
        {
            ViewData["Error"] = (e as ApiException)?.Status switch
            {
                HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest => "ErrorCredentials",
                HttpStatusCode.Forbidden => "ErrorEmailNotVerified",
                HttpStatusCode.TooManyRequests => "ErrorTooMany",
                _ => "ErrorApi"
            };
            ViewData["ReturnUrl"] = returnUrl;
            ViewData["Email"] = email;
            return View();
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, email!), new Claim(ApiClient.SessionClaim, sessionId)],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await api.LogoutAsync(User);
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }
}
