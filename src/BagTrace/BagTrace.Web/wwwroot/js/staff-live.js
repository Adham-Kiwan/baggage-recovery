(() => {
    const container = document.querySelector("[data-staff-live]");
    const region = document.querySelector("[data-staff-fragment]");
    if (!container || !region || !window.signalR) return;

    const connection = new signalR.HubConnectionBuilder()
        .withUrl(container.dataset.staffLive)
        .withAutomaticReconnect()
        .build();
    const toast = document.getElementById("staff-case-toast");
    let refreshVersion = 0;
    let authorized = true;

    async function refresh() {
        if (!authorized) return;
        const version = ++refreshVersion;
        try {
            const response = await fetch(region.dataset.staffFragment, { cache: "no-store" });
            if (response.redirected || response.status === 401 || response.status === 403) {
                authorized = false;
                await connection.stop();
                return;
            }
            if (!response.ok) return;

            const html = await response.text();
            if (version !== refreshVersion || !authorized) return;

            const previousForm = region.querySelector("[data-case-form]");
            const previousStatus = previousForm?.elements["Change.PreviousStatus"].value;
            const selected = previousForm?.elements["Change.Status"].value;
            const note = previousForm?.elements["Change.Note"].value;
            region.innerHTML = html;

            const form = region.querySelector("[data-case-form]");
            if (form && form.elements["Change.PreviousStatus"].value === previousStatus) {
                form.elements["Change.Status"].value = selected;
                form.elements["Change.Note"].value = note;
            }
            if (form) window.jQuery?.validator?.unobtrusive?.parse(form);
        } catch (error) {
            console.debug("BagTrace could not refresh the case view.", error);
        }
    }

    connection.on("CasesChanged", async isNew => {
        await refresh();
        if (isNew && authorized && toast) bootstrap.Toast.getOrCreateInstance(toast).show();
    });
    connection.onreconnected(() => refresh());
    connection.onclose(() => {
        if (authorized) setTimeout(start, 5000);
    });
    async function start() {
        if (!authorized) return;
        try {
            await connection.start();
            await refresh();
        } catch (error) {
            if (error.statusCode === 401 || error.statusCode === 403) {
                authorized = false;
                return;
            }
            setTimeout(start, 5000);
        }
    }
    start();
})();
