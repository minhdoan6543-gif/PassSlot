// PassSlot Mobile App-Shell Global Helpers

(function () {
    "use strict";

    /**
     * Show a floating Bootstrap 5 Toast notification without shifting page layout.
     * @param {string} message
     * @param {'success'|'danger'|'warning'|'info'} type
     */
    window.showPassSlotToast = function (message, type) {
        if (!message) return;
        const container = document.getElementById("psToastContainer");
        if (!container || typeof bootstrap === "undefined") return;

        const tone = (type || "success").toLowerCase();
        const styleMap = {
            success: { bg: "bg-success text-white", icon: "bi-check-circle-fill" },
            danger: { bg: "bg-danger text-white", icon: "bi-exclamation-triangle-fill" },
            warning: { bg: "bg-warning text-dark", icon: "bi-exclamation-circle-fill" },
            info: { bg: "bg-dark text-white", icon: "bi-info-circle-fill" }
        };
        const cfg = styleMap[tone] || styleMap.info;
        const closeClass = tone === "warning" ? "btn-close" : "btn-close btn-close-white";

        const toastEl = document.createElement("div");
        toastEl.className = `toast align-items-center ${cfg.bg}`;
        toastEl.setAttribute("role", "alert");
        toastEl.setAttribute("aria-live", "assertive");
        toastEl.setAttribute("aria-atomic", "true");

        toastEl.innerHTML = `
            <div class="d-flex align-items-center px-3 py-2 gap-2">
                <i class="bi ${cfg.icon} fs-5 flex-shrink-0"></i>
                <div class="toast-body p-1 small fw-semibold flex-grow-1"></div>
                <button type="button" class="${closeClass} ms-2 flex-shrink-0" data-bs-dismiss="toast" aria-label="Đóng"></button>
            </div>
        `;
        toastEl.querySelector(".toast-body").textContent = message;

        container.appendChild(toastEl);
        const toast = new bootstrap.Toast(toastEl, { delay: 4500 });
        toastEl.addEventListener("hidden.bs.toast", () => toastEl.remove());
        toast.show();
    };

    /**
     * Live countdown ticker for elements with [data-countdown-iso]
     */
    function updateAllCountdowns() {
        const nodes = document.querySelectorAll("[data-countdown-iso]");
        if (!nodes.length) return;
        const nowMs = Date.now();

        nodes.forEach((el) => {
            const iso = el.getAttribute("data-countdown-iso");
            if (!iso) return;
            const targetMs = new Date(iso).getTime();
            if (isNaN(targetMs)) return;

            const diffSec = Math.floor((targetMs - nowMs) / 1000);
            const textEl = el.querySelector(".countdown-text") || el;

            if (diffSec <= 0) {
                textEl.textContent = "Đã tới giờ";
                el.classList.add("urgent");
                return;
            }

            const totalMins = Math.floor(diffSec / 60);
            const hrs = Math.floor(diffSec / 3600);
            const mins = Math.floor((diffSec % 3600) / 60);
            const secs = diffSec % 60;

            if (hrs >= 24) {
                const days = Math.floor(hrs / 24);
                const remHrs = hrs % 24;
                textEl.textContent = `Còn ${days} ngày ${remHrs}g`;
            } else if (hrs > 0) {
                textEl.textContent = `Còn ${String(hrs).padStart(2, "0")}:${String(mins).padStart(2, "0")}:${String(secs).padStart(2, "0")}`;
            } else {
                textEl.textContent = `Còn ${String(mins).padStart(2, "0")}:${String(secs).padStart(2, "0")}`;
            }

            el.classList.toggle("urgent", totalMins < 45);
        });
    }

    document.addEventListener("DOMContentLoaded", function () {
        // Trigger server-rendered TempData toasts automatically
        document.querySelectorAll("#psToastContainer .toast[data-auto-toast='true']").forEach((el) => {
            if (typeof bootstrap !== "undefined") {
                const t = new bootstrap.Toast(el, { delay: 4500 });
                t.show();
            }
        });

        // Start live countdown ticker if any countdown elements exist
        if (document.querySelector("[data-countdown-iso]")) {
            updateAllCountdowns();
            setInterval(updateAllCountdowns, 1000);
        }
    });
})();
