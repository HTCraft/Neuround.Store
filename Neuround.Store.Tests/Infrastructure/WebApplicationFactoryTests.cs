using Neuround.Store.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Neuround.Store.Api.Data;
using Neuround.Store.Api.Inventory;

namespace Neuround.Store.Tests;

public class WebApplicationFactoryTests
{
    [Fact]
    public void ApplicationStartsWithTestConfiguration()
    {
        using var factory = new NeuroundStoreWebApplicationFactory();

        using var scope = factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<NeuroundStoreDbContext>();

        Assert.NotNull(dbContext);
        Assert.Equal(
            "Neuround.Store.Tests",
            factory.Services
                .GetRequiredService<
                    Microsoft.Extensions.Options.IOptions<
                        Neuround.Store.Api.Configuration.JwtOptions>>()
                .Value.Issuer);
    }
}
