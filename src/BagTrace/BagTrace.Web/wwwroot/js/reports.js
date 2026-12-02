const filter = document.querySelector("[data-report-filter]");
if (filter) {
    const from = filter.elements.From;
    const through = filter.elements.Through;
    const updateBounds = () => {
        from.max = through.value;
        through.min = from.value;
    };
    from.addEventListener("input", updateBounds);
    through.addEventListener("input", updateBounds);
    updateBounds();
}

if (typeof Chart !== "undefined") {
    document.querySelectorAll("[data-report-chart]").forEach(canvas => {
        const rows = [...canvas.closest("section").querySelectorAll("tbody tr")];
        new Chart(canvas, {
            type: "bar",
            data: {
                labels: rows.map(row => row.cells[0].textContent.trim()),
                datasets: [{ label: "Cases", data: rows.map(row => Number(row.cells[1].textContent)), backgroundColor: "#62b9ef" }]
            },
            options: {
                animation: false,
                maintainAspectRatio: false,
                plugins: { legend: { display: false } },
                scales: {
                    x: { ticks: { color: "#d3dae3", maxTicksLimit: 16 }, grid: { display: false } },
                    y: { beginAtZero: true, ticks: { color: "#d3dae3", precision: 0 }, grid: { color: "#465364" } }
                }
            }
        });
    });
} else {
    document.querySelectorAll("[data-report-chart]").forEach(canvas => {
        canvas.parentElement.hidden = true;
        canvas.closest("section").querySelector("details").open = true;
    });
}
