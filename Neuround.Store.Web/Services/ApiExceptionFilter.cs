using System.Net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace Neuround.Store.Web.Services;

public sealed class ApiExceptionFilter(IModelMetadataProvider metadata) : IAsyncExceptionFilter
{
    public async Task OnExceptionAsync(ExceptionContext context)
    {
        if (context.Exception is not (ApiException or HttpRequestException))
            return;

        context.ExceptionHandled = true;
        var status = (context.Exception as ApiException)?.Status;

        if (status == HttpStatusCode.Unauthorized)
        {
            await context.HttpContext.SignOutAsync();
            context.Result = new RedirectToActionResult("Login", "Account", null);
            return;
        }

        var key = status switch
        {
            HttpStatusCode.Forbidden => "ErrorForbidden",
            HttpStatusCode.NotFound => "ErrorNotFound",
            HttpStatusCode.TooManyRequests => "ErrorTooMany",
            _ => "ErrorApi"
        };
        context.Result = new ViewResult
        {
            ViewName = "ApiError",
            ViewData = new ViewDataDictionary(metadata, context.ModelState) { Model = key }
        };
    }
}
