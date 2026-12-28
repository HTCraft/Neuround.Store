
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace Neuround.Store.Web.Controllers;

[Microsoft.AspNetCore.Authorization.AllowAnonymous]
public class LanguageController : Controller
{
    private static readonly HashSet<string> SupportedCultures =
    [
        "ru-RU",
        "en-US"
    ];

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SetLanguage(string culture, string? returnUrl)
    {
        if (!SupportedCultures.Contains(culture))
        {
            culture = "en-US";
        }

        var cookieValue = CookieRequestCultureProvider.MakeCookieValue(
            new RequestCulture(culture));

        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            cookieValue,
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true,
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                Secure = Request.IsHttps
            });

        if (!string.IsNullOrWhiteSpace(returnUrl) &&
            Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }
}
