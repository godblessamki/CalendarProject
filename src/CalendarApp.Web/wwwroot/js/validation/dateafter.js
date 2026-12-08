// Client-side counterpart of CalendarApp.Application.Validation.DateAfterAttribute:
// the field must be strictly later than the field named in data-val-dateafter-other.
(function ($) {
    'use strict';

    if (!$ || !$.validator || !$.validator.unobtrusive) {
        return;
    }

    function findOther(form, element, other) {
        // "*.StartDate" means the sibling property with the same name prefix as this field.
        var prefix = element.name.substring(0, element.name.lastIndexOf('.') + 1);
        var name = other.indexOf('*.') === 0 ? prefix + other.substring(2) : other;
        return $(form).find(':input').filter(function () { return this.name === name; })[0];
    }

    $.validator.addMethod('dateafter', function (value, element, otherElement) {
        if (this.optional(element) || !otherElement || !otherElement.value) {
            return true;
        }

        var current = Date.parse(value);
        var other = Date.parse(otherElement.value);
        if (isNaN(current) || isNaN(other)) {
            return true;
        }

        return current > other;
    });

    $.validator.unobtrusive.adapters.add('dateafter', ['other'], function (options) {
        var otherElement = findOther(options.form, options.element, options.params.other);
        options.rules.dateafter = otherElement;
        options.messages.dateafter = options.message;

        // Re-check this field when the field it is compared with changes.
        if (otherElement) {
            $(otherElement).on('change', function () {
                if ($(options.element).val()) {
                    $(options.element).valid();
                }
            });
        }
    });
})(window.jQuery);
