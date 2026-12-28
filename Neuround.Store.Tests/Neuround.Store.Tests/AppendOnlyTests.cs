using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Neuround.Store.Api.Data;
using Neuround.Store.Api.Inventory;
using Neuround.Store.Tests.Infrastructure;
using Xunit;
// Добавьте using с пространством имён NeuroundStoreDbContext

namespace Neuround.Store.Tests;

public class AppendOnlyTests
{
    [Fact]
    public async Task StockMovement_CannotBeModified()
    {
        await using var factory =
            new NeuroundStoreWebApplicationFactory(emailSenderShouldFail: false);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<NeuroundStoreDbContext>();

        db.Entry(new StockMovement { Id = 1 }).State = EntityState.Modified;

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => db.SaveChangesAsync());

        Assert.Contains("нельзя изменять", error.Message);
    }
}