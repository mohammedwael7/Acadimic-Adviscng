/**
 * The signed-in session: { accessToken, refreshToken, user }. It lives in localStorage so that every tab uses the
 * same pair, because a refresh token works once.
 */
export const KEY = "aas.session";

const listeners = new Set();
let cache = { raw: null, value: null };

export function read() {
  const raw = localStorage.getItem(KEY);
  // The same text gives the same object, so React can compare snapshots.
  if (raw !== cache.raw) {
    let value = null;
    try {
      value = JSON.parse(raw);
    } catch {
      /* Damaged storage means signed out. */
    }
    cache = { raw, value: value?.accessToken && value.user ? value : null };
  }
  return cache.value;
}

export function save({ accessToken, refreshToken, user }) {
  localStorage.setItem(KEY, JSON.stringify({ accessToken, refreshToken, user }));
  notify();
}

export function clear() {
  localStorage.removeItem(KEY);
  notify();
}

export function subscribe(listener) {
  const onStorage = (e) => {
    if (e.key === KEY || e.key === null) listener();
  };
  listeners.add(listener);
  window.addEventListener("storage", onStorage);
  return () => {
    listeners.delete(listener);
    window.removeEventListener("storage", onStorage);
  };
}

const notify = () => listeners.forEach((listener) => listener());
