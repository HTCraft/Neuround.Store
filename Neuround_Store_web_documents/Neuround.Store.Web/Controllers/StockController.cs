using Microsoft.AspNetCore.Mvc;
using Neuround.Store.Web.Models;
using Neuround.Store.Web.Services;

namespace Neuround.Store.Web.Controllers;

[Route("stock")]
public class StockController(WarehouseData data, ExcelExport excel) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int? warehouseId, int? productId, int page = 1)
    {
        var balances = await data.GetAsync<Paged<Balance>>(User,
            $"api/v1/stock/balances?warehouseId={warehouseId}&productId={productId}&page={Math.Max(page, 1)}");
        return View(new StockPage(balances, await data.NamesAsync(User), warehouseId, productId));
    }

    [HttpGet("xlsx")]
    public async Task<IActionResult> Excel(int? warehouseId, int? productId)
    {
        var all = await data.AllAsync<Balance>(User,
            $"api/v1/stock/balances?warehouseId={warehouseId}&productId={productId}");
        return File(excel.Stock(all), ExcelExport.ContentType, $"stock-{DateTime.Today:yyyy-MM-dd}.xlsx");
    }
}
