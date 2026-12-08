namespace CalendarApp.Web.Validation;

using CalendarApp.Application.Validation;
using Microsoft.AspNetCore.Mvc.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.Extensions.Localization;

/// <summary>
/// Emits the <c>data-val-dateafter</c> attributes for <see cref="DateAfterAttribute"/>, picked up by
/// <c>wwwroot/js/validation/dateafter.js</c> for client-side validation.
/// </summary>
public class DateAfterAttributeAdapter : AttributeAdapterBase<DateAfterAttribute>
{
    public DateAfterAttributeAdapter(DateAfterAttribute attribute, IStringLocalizer? stringLocalizer)
        : base(attribute, stringLocalizer)
    {
    }

    public override void AddValidation(ClientModelValidationContext context)
    {
        MergeAttribute(context.Attributes, "data-val", "true");
        MergeAttribute(context.Attributes, "data-val-dateafter", GetErrorMessage(context));
        MergeAttribute(context.Attributes, "data-val-dateafter-other", "*." + Attribute.ComparisonProperty);
    }

    public override string GetErrorMessage(ModelValidationContextBase validationContext)
    {
        var metadata = validationContext.ModelMetadata;
        var otherName = metadata.ContainerType is null
            ? Attribute.ComparisonProperty
            : validationContext.MetadataProvider
                .GetMetadataForProperty(metadata.ContainerType, Attribute.ComparisonProperty)
                .GetDisplayName();

        return Attribute.FormatErrorMessage(metadata.GetDisplayName(), otherName);
    }
}
