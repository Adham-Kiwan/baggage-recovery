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
