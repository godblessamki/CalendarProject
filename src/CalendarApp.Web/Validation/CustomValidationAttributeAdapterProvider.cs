namespace CalendarApp.Web.Validation;

using System.ComponentModel.DataAnnotations;
using CalendarApp.Application.Validation;
using Microsoft.AspNetCore.Mvc.DataAnnotations;
using Microsoft.Extensions.Localization;

/// <summary>Adds client-side adapters for our own validation attributes; everything else goes to the built-in provider.</summary>
public class CustomValidationAttributeAdapterProvider : IValidationAttributeAdapterProvider
{
    private readonly ValidationAttributeAdapterProvider _fallback = new();

    public IAttributeAdapter? GetAttributeAdapter(ValidationAttribute attribute, IStringLocalizer? stringLocalizer)
    {
        return attribute is DateAfterAttribute dateAfter
            ? new DateAfterAttributeAdapter(dateAfter, stringLocalizer)
            : _fallback.GetAttributeAdapter(attribute, stringLocalizer);
    }
}
