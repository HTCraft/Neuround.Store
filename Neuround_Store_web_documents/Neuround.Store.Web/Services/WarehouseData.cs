using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using Neuround.Store.Web.Models;

namespace Neuround.Store.Web.Services;

public sealed class WarehouseData(ApiClient api)
{
    public async Task<T> GetAsync<T>(ClaimsPrincipal user, string url)
        => (await api.SendAsync(user, HttpMethod.Get, url))!.Deserialize<T>(JsonSerializerOptions.Web)!;

    public async Task<List<T>> AllAsync<T>(ClaimsPrincipal user, string url)
    {
        var result = new List<T>();
        var separator = url.Contains('?') ? '&' : '?';
        for (var page = 1; ; page++)
        {
            var data = await GetAsync<Paged<T>>(user, $"{url}{separator}page={page}&pageSize=200");
            result.AddRange(data.Items);
            if (data.Items.Count < 200)
                return result;
        }
    }

    // Отключённые тоже нужны: на них могут ссылаться старые документы.
    public async Task<Names> NamesAsync(ClaimsPrincipal user)
    {
        async Task<Dictionary<int, string>> Load(string path, Func<JsonObject, string> label)
            => (await AllAsync<JsonObject>(user, $"api/v1/{path}?includeInactive=true"))
                .ToDictionary(x => x["id"]!.GetValue<int>(), label);

        var warehouses = await Load("warehouses", x => $"{x["name"]}");
        return new Names(
            await Load("products", x => $"{x["sku"]} — {x["name"]}"),
            warehouses,
            await Load("storage-cells", x =>
                $"{Names.Get(warehouses, x["warehouseId"]!.GetValue<int>())}: {x["code"]}"),
            await Load("counterparties", x => $"{x["name"]}"));
    }
}
