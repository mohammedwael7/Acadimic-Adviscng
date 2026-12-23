import { api } from "../../shared/api/client";
import * as session from "../../shared/api/session";

const PUBLIC = { anonymous: true };
const data = (response) => response.data;

export const loginStudent = ({ nationalId, studentCode }) =>
  api.post("/auth/student/login", { nationalId, studentCode }, PUBLIC).then(data);

export const loginStaff = ({ email, password }) =>
  api.post("/auth/staff/login", { email, password }, PUBLIC).then(data);

export const getStudentCode = (nationalId) =>
  api.post("/auth/student/code", { nationalId }, PUBLIC).then(data);

/** Answers a new session, because the change ends every other one. */
export const changePassword = ({ currentPassword, newPassword }) =>
  api.post("/auth/change-password", { currentPassword, newPassword }).then(data);

/**
 * Proposed paths. The contract has one `/auth/password-reset`, and the backend has not built it, so these work only
 * with the mock today.
 */
export const requestResetCode = (email) => api.post("/auth/password-reset/request-code", { email }, PUBLIC);
export const verifyResetCode = ({ email, code }) =>
  api.post("/auth/password-reset/verify-code", { email, code }, PUBLIC);
export const resetPassword = ({ email, code, newPassword }) =>
  api.post("/auth/password-reset/reset", { email, code, newPassword }, PUBLIC);

/** Signs out here even when the server cannot be told. */
export async function logout() {
  const refreshToken = session.read()?.refreshToken;
  try {
    if (refreshToken) await api.post("/auth/logout", { refreshToken });
  } catch {
    /* The refresh token ends by itself, and the user must not stay signed in on this device. */
  } finally {
    session.clear();
  }
}
