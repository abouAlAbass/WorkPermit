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

  function applyTheme(mode) {
    if (!ALLOWED_THEMES.has(mode)) {
      return;
    }
    const effective = resolveEffectiveTheme(mode);
    document.documentElement.setAttribute("data-bs-theme", effective);
    document.documentElement.setAttribute("data-theme-mode", mode);
    document.cookie = `${THEME_COOKIE_NAME}=${encodeURIComponent(mode)}; path=/; max-age=31536000; SameSite=Lax`;
    syncThemeMenuState(mode);
  }

  function getAntiforgeryToken() {
    const meta = document.querySelector('meta[name="request-verification-token"]');
    return meta ? meta.getAttribute("content") : null;
  }

  // Attach Antiforgery token to all htmx non-GET requests
  document.addEventListener("htmx:configRequest", (event) => {
    const token = getAntiforgeryToken();
    if (token) {
      event.detail.headers["RequestVerificationToken"] = token;
    }
  });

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

    applyTheme(mode);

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
        applyTheme("system");
      }
    });
  }

  // Toggle PTW subtype panels without inline scripts or styles (strict CSP)
  function syncPermitSubtypePanels() {
    const selector = document.querySelector("[data-permit-type-selector]");
    if (!selector) {
      return;
    }

    const selectedValue = selector.value;
    document.querySelectorAll("[data-permit-subtype-panel]").forEach((panel) => {
      const targetType = panel.getAttribute("data-permit-subtype-panel");
      if (targetType === selectedValue) {
        panel.classList.remove("d-none");
      } else {
        panel.classList.add("d-none");
      }
    });
  }

  document.addEventListener("change", (event) => {
    if (event.target && event.target.matches("[data-permit-type-selector]")) {
      syncPermitSubtypePanels();
    }
  });

  // Auto-show Bootstrap toasts & connect SignalR notifications when authenticated
  document.addEventListener("DOMContentLoaded", () => {
    const initialMode = document.documentElement.getAttribute("data-theme-mode");
    if (initialMode && ALLOWED_THEMES.has(initialMode)) {
      syncThemeMenuState(initialMode);
    }
    syncPermitSubtypePanels();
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
          const title = document.createElement("strong");
          title.className = "me-auto";
          title.textContent = payload.title || "Notification";
          header.appendChild(title);
          const body = document.createElement("div");
          body.className = "toast-body";
          body.textContent = payload.message || "";
          toast.appendChild(header);
          toast.appendChild(body);
          container.appendChild(toast);
          new window.bootstrap.Toast(toast).show();
        }
      });

      connection.start().catch(() => {});
    }
  });
})();
