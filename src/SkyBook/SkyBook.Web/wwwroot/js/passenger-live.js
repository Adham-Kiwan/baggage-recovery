// SB-13: live lost-report updates for logged-in passengers.
// Connects to PassengerHub; the server puts this connection in the passenger's own group (from the auth cookie),
// so we only ever receive our own reports' changes. The DOM is built with textContent (never innerHTML with
// server text), so a note typed by staff can't inject HTML.
(function () {
    "use strict";
    if (!window.signalR) return; // CDN blocked: the pages still work, just without live updates

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/passenger")
        .withAutomaticReconnect() // retries after 0, 2, 10, 30 s when the connection drops
        .configureLogging(signalR.LogLevel.Warning)
        .build();

    connection.on("reportStatusChanged", function (n) {
        showToast(n);
        updateListRow(n);
        updateReportPage(n);
    });

    // First connection: keep retrying (e.g. the app restarted). Reconnects after that are automatic.
    async function start() {
        try {
            await connection.start();
        } catch (err) {
            console.warn("Live updates unavailable, retrying in 5 s", err);
            setTimeout(start, 5000);
        }
    }
    start();

    // ---- helpers ----------------------------------------------------------------------------------------------

    function el(tag, className, text) {
        const e = document.createElement(tag);
        if (className) e.className = className;
        if (text !== undefined && text !== null) e.textContent = text;
        return e;
    }

    function badge(n) {
        const b = el("span", "badge " + n.badgeClass);
        b.dataset.status = n.status;
        const i = el("i", "bi " + n.icon + " me-1");
        i.setAttribute("aria-hidden", "true");
        b.append(i, document.createTextNode(n.statusLabel));
        return b;
    }

    function formatUtc(iso) {
        // Same format as the server: "21 Nov 2026 14:05 UTC"
        const d = new Date(iso);
        const months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
        const p = function (x) { return String(x).padStart(2, "0"); };
        return p(d.getUTCDate()) + " " + months[d.getUTCMonth()] + " " + d.getUTCFullYear() + " "
            + p(d.getUTCHours()) + ":" + p(d.getUTCMinutes()) + " UTC";
    }

    function showToast(n) {
        const container = document.getElementById("live-toasts");
        if (!container || !window.bootstrap) return;

        const toast = el("div", "toast");
        toast.setAttribute("role", "status");
        toast.setAttribute("aria-live", "polite");
        toast.setAttribute("aria-atomic", "true");

        const header = el("div", "toast-header");
        const icon = el("i", "bi bi-suitcase2 text-brand me-2");
        icon.setAttribute("aria-hidden", "true");
        const title = el("strong", "me-auto", "Bag " + n.tagNumber);
        const close = el("button", "btn-close");
        close.type = "button";
        close.setAttribute("data-bs-dismiss", "toast");
        close.setAttribute("aria-label", "Close");
        header.append(icon, title, el("small", "text-muted", "just now"), close);

        const body = el("div", "toast-body");
        const line = el("div", "mb-1", "Status updated: ");
        line.append(badge(n));
        body.append(line);
        if (n.note) body.append(el("div", "small", n.note));
        const onThisPage = isReportPage(n.reportId);
        if (!onThisPage) {
            const link = el("a", "small", "View report");
            link.href = "/LostBags/Details/" + n.reportId;
            body.append(link);
        }

        toast.append(header, body);
        container.append(toast);
        const t = new bootstrap.Toast(toast, { delay: 8000 });
        toast.addEventListener("hidden.bs.toast", function () { toast.remove(); });
        t.show();
    }

    function updateListRow(n) {
        document.querySelectorAll('[data-report-id="' + n.reportId + '"] .js-report-status').forEach(function (slot) {
            if (slot.closest("#report-page")) return; // the report page is handled below
            slot.replaceChildren(badge(n));
        });
    }

    function isReportPage(reportId) {
        const page = document.getElementById("report-page");
        return !!page && page.dataset.reportId === reportId;
    }

    function updateReportPage(n) {
        if (!isReportPage(n.reportId)) return;
        const page = document.getElementById("report-page");

        page.querySelectorAll(".js-report-status").forEach(function (slot) { slot.replaceChildren(badge(n)); });

        const hint = document.getElementById("report-hint");
        if (hint) hint.textContent = n.hint;

        const timeline = document.getElementById("report-timeline");
        if (timeline) {
            const li = el("li", "report-timeline-item is-new");
            const dot = el("span", "report-timeline-dot " + n.badgeClass);
            const di = el("i", "bi " + n.icon);
            di.setAttribute("aria-hidden", "true");
            dot.append(di);
            const head = el("div", "d-flex flex-wrap justify-content-between gap-1");
            head.append(el("span", "fw-semibold", n.statusLabel), el("span", "small text-muted", formatUtc(n.changedAtUtc)));
            li.append(dot, head);
            if (n.note) li.append(el("div", "small text-break", n.note));
            li.append(el("div", "small text-muted", "Airport baggage team" + (n.changedBy ? " · " + n.changedBy : "")));
            timeline.prepend(li); // newest first, like the server-rendered list
        }

        // Hide actions the new status no longer allows (the server re-checks anyway).
        if (!n.canEdit) page.querySelectorAll(".js-action-edit").forEach(function (e) { e.remove(); });
        if (!n.canCancel) page.querySelectorAll(".js-action-cancel").forEach(function (e) { e.remove(); });
        if (!n.canEdit && !n.canCancel) {
            page.querySelectorAll(".js-actions-locked").forEach(function (e) { e.classList.remove("d-none"); });
        }
    }
})();
