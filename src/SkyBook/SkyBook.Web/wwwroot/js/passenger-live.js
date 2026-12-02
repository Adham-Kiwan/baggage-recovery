// SB-13 / M4: live lost-report updates for logged-in passengers.
// Connects to PassengerHub; the server puts this connection in the passenger's own group (from the auth cookie),
// so we only ever receive our own reports' changes.
// A push is only a "something changed" signal + toast text. The open report page then re-fetches its live section
// from the server (SB-24), so which buttons/forms it shows is always decided by the server-side rules.
// Toasts are built with textContent (never innerHTML with pushed text), so a note typed by staff can't inject HTML;
// the re-fetched fragment is Razor output, which HTML-encodes everything.
(function () {
    "use strict";
    if (!window.signalR) return; // CDN blocked: the pages still work, just without live updates

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/passenger")
        .withAutomaticReconnect() // retries after 0, 2, 10, 30 s when the connection drops
        .configureLogging(signalR.LogLevel.Warning)
        .build();

    connection.on("reportUpdated", function (n) {
        showToast(n);
        updateListRow(n);
        if (isReportPage(n.reportId)) refreshReportPage();
        refreshNotificationsPage();
        refreshBell();
    });

    // Pushes sent while we were disconnected are lost, so catch up from the server after a reconnect.
    connection.onreconnected(function () {
        refreshReportPage();
        refreshNotificationsPage();
        refreshBell();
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

    // ---- report page: re-fetch the live fragment (SB-24) ------------------------------------------------------

    function refreshReportPage() { refreshLive("report-page", "report-live"); }
    function refreshNotificationsPage() { refreshLive("notifications-page", "notifications-live"); } // SB-18

    const inFlight = {}; // pageId -> { again: bool } while a fetch is running

    async function refreshLive(pageId, containerId) {
        const page = document.getElementById(pageId);
        const container = document.getElementById(containerId);
        if (!page || !container || !page.dataset.liveUrl) return;
        if (inFlight[pageId]) { inFlight[pageId].again = true; return; } // a burst of pushes → at most one extra fetch, always the latest state
        const state = inFlight[pageId] = { again: false };
        try {
            do {
                state.again = false;
                const res = await fetch(page.dataset.liveUrl, {
                    headers: { "X-Requested-With": "XMLHttpRequest" },
                    cache: "no-store",
                    credentials: "same-origin"
                });
                if (!res.ok) { console.warn("Live refresh failed", res.status); break; }
                swapKeepingInput(container, await res.text());
            } while (state.again);
        } catch (err) {
            console.warn("Live refresh failed", err);
        } finally {
            delete inFlight[pageId];
        }
    }

    // A form is "the same" after the refresh if its action and hidden values (e.g. VerificationId) are unchanged:
    // then whatever the passenger was typing is put back, so a push never wipes a half-written answer or address.
    function formKey(form) {
        const hidden = Array.from(form.querySelectorAll('input[type="hidden"]'))
            .filter(function (i) { return i.name !== "__RequestVerificationToken"; })
            .map(function (i) { return i.name + "=" + i.value; });
        return (form.getAttribute("action") || "") + "|" + hidden.join("&");
    }

    function swapKeepingInput(container, html) {
        const saved = {};
        container.querySelectorAll("form[data-preserve-input]").forEach(function (form) {
            const values = {};
            form.querySelectorAll('input:not([type="hidden"]), textarea, select').forEach(function (i) {
                if (!i.name) return;
                if (i.type === "radio" || i.type === "checkbox") {
                    if (i.checked) values[i.name] = { checked: i.value }; // SB-26: remember which option, not its text
                } else if (i.value) {
                    values[i.name] = i.value;
                }
            });
            saved[formKey(form)] = values;
        });
        const openCollapses = Array.from(container.querySelectorAll(".collapse.show")).map(function (c) { return c.id; });
        const focused = document.activeElement && container.contains(document.activeElement) ? document.activeElement.name : null;

        container.innerHTML = html;

        container.querySelectorAll("form[data-preserve-input]").forEach(function (form) {
            const values = saved[formKey(form)];
            if (!values) return;
            Object.keys(values).forEach(function (name) {
                const value = values[name];
                if (typeof value === "object") {
                    const option = Array.from(form.querySelectorAll('[name="' + CSS.escape(name) + '"]'))
                        .find(function (i) { return i.value === value.checked; });
                    if (option) {
                        option.checked = true;
                        option.dispatchEvent(new Event("change", { bubbles: true })); // e.g. re-show the address fields
                    }
                    return;
                }
                const input = form.querySelector('[name="' + CSS.escape(name) + '"]');
                if (input && input.type !== "hidden") input.value = value;
            });
        });
        openCollapses.forEach(function (id) {
            const c = id && document.getElementById(id);
            if (c) c.classList.add("show");
        });
        if (focused) {
            const f = container.querySelector('[name="' + CSS.escape(focused) + '"]');
            if (f) f.focus();
        }
        // New form elements: let jQuery Validate (client validation) pick them up.
        if (window.jQuery && jQuery.validator && jQuery.validator.unobtrusive) jQuery.validator.unobtrusive.parse(container);
    }

    // ---- navbar bell (SB-18) ----------------------------------------------------------------------------------

    async function refreshBell() {
        const bell = document.getElementById("notification-bell");
        if (!bell || !bell.dataset.countUrl) return;
        try {
            const res = await fetch(bell.dataset.countUrl, { cache: "no-store", credentials: "same-origin" });
            if (!res.ok) return;
            const data = await res.json();
            const badge = bell.querySelector(".js-unread-count");
            if (!badge) return;
            badge.textContent = data.unread > 99 ? "99+" : String(data.unread);
            badge.classList.toggle("d-none", data.unread === 0);
            bell.setAttribute("aria-label", "Notifications, " + data.unread + " unread");
        } catch (err) {
            console.warn("Bell refresh failed", err);
        }
    }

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
        const line = el("div", "d-flex flex-wrap align-items-center gap-2 mb-1");
        line.append(el("span", "fw-semibold", n.title), badge(n));
        body.append(line);
        if (n.message) body.append(el("div", "small text-break", n.message));
        if (!isReportPage(n.reportId)) {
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
            if (slot.closest("#report-page")) return; // the report page re-fetches itself
            slot.replaceChildren(badge(n));
        });
        // SB-21: "Your action needed" pill on the Lost Bags list.
        document.querySelectorAll('[data-report-id="' + n.reportId + '"] .js-action-needed').forEach(function (pill) {
            pill.classList.toggle("d-none", !n.needsAction);
        });
    }

    function isReportPage(reportId) {
        const page = document.getElementById("report-page");
        return !!page && page.dataset.reportId === reportId;
    }
})();
