import api from "../../shared/api/api";
import {
  USE_MOCK, advisorLoginMock, resetRequestMock, resetVerifyMock, resetPasswordMock,
} from "../../mock/mockApi";

export async function advisorLogin({ email, password }) {
  if (USE_MOCK) return advisorLoginMock(email, password);
  const res = await api.post("/auth/advisor/login", { email, password }); // افتراضي
  return res.data;
}

export async function requestResetCode(email) {
  if (USE_MOCK) return resetRequestMock();
  const res = await api.post("/auth/password-reset/request-code", { email });
  return res.data;
}

export async function verifyResetCode({ email, code }) {
  if (USE_MOCK) return resetVerifyMock(code);
  const res = await api.post("/auth/password-reset/verify-code", { email, code });
  return res.data;
}

export async function resetPassword({ email, code, newPassword }) {
  if (USE_MOCK) return resetPasswordMock();
  const res = await api.post("/auth/password-reset/reset", { email, code, newPassword });
  return res.data;
}