/**
 * How the system looks for this viewer: theme, text size and table density. It lives in this browser only, because the
 * API has no place for it yet.
 */
const KEY = "aams-display";
export const DEFAULT_DISPLAY = { theme: "light", font: "medium", density: "comfortable" };

export function readDisplay() {
  try {
    return { ...DEFAULT_DISPLAY, ...JSON.parse(localStorage.getItem(KEY) ?? "{}") };
  } catch {
    return DEFAULT_DISPLAY;
  }
}

export function applyDisplay({ theme, font, density }) {
  const root = document.documentElement.dataset;
  root.theme = theme;
  root.font = font;
  root.density = density;
}

export function saveDisplay(display) {
  try {
    localStorage.setItem(KEY, JSON.stringify(display));
  } catch {
    // Private windows may refuse storage; the choice still applies until the page reloads.
  }
  applyDisplay(display);
}
