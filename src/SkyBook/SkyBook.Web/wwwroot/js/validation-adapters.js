// Client-side halves of SkyBook's custom validation attributes (Validation/*.cs).
// The server renders data-val-<rule>="message" and data-val-<rule>-other="PropertyName";
// these adapters teach jQuery Validate how to check them before the form is submitted.
(function ($) {
    if (!$ || !$.validator || !$.validator.unobtrusive) return;

    // Finds the sibling input for "other", keeping any prefix (e.g. "Input.DepartureUtc").
    function otherField(element, otherName) {
        var name = element.name;
        var prefix = name.substr(0, name.lastIndexOf('.') + 1);
        return $(element.form).find(':input[name="' + prefix + otherName + '"]');
    }

    $.validator.addMethod('dateafter', function (value, element, params) {
        var other = otherField(element, params.other).val();
        if (!value || !other) return true; // "required" handles empty values
        return new Date(value) > new Date(other);
    });
    $.validator.unobtrusive.adapters.add('dateafter', ['other'], function (options) {
        options.rules.dateafter = { other: options.params.other };
        options.messages.dateafter = options.message;
    });

    $.validator.addMethod('notequalto', function (value, element, params) {
        var other = otherField(element, params.other).val();
        if (!value || !other) return true;
        return value.trim().toUpperCase() !== other.trim().toUpperCase();
    });
    $.validator.unobtrusive.adapters.add('notequalto', ['other'], function (options) {
        options.rules.notequalto = { other: options.params.other };
        options.messages.notequalto = options.message;
    });
})(window.jQuery);
