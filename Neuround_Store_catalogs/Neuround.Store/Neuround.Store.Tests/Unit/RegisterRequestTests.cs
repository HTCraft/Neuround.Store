using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Neuround.Store.Api.Contracts;
using Xunit;

namespace Neuround.Store.Tests.Unit;

public class RegisterRequestTests
{
        private static IList<ValidationResult> Validate(
        RegisterRequest request)
    {
        var results = new List<ValidationResult>();
        var context = new ValidationContext(request);

        Validator.TryValidateObject(
            request,
            context,
            results,
            validateAllProperties: true);

        return results;
    }


    [Theory]
    [InlineData("Short123")]
    [InlineData("Password123")]
    public void Validate_WithInvalidPasswordLength_ReturnsErrors(string password)
    {
        var request = new RegisterRequest
        {
            Email = "player@example.com",
            UserName = "Player_123",
            Password = password
        };

        Assert.NotEmpty(Validate(request));
    }

    [Fact]
    public void Validate_WithPasswordLongerThan128Characters_ReturnsErrors()
    {
        var request = new RegisterRequest
        {
            Email = "player@example.com",
            UserName = "Player_123",
            Password = new string('A', 129)
        };

        Assert.NotEmpty(Validate(request));
    }
}