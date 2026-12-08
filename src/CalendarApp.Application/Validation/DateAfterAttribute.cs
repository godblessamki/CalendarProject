namespace CalendarApp.Application.Validation;

using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;

/// <summary>
/// Validates that a <see cref="DateTime"/> property is strictly later than another <see cref="DateTime"/>
/// property of the same object. A null value (or a null comparison value) is valid; combine with
/// <see cref="RequiredAttribute"/> when the value is mandatory.
/// </summary>
/// <example><c>[DateAfter(nameof(StartDate))] public DateTime EndDate { get; set; }</c></example>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class DateAfterAttribute : ValidationAttribute
{
    private const string DefaultErrorMessage = "{0} musí byť neskôr ako {1}.";

    public DateAfterAttribute(string comparisonProperty)
        : base(DefaultErrorMessage)
    {
        if (string.IsNullOrWhiteSpace(comparisonProperty))
        {
            throw new ArgumentException("The comparison property name is required.", nameof(comparisonProperty));
        }

        ComparisonProperty = comparisonProperty;
    }

    /// <summary>Name of the property the value must be later than.</summary>
    public string ComparisonProperty { get; }

    public override bool RequiresValidationContext => true;

    /// <summary>Formats the message with the display names of both properties ({0} = this, {1} = the other).</summary>
    public string FormatErrorMessage(string name, string otherName)
    {
        return string.Format(CultureInfo.CurrentCulture, ErrorMessageString, name, otherName);
    }

    public override string FormatErrorMessage(string name) => FormatErrorMessage(name, ComparisonProperty);

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return ValidationResult.Success;
        }

        if (value is not DateTime current)
        {
            throw new InvalidOperationException($"{nameof(DateAfterAttribute)} can only be applied to DateTime properties.");
        }

        var otherProperty = validationContext.ObjectType.GetProperty(ComparisonProperty)
            ?? throw new InvalidOperationException($"Property '{ComparisonProperty}' was not found on {validationContext.ObjectType.Name}.");

        if (otherProperty.GetValue(validationContext.ObjectInstance) is not DateTime other)
        {
            return ValidationResult.Success;
        }

        if (current > other)
        {
            return ValidationResult.Success;
        }

        var otherName = otherProperty.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? ComparisonProperty;
        var memberNames = validationContext.MemberName is null ? null : new[] { validationContext.MemberName };
        return new ValidationResult(FormatErrorMessage(validationContext.DisplayName, otherName), memberNames);
    }
}
