// HAMS - small client-side form validation (NFR-03).
// It reads the data-val-* attributes that ASP.NET Core writes from the model's
// [Required], [EmailAddress], [StringLength], [RegularExpression] and [Compare]
// attributes, so the messages are exactly the same as the server-side ones.
// The server still validates everything again; this only gives faster feedback.
(function () {
    "use strict";

    var emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

    function fieldsOf(form) {
        return Array.prototype.filter.call(form.elements, function (el) {
            return el.dataset && el.dataset.val === "true" && el.type !== "hidden" && el.type !== "checkbox";
        });
    }

    function errorFor(input, form) {
        var d = input.dataset;
        var value = input.value;

        if (d.valRequired !== undefined && value.trim() === "") return d.valRequired;
        if (value === "") return "";

        if (d.valEmail !== undefined && !emailPattern.test(value.trim())) return d.valEmail;

        if (d.valLength !== undefined) {
            var min = parseInt(d.valLengthMin || "0", 10);
            var max = parseInt(d.valLengthMax || "0", 10);
            if (value.length < min || (max > 0 && value.length > max)) return d.valLength;
        }

        if (d.valRegex !== undefined && d.valRegexPattern) {
            if (!new RegExp("^(?:" + d.valRegexPattern + ")$").test(value)) return d.valRegex;
        }

        if (d.valEqualto !== undefined && d.valEqualtoOther) {
            var other = form.elements[d.valEqualtoOther.replace("*.", "")];
            if (other && other.value !== value) return d.valEqualto;
        }

        return "";
    }

    function show(input, form, message) {
        var span = form.querySelector('[data-valmsg-for="' + input.name + '"]');
        input.classList.toggle("input-validation-error", !!message);
        input.setAttribute("aria-invalid", message ? "true" : "false");
        if (span) {
            span.textContent = message;
            span.classList.toggle("field-validation-error", !!message);
            span.classList.toggle("field-validation-valid", !message);
        }
    }

    function validate(input, form) {
        var message = errorFor(input, form);
        show(input, form, message);
        return !message;
    }

    document.querySelectorAll("form[data-validate]").forEach(function (form) {
        fieldsOf(form).forEach(function (input) {
            // Check a field when the user leaves it, but only after they typed something in it.
            // (Showing "required" on an untouched field moves the layout while the user is
            // clicking the submit button, so the click misses the button.)
            input.addEventListener("blur", function () {
                if (input.dataset.touched || input.value !== "") {
                    input.dataset.touched = "1";
                    validate(input, form);
                }
            });
            input.addEventListener("input", function () {
                if (input.dataset.touched) validate(input, form);
                // re-check "Confirm password" when the password changes
                fieldsOf(form).forEach(function (other) {
                    if (other !== input && other.dataset.touched && other.dataset.valEqualtoOther &&
                        other.dataset.valEqualtoOther.replace("*.", "") === input.name) {
                        validate(other, form);
                    }
                });
            });
        });

        form.addEventListener("submit", function (e) {
            var firstInvalid = null;
            fieldsOf(form).forEach(function (input) {
                input.dataset.touched = "1";
                if (!validate(input, form) && !firstInvalid) firstInvalid = input;
            });
            if (firstInvalid) {
                e.preventDefault();
                firstInvalid.focus();
                return;
            }
            var button = form.querySelector('button[type="submit"]');
            if (button) {
                button.dataset.label = button.textContent;
                button.disabled = true;     // stop double submits (e.g. two accounts)
                button.textContent = "Please wait…";
            }
        });
    });

    // If the user comes back with the browser Back button, enable the submit button again
    window.addEventListener("pageshow", function (e) {
        if (!e.persisted) return;
        document.querySelectorAll("form[data-validate] button[type=submit]").forEach(function (button) {
            button.disabled = false;
            if (button.dataset.label) button.textContent = button.dataset.label;
        });
    });
})();
