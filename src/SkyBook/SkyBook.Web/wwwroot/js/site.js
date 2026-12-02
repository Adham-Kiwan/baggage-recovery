// SkyBook site-wide helpers.

// Buttons marked .js-submit-once are disabled after a VALID submit (jQuery Validate cancels invalid submits first,
// which sets defaultPrevented). UX only: the server is still idempotent (e.g. FakePay processes a transaction once).
document.addEventListener("submit", function (e) {
    if (e.defaultPrevented) return;
    e.target.querySelectorAll(".js-submit-once").forEach(function (b) {
        b.disabled = true;
        b.dataset.originalText = b.textContent;
        b.insertAdjacentText("beforeend", "…");
    });
});

// SB-26: the "pickup or delivery?" card shows the address fields only for home delivery. Delegated, so it keeps working
// after the report page swaps in a fresh live fragment. Hidden fields are skipped by jQuery Validate (ignore ":hidden"),
// and the server checks the address only when home delivery was chosen (RequiredIf).
document.addEventListener("change", function (e) {
    if (!e.target.classList || !e.target.classList.contains("js-collection-method")) return;
    const fields = e.target.form && e.target.form.querySelector(".js-delivery-fields");
    if (fields) fields.classList.toggle("d-none", e.target.value !== "HomeDelivery");
});
