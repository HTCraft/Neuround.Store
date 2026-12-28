using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using Neuround.Store.Web.Models;
using Neuround.Store.Web.Services;

namespace Neuround.Store.Web.Controllers;

[Route("documents")]
public class DocumentsController(ApiClient api, WarehouseData data, ExcelExport excel) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? type, string? status, int page = 1)
    {
        var list = await data.GetAsync<Paged<Document>>(User,
            $"api/v1/documents?page={Math.Max(page, 1)}&{Filter(type, status)}");
        return View(new DocumentListPage(list, await data.NamesAsync(User), type, status));
    }

    [HttpGet("xlsx")]
    public async Task<IActionResult> Journal(string? type, string? status)
    {
        var all = await data.AllAsync<Document>(User, $"api/v1/documents?{Filter(type, status)}");
        return File(excel.Journal(all, await data.NamesAsync(User)), ExcelExport.ContentType, "documents.xlsx");
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        ViewData["Names"] = await data.NamesAsync(User);
        return View(await LoadAsync(id));
    }

    [HttpGet("{id:int}/xlsx")]
    public async Task<IActionResult> Excel(int id)
    {
        var d = await LoadAsync(id);
        return File(excel.Document(d, await data.NamesAsync(User)), ExcelExport.ContentType, $"{d.Number}.xlsx");
    }

    [HttpGet("edit/{id:int?}")]
    public async Task<IActionResult> Edit(int? id, string? type)
    {
        var form = new DocumentForm
        {
            Type = DocumentKinds.Types.Contains(type) ? type! : "Receipt",
            DocumentDate = DateTime.Today.ToString("yyyy-MM-dd"),
            Lines = [new LineForm()]
        };

        if (id is not null)
        {
            var d = await LoadAsync(id.Value);
            if (d.Status != "Draft")
                return RedirectToAction(nameof(Details), new { id });

            string? Text(decimal? x) => x?.ToString("0.###", CultureInfo.InvariantCulture);
            form = new DocumentForm
            {
                Type = d.Type, DocumentDate = d.DocumentDate.ToString("yyyy-MM-dd"),
                WarehouseId = d.WarehouseId, TargetWarehouseId = d.TargetWarehouseId,
                CounterpartyId = d.CounterpartyId, Comment = d.Comment, RowVersion = d.RowVersion,
                Lines = d.Lines.Select(x => new LineForm
                {
                    ProductId = x.ProductId, Quantity = Text(x.Quantity), Price = Text(x.Price),
                    BatchNumber = x.BatchNumber, ManufacturedOn = x.ManufacturedOn, ExpiresOn = x.ExpiresOn,
                    SerialNumber = x.SerialNumber, CellId = x.CellId, TargetCellId = x.TargetCellId
                }).ToList()
            };
        }

        return View(new DocumentEditPage(id, form, await data.NamesAsync(User), null));
    }

    [HttpPost("edit/{id:int?}")]
    public async Task<IActionResult> Save(int? id, DocumentForm form)
    {
        async Task<IActionResult> Fail(string error)
            => View("Edit", new DocumentEditPage(id, form, await data.NamesAsync(User), error));

        var creates = form.Type is "Receipt" or "Inventory";
        var lines = new JsonArray();
        foreach (var line in form.Lines)
        {
            // Пустое количество нельзя считать нулём, особенно при инвентаризации.
            if (!TryNumber(line.Quantity, out var quantity) || quantity is null ||
                !TryNumber(line.Price, out var price))
                return await Fail("ErrorNumber");

            lines.Add(new JsonObject
            {
                ["productId"] = line.ProductId ?? 0, ["quantity"] = quantity, ["price"] = price,
                ["batchNumber"] = line.BatchNumber,
                ["manufacturedOn"] = creates ? Empty(line.ManufacturedOn) : null,
                ["expiresOn"] = creates ? Empty(line.ExpiresOn) : null,
                ["serialNumber"] = line.SerialNumber,
                ["cellId"] = line.CellId, ["targetCellId"] = line.TargetCellId
            });
        }

        var body = new JsonObject
        {
            ["type"] = form.Type, ["warehouseId"] = form.WarehouseId ?? 0,
            ["targetWarehouseId"] = form.TargetWarehouseId, ["counterpartyId"] = form.CounterpartyId,
            ["comment"] = form.Comment, ["rowVersion"] = Empty(form.RowVersion), ["lines"] = lines
        };
        if (Empty(form.DocumentDate) is { } date)
            body["documentDate"] = date;

        try
        {
            var json = await api.SendAsync(User, id is null ? HttpMethod.Post : HttpMethod.Put,
                id is null ? "api/v1/documents" : $"api/v1/documents/{id}", body);
            TempData["Saved"] = true;
            return RedirectToAction(nameof(Details), new { id = json!["id"]!.GetValue<int>() });
        }
        catch (ApiException e) when (e.Status is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
        {
            return await Fail(e.Message);
        }
    }

    [HttpPost("{id:int}/post")]
    public Task<IActionResult> Post(int id, string rowVersion) => ChangeAsync(id, "post", rowVersion);

    [HttpPost("{id:int}/cancel")]
    public Task<IActionResult> Cancel(int id, string rowVersion) => ChangeAsync(id, "cancel", rowVersion);

    private async Task<IActionResult> ChangeAsync(int id, string action, string rowVersion)
    {
        try
        {
            await api.SendAsync(User, HttpMethod.Post, $"api/v1/documents/{id}/{action}",
                new JsonObject { ["rowVersion"] = rowVersion });
            TempData["Saved"] = true;
        }
        catch (ApiException e) when (e.Status is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
        {
            TempData["Error"] = e.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    private Task<Document> LoadAsync(int id) => data.GetAsync<Document>(User, $"api/v1/documents/{id}");

    private static string Filter(string? type, string? status)
        => $"type={Uri.EscapeDataString(type ?? "")}&status={Uri.EscapeDataString(status ?? "")}";

    private static string? Empty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private static bool TryNumber(string? raw, out decimal? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(raw))
            return true;
        if (!decimal.TryParse(raw.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var n))
            return false;
        value = n;
        return true;
    }
}
