const preview = document.querySelector("[data-photo-analysis]");
if (preview) {
    const form = preview.closest("form");
    const photo = form.elements.Photo;
    const consent = preview.querySelector("input");
    const button = preview.querySelector("button");
    const message = preview.querySelector("[role=status]");
    let selection = 0;
    let busy = false;

    const refreshButton = () => {
        button.disabled = busy || !photo.files.length || !consent.checked;
    };

    for (const name of ["BagType", "Color", "Brand", "Marks"]) {
        form.elements[name].addEventListener("input", () => clearSuggestion(form.elements[name]));
    }
    function clearSuggestion(field) {
        field.classList.remove("ai-suggested");
        const label = field.labels[0];
        label.querySelector(".ai-marker")?.remove();
    }

    photo.addEventListener("change", () => {
        selection++;
        consent.checked = false;
        message.textContent = "";
        refreshButton();
    });
    consent.addEventListener("change", refreshButton);
    button.addEventListener("click", async () => {
        const file = photo.files[0];
        const requestSelection = selection;
        if (file.size > 5 * 1024 * 1024 || !/\.(jpe?g|png)$/i.test(file.name)) {
            message.textContent = "Choose a JPG or PNG photo up to 5 MB.";
            return;
        }
        const fields = Object.fromEntries(["BagType", "Color", "Brand", "Marks"].map(name => [name, form.elements[name].value]));
        const body = new FormData();
        body.append("photo", file);
        body.append("photoReviewed", "true");
        body.append("__RequestVerificationToken", form.elements.__RequestVerificationToken.value);
        busy = true;
        refreshButton();
        message.textContent = "Analyzing photo…";
        try {
            const response = await fetch(preview.dataset.photoAnalysis, { method: "POST", body });
            if (response.redirected) throw new Error();
            const result = await response.json();
            if (requestSelection !== selection) return;
            if (!response.ok) {
                message.textContent = result.message || "Analysis is unavailable. Continue with manual entry.";
                return;
            }
            for (const [name, oldValue] of Object.entries(fields)) {
                const field = form.elements[name];
                const suggested = result[name[0].toLowerCase() + name.slice(1)];
                if (suggested == null || field.value !== oldValue) continue;
                const value = String(suggested);
                if (field instanceof HTMLSelectElement && ![...field.options].some(option => option.value === value)) continue;
                field.value = value;
                clearSuggestion(field);
                field.classList.add("ai-suggested");
                const marker = document.createElement("span");
                marker.className = "ai-marker badge text-bg-warning ms-2";
                marker.textContent = "AI suggestion";
                field.labels[0].append(marker);
            }
            message.textContent = "Review the suggested fields before registering the bag.";
        } catch {
            if (requestSelection === selection)
                message.textContent = "Analysis is unavailable. Continue with manual entry.";
        } finally {
            busy = false;
            refreshButton();
        }
    });
    refreshButton();
}
