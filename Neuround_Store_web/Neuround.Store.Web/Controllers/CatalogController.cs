using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using Neuround.Store.Web.Models;
using Neuround.Store.Web.Services;

namespace Neuround.Store.Web.Controllers;

[Route("catalog/{key}")]
public class CatalogController(ApiClient api) : Controller
{
    private const int PageSize = 50;

    [HttpGet("")]
    public async Task<IActionResult> Index(string key, string? search, bool includeInactive, int page = 1)
    {
        if (Catalogs.Find(key) is not { } catalog)
            return NotFound();

        page = Math.Max(page, 1);
        var json = await api.SendAsync(User, HttpMethod.Get,
            $"api/v1/{key}?page={page}&pageSize={PageSize}&includeInactive={includeInactive}" +
            $"&search={Uri.EscapeDataString(search ?? "")}");

        return View(new ListPage(catalog,
            json!["items"]!.AsArray().Select(x => x!.AsObject()).ToList(),
            await LookupsAsync(catalog), json["total"]!.GetValue<int>(),
            page, PageSize, search, includeInactive));
    }

    [HttpGet("edit/{id:int?}")]
    public async Task<IActionResult> Edit(string key, int? id)
    {
        if (Catalogs.Find(key) is not { } catalog)
            return NotFound();

        var values = new Dictionary<string, string?> { ["isActive"] = "true", ["minStock"] = "0" };
        if (id is not null)
        {
            var json = await api.SendAsync(User, HttpMethod.Get, $"api/v1/{key}/{id}");
            values = json!.AsObject().ToDictionary(x => x.Key, x => x.Value?.ToString());
        }

        return View(new EditPage(catalog, id, values, await LookupsAsync(catalog), null));
    }

    [HttpPost("edit/{id:int?}")]
    public async Task<IActionResult> Save(string key, int? id)
    {
        if (Catalogs.Find(key) is not { } catalog)
            return NotFound();

        var body = new JsonObject();
        var values = new Dictionary<string, string?>();

        foreach (var field in catalog.Fields)
        {
            var raw = Request.Form[field.Name].ToString().Trim();
            if (field.Type == "bool")
            {
                var on = raw == "true";
                body[field.Name] = on;
                values[field.Name] = on ? "true" : "false";
                continue;
            }

            values[field.Name] = raw;
            if (raw.Length == 0)
                body[field.Name] = null;
            else if (field.Type == "lookup" && int.TryParse(raw, out var number))
                body[field.Name] = number;
            else if (field.Type == "number" &&
                     decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
                body[field.Name] = amount;
            else
                body[field.Name] = raw;
        }

        var rowVersion = Request.Form["rowVersion"].ToString();
        if (rowVersion.Length > 0)
        {
            body["rowVersion"] = rowVersion;
            values["rowVersion"] = rowVersion;
        }

        try
        {
            await api.SendAsync(User, id is null ? HttpMethod.Post : HttpMethod.Put,
                id is null ? $"api/v1/{key}" : $"api/v1/{key}/{id}", body);
        }
        catch (ApiException e) when (e.Status is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
        {
            return View("Edit",
                new EditPage(catalog, id, values, await LookupsAsync(catalog), e.Message));
        }

        TempData["Saved"] = true;
        return RedirectToAction(nameof(Index), new { key });
    }

    private async Task<Dictionary<string, Dictionary<int, string>>> LookupsAsync(Catalog catalog)
    {
        var result = new Dictionary<string, Dictionary<int, string>>();
        foreach (var source in catalog.Fields.Select(x => x.Lookup).OfType<string>().Distinct())
        {
            var items = new Dictionary<int, string>();
            for (var page = 1; ; page++)
            {
                var json = await api.SendAsync(User, HttpMethod.Get,
                    $"api/v1/{source}?page={page}&pageSize=200&includeInactive=true");
                var batch = json!["items"]!.AsArray();
                foreach (var item in batch)
                    items[item!["id"]!.GetValue<int>()] = item["name"]?.ToString() ?? item["code"]!.ToString();
                if (batch.Count < 200)
                    break;
            }
            result[source] = items;
        }
        return result;
    }
}
