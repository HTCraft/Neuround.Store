using System.ComponentModel.DataAnnotations;

namespace Neuround.Store.Api.Contracts;

public class ResendVerificationCodeRequest : IValidatableObject
{
    [Required]
    public Guid UserId { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (UserId == Guid.Empty)
        {
            yield return new ValidationResult(
                "UserId must not be empty.",
                [nameof(UserId)]);
        }
    }
}