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

    // SB-26: required only when another field (a select or a radio group) has a given value.
    $.validator.addMethod('requiredif', function (value, element, params) {
        var others = otherField(element, params.other);
        var current = others.is(':radio') ? others.filter(':checked').val() : others.val();
        if (current !== params.value) return true;
        return $.trim(value || '').length > 0;
    });
    $.validator.unobtrusive.adapters.add('requiredif', ['other', 'value'], function (options) {
        options.rules.requiredif = { other: options.params.other, value: options.params.value };
        options.messages.requiredif = options.message;
    });
})(window.jQuery);

// FakePay card checks (SB-16), mirroring Services/Payments/CardNumber.cs. Client-side only for UX: the server re-checks.
(function ($) {
    if (!$ || !$.validator || !$.validator.unobtrusive) return;

    $.validator.addMethod('luhn', function (value) {
        if (!value) return true;
        var digits = value.replace(/\D/g, '');
        if (digits.length < 12 || digits.length > 19) return false;
        var sum = 0, doubleIt = false;
        for (var i = digits.length - 1; i >= 0; i--) {
            var d = +digits[i];
            if (doubleIt) { d *= 2; if (d > 9) d -= 9; }
            sum += d;
            doubleIt = !doubleIt;
        }
        return sum % 10 === 0;
    });
    $.validator.unobtrusive.adapters.addBool('luhn');

    $.validator.addMethod('cardexpiry', function (value) {
        if (!value) return true;
        var m = /^\s*(\d{1,2})\s*\/\s*(\d{2}|\d{4})\s*$/.exec(value);
        if (!m) return false;
        var month = +m[1], year = +m[2];
        if (month < 1 || month > 12) return false;
        if (m[2].length === 2) year += 2000;
        var now = new Date();
        var firstDayAfter = Date.UTC(year, month, 1); // month is 1-based, so this is the 1st of the next month
        return firstDayAfter > now.getTime() && year <= now.getUTCFullYear() + 20;
    });
    $.validator.unobtrusive.adapters.addBool('cardexpiry');
})(window.jQuery);
