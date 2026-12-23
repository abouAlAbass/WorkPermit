(() => {
  "use strict";

  const root = document.documentElement;
  if (root.getAttribute("data-theme-mode") === "system" && window.matchMedia) {
    const prefersDark = window.matchMedia("(prefers-color-scheme: dark)").matches;
    root.setAttribute("data-bs-theme", prefersDark ? "dark" : "light");
  }
})();
