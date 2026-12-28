
using System.ComponentModel.DataAnnotations;
using System.Net.Mail;

namespace Neuround.Store.Api.Common;

public static class EmailValidator
{
    public static bool IsValid(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        if (email.Length > 255)
            return false;

        if (email.Any(char.IsWhiteSpace))
            return false;

        try
        {
            var address = new MailAddress(email);

            return string.Equals(
                address.Address,
                email,
                StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public static ValidationResult? Validate(string? email)
    {
        return IsValid(email)
            ? ValidationResult.Success
            : new ValidationResult("Invalid email address.");
    }
}
