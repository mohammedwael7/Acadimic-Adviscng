import { AxiosError } from "axios";
import { beforeEach, expect, test, vi } from "vitest";
import { api } from "./client";
import * as session from "./session";

const user = { userId: 1, fullName: "طالب", role: "Student", mustChangePassword: false };
const start = (n) => ({
  accessToken: `access-${n}`,
  refreshToken: `refresh-${n}`,
  expiresInSeconds: 900,
  user,
});

/** Replaces the network. `answer(config)` returns [status, body]. */
let requests;
function serve(answer) {
  requests = [];
  api.defaults.adapter = async (config) => {
    requests.push(config);
    const [status, data] = await answer(config);
    const response = { status, data, headers: {}, config };
    if (status >= 400) throw new AxiosError("failed", String(status), config, null, response);
    return response;
  };
}
const bearer = (config) => config.headers.Authorization;
const renewals = () => requests.filter((r) => r.url === "/auth/refresh");

beforeEach(() => session.clear());

test("calls the documented /api/v1 address with the access token", async () => {
  session.save(start(1));
  serve(() => [200, "ok"]);
  await api.get("/students/me/profile");
  expect(requests[0].baseURL).toBe("http://api.test/api/v1");
  expect(bearer(requests[0])).toBe("Bearer access-1");
});

test("renews an ended access token once and repeats the request", async () => {
  session.save(start(1));
  serve((c) => {
    if (c.url === "/auth/refresh") return [200, start(2)];
    return bearer(c) === "Bearer access-2" ? [200, "ok"] : [401, {}];
  });
  expect((await api.get("/x")).data).toBe("ok");
  expect(JSON.parse(renewals()[0].data)).toEqual({ refreshToken: "refresh-1" });
  expect(bearer(renewals()[0])).toBeUndefined();
  expect(session.read()).toMatchObject({ accessToken: "access-2", refreshToken: "refresh-2" });
});

test("shares one renewal between requests that fail together", async () => {
  session.save(start(1));
  serve(async (c) => {
    if (c.url === "/auth/refresh") {
      await new Promise((r) => setTimeout(r, 5));
      return [200, start(2)];
    }
    return bearer(c) === "Bearer access-2" ? [200, c.url] : [401, {}];
  });
  const all = await Promise.all(["/a", "/b", "/c"].map((u) => api.get(u)));
  expect(all.map((r) => r.data)).toEqual(["/a", "/b", "/c"]);
  expect(renewals()).toHaveLength(1);
});

test("uses the pair another tab already renewed, because a refresh token works once", async () => {
  session.save(start(1));
  serve((c) => {
    if (bearer(c) === "Bearer access-1") {
      session.save(start(2)); // the other tab
      return [401, {}];
    }
    return [200, "ok"];
  });
  expect((await api.get("/x")).data).toBe("ok");
  expect(renewals()).toHaveLength(0);
});

test("signs out when the renewal is refused", async () => {
  session.save(start(1));
  serve(() => [401, { title: "انتهت الجلسة. سجل الدخول مرة أخرى", code: "SESSION_ENDED" }]);
  await expect(api.get("/x")).rejects.toMatchObject({ status: 401, code: "SESSION_ENDED" });
  expect(session.read()).toBeNull();
});

test("keeps the session when the renewal cannot reach the server", async () => {
  session.save(start(1));
  serve((c) => {
    if (c.url === "/auth/refresh") throw new Error("Network Error");
    return [401, {}];
  });
  await expect(api.get("/x")).rejects.toMatchObject({ status: 0 });
  expect(session.read()).toMatchObject({ refreshToken: "refresh-1" });
});

test("does not bring a session back when the user signed out during the renewal", async () => {
  session.save(start(1));
  serve((c) => {
    if (c.url !== "/auth/refresh") return [401, {}];
    session.clear();
    return [200, start(2)];
  });
  await expect(api.get("/x")).rejects.toMatchObject({ status: 401 });
  expect(session.read()).toBeNull();
});

test("a wrong password is an error, not an ended session", async () => {
  serve(() => [401, { title: "بيانات الدخول غير صحيحة", code: "LOGIN_FAILED" }]);
  await expect(api.post("/auth/staff/login", {}, { anonymous: true })).rejects.toMatchObject({
    code: "LOGIN_FAILED",
  });
  expect(requests).toHaveLength(1);
});

test("marks the session when the server asks for a new password", async () => {
  session.save(start(1));
  serve(() => [403, { code: "PASSWORD_CHANGE_REQUIRED" }]);
  await expect(api.get("/x")).rejects.toMatchObject({ status: 403 });
  expect(session.read().user.mustChangePassword).toBe(true);
});

test("tells listeners about changes here and in other tabs", () => {
  const heard = vi.fn();
  const stop = session.subscribe(heard);
  session.save(start(1));
  window.dispatchEvent(new StorageEvent("storage", { key: session.KEY }));
  stop();
  session.clear();
  expect(heard).toHaveBeenCalledTimes(2);
});

test("an unreadable stored session counts as signed out", () => {
  localStorage.setItem(session.KEY, "{broken");
  expect(session.read()).toBeNull();
});
