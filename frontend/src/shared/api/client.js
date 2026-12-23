import axios from "axios";
import { toApiError } from "./errors";
import * as session from "./session";

export const USE_MOCK = import.meta.env.VITE_USE_MOCK === "true";

/**
 * The only way to the backend. Paths are the documented ones, without `/api/v1`.
 * Pass `{ anonymous: true }` on the public auth endpoints: they send no token and never renew one.
 */
export const api = axios.create({ baseURL: `${import.meta.env.VITE_API_URL ?? ""}/api/v1` });

if (USE_MOCK) {
  // The mock answers in place of the network, so services and pages run the same code in both modes.
  api.defaults.adapter = async (config) => (await import("../../mock/server")).answer(config);
}

api.interceptors.request.use((config) => {
  const token = config.anonymous ? null : session.read()?.accessToken;
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

api.interceptors.response.use(undefined, async (failure) => {
  const { config, response } = failure;
  const error = toApiError(failure);

  if (error.code === "PASSWORD_CHANGE_REQUIRED") {
    const current = session.read();
    if (current && !current.user.mustChangePassword) {
      session.save({ ...current, user: { ...current.user, mustChangePassword: true } });
    }
  }

  if (response?.status !== 401 || config.anonymous || !session.read()) throw error;
  if (config.renewed) {
    session.clear();
    throw error;
  }
  await renew(config.headers.Authorization);
  return api.request({ ...config, renewed: true });
});

let renewal = null;

/** One renewal at a time in this tab, and one across tabs where the browser has Web Locks. */
function renew(refusedHeader) {
  renewal ??= exclusive(async () => {
    const current = session.read();
    // Another request or another tab may have renewed while this one waited.
    if (current && `Bearer ${current.accessToken}` !== refusedHeader) return;
    if (!current) throw toApiError({ response: { status: 401 } });
    try {
      const { data } = await api.post(
        "/auth/refresh",
        { refreshToken: current.refreshToken },
        { anonymous: true },
      );
      if (!session.read()) throw toApiError({ response: { status: 401 } }); // signed out meanwhile
      session.save(data);
    } catch (error) {
      if (error.status === 401 || error.status === 400) session.clear();
      throw error;
    }
  }).finally(() => {
    renewal = null;
  });
  return renewal;
}

const exclusive = (work) => (navigator.locks ? navigator.locks.request("aas.renew", work) : work());
