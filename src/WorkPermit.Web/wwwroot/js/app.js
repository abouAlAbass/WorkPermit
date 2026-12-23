(() => {
  "use strict";

  const THEME_COOKIE_NAME = "WorkPermit.Theme";
  const ALLOWED_THEMES = new Set([
    "system",
    "light",
    "dark",
    "corporate-blue",
    "emerald-slate",
    "claude",
    "sap"
  ]);
  const FIXED_PRIMARY_THEMES = new Set(["Claude", "Sap", "claude", "sap"]);

  function resolveEffectiveTheme(mode) {
    if (mode === "system") {
      return window.matchMedia && window.matchMedia("(prefers-color-scheme: dark)").matches
        ? "dark"
        : "light";
    }
    return mode;
  }

  function syncThemeMenuState(mode) {
    document.querySelectorAll("[data-theme-select]").forEach((btn) => {
      const isActive = btn.getAttribute("data-theme-select") === mode;
      btn.classList.toggle("active", isActive);
      btn.setAttribute("aria-pressed", isActive ? "true" : "false");
    });
  }

  function applyTheme(mode, persistCookie = true) {
    if (!ALLOWED_THEMES.has(mode)) {
      return;
    }
    const effective = resolveEffectiveTheme(mode);
    document.documentElement.setAttribute("data-bs-theme", effective);
    document.documentElement.setAttribute("data-theme-mode", mode);
    if (persistCookie) {
      const secureFlag = window.location.protocol === "https:" ? "; Secure" : "";
      document.cookie = `${THEME_COOKIE_NAME}=${encodeURIComponent(mode)}; path=/; max-age=31536000; SameSite=Lax${secureFlag}`;
    }
    syncThemeMenuState(mode);
  }

  function getAntiforgeryToken() {
    const meta = document.querySelector('meta[name="request-verification-token"]');
    return meta ? meta.getAttribute("content") : null;
  }

  // Theme selector buttons
  document.addEventListener("click", (event) => {
    const btn = event.target.closest("[data-theme-select]");
    if (!btn) {
      return;
    }

    const mode = btn.getAttribute("data-theme-select");
    if (!mode || !ALLOWED_THEMES.has(mode)) {
      return;
    }

    applyTheme(mode, true);

    const token = getAntiforgeryToken();
    const isAuthenticated = document.documentElement.getAttribute("data-authenticated") === "true";
    if (isAuthenticated && token) {
      const formData = new FormData();
      formData.append("theme", mode);
      fetch("/Settings/Theme", {
        method: "POST",
        headers: { "RequestVerificationToken": token },
        body: formData
      }).catch(() => {});
    }
  });

  // React to OS theme change when in "system" mode
  if (window.matchMedia) {
    const mediaQuery = window.matchMedia("(prefers-color-scheme: dark)");
    mediaQuery.addEventListener("change", () => {
      if (document.documentElement.getAttribute("data-theme-mode") === "system") {
        applyTheme("system", false);
      }
    });
  }

  // Toggle PTW subtype panels without inline scripts or styles (strict CSP)
  function syncPermitSubtypePanels() {
    let selectedValue = null;
    const checkedRadio = document.querySelector("[data-permit-type-radio]:checked");
    if (checkedRadio) {
      selectedValue = checkedRadio.value;
    } else {
      const selector = document.querySelector("[data-permit-type-selector]");
      if (selector) {
        selectedValue = selector.value;
      }
    }

    if (!selectedValue) {
      return;
    }

    document.querySelectorAll("[data-permit-subtype-panel]").forEach((panel) => {
      const targetType = panel.getAttribute("data-permit-subtype-panel");
      panel.classList.toggle("d-none", targetType !== selectedValue);
    });
  }

  // Settings page: indicate when selected theme uses a fixed primary palette
  function syncSettingsBrandColorState() {
    const brandSection = document.querySelector("[data-brand-color-section]");
    if (!brandSection) {
      return;
    }

    const selectedThemeInput = document.querySelector("[data-settings-theme-input]:checked");
    const themeValue = selectedThemeInput ? selectedThemeInput.value : "";
    const isFixed = FIXED_PRIMARY_THEMES.has(themeValue);
    const notice = document.querySelector("[data-brand-color-fixed-notice]");

    brandSection.classList.toggle("wp-muted-section", isFixed);
    if (notice) {
      notice.classList.toggle("d-none", !isFixed);
    }
  }

  // Admin dashboard quick-approve confirmation modal
  function wireApproveConfirmationModal() {
    const modalEl = document.getElementById("approvePermitModal");
    if (!modalEl) {
      return;
    }

    modalEl.addEventListener("show.bs.modal", (event) => {
      const trigger = event.relatedTarget;
      if (!trigger) {
        return;
      }

      const permitId = trigger.getAttribute("data-permit-id") || "";
      const concurrencyStamp = trigger.getAttribute("data-concurrency-stamp") || "";
      const permitNumber = trigger.getAttribute("data-permit-number") || "";
      const permitTitle = trigger.getAttribute("data-permit-title") || "";

      const idInput = modalEl.querySelector("[data-approve-permit-id]");
      const stampInput = modalEl.querySelector("[data-approve-concurrency-stamp]");
      const numberLabel = modalEl.querySelector("[data-approve-permit-number]");
      const titleLabel = modalEl.querySelector("[data-approve-permit-title]");

      if (idInput) idInput.value = permitId;
      if (stampInput) stampInput.value = concurrencyStamp;
      if (numberLabel) numberLabel.textContent = permitNumber;
      if (titleLabel) titleLabel.textContent = permitTitle;
    });
  }

  document.addEventListener("change", (event) => {
    if (!event.target) {
      return;
    }
    if (event.target.matches("[data-permit-type-selector], [data-permit-type-radio]")) {
      syncPermitSubtypePanels();
    }
    if (event.target.matches("[data-settings-theme-input]")) {
      syncSettingsBrandColorState();
    }
  });

  // Auto-show Bootstrap toasts & connect SignalR notifications when authenticated
  document.addEventListener("DOMContentLoaded", () => {
    const initialMode = document.documentElement.getAttribute("data-theme-mode");
    if (initialMode && ALLOWED_THEMES.has(initialMode)) {
      if (initialMode === "system") {
        applyTheme("system", false);
      } else {
        syncThemeMenuState(initialMode);
      }
    }

    syncPermitSubtypePanels();
    syncSettingsBrandColorState();
    wireApproveConfirmationModal();

    document.querySelectorAll(".toast[data-wp-autohide='true']").forEach((el) => {
      if (window.bootstrap && window.bootstrap.Toast) {
        new window.bootstrap.Toast(el).show();
      }
    });

    const isAuthenticated = document.documentElement.getAttribute("data-authenticated") === "true";
    if (isAuthenticated && window.signalR) {
      const connection = new window.signalR.HubConnectionBuilder()
        .withUrl("/hubs/notifications")
        .withAutomaticReconnect()
        .build();

      connection.on("ReceiveNotification", (payload) => {
        const badge = document.getElementById("wp-notification-badge");
        if (badge) {
          const current = parseInt(badge.textContent || "0", 10) || 0;
          badge.textContent = String(current + 1);
          badge.classList.remove("d-none");
        }

        const container = document.getElementById("wp-toast-container");
        if (container && window.bootstrap && window.bootstrap.Toast) {
          const toast = document.createElement("div");
          toast.className = "toast";
          toast.setAttribute("role", "status");
          toast.setAttribute("aria-live", "polite");

          const header = document.createElement("div");
          header.className = "toast-header";

          const icon = document.createElement("i");
          icon.className = "bi bi-bell-fill text-primary me-2";
          icon.setAttribute("aria-hidden", "true");
          header.appendChild(icon);

          const title = document.createElement("strong");
          title.className = "me-auto";
          title.textContent = payload.title || "Notification";
          header.appendChild(title);

          const closeBtn = document.createElement("button");
          closeBtn.type = "button";
          closeBtn.className = "btn-close";
          closeBtn.setAttribute("data-bs-dismiss", "toast");
          closeBtn.setAttribute("aria-label", "Close");
          header.appendChild(closeBtn);

          const body = document.createElement("div");
          body.className = "toast-body";
          body.textContent = payload.message || "";

          toast.appendChild(header);
          toast.appendChild(body);
          container.appendChild(toast);

          toast.addEventListener("hidden.bs.toast", () => {
            toast.remove();
          });

          new window.bootstrap.Toast(toast).show();
        }
      });

      connection.start().catch(() => {});
    }
  });
})();
