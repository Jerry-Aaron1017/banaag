using System.ComponentModel.DataAnnotations;

namespace Banaag.Models;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class OptionalPhoneAttribute : ValidationAttribute
{
    private static readonly PhoneAttribute Phone = new();

    public OptionalPhoneAttribute() : base("The {0} field is not a valid phone number.")
    {
    }

    public override bool IsValid(object? value) =>
        string.IsNullOrWhiteSpace(value as string) || Phone.IsValid(value);
}
