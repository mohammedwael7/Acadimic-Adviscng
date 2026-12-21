import api from "./api";
import {
  USE_MOCK,
  loginMock,
  advisorLoginMock,
  forgotPasswordMock,
  verifyResetCodeMock,
  resetPasswordMock,
} from "./mockApi";

export async function login({ nationalId, studentCode }) {
  if (USE_MOCK) return loginMock();
  const res = await api.post("/auth/login", { nationalId, studentCode });
  return res.data;
}

export async function advisorLogin({ email, password }) {
  if (USE_MOCK) return advisorLoginMock();
  const res = await api.post("/auth/advisor/login", { email, password });
  return res.data;
}

// 1) إرسال كود التأكيد على البريد (بتتستخدم كمان في "اعادة ارسال الكود")
export async function forgotPassword({ email }) {
  if (USE_MOCK) return forgotPasswordMock();
  const res = await api.post("/auth/advisor/forgot-password", { email });
  return res.data;
}

// 2) التحقق من الكود
export async function verifyResetCode({ email, code }) {
  if (USE_MOCK) return verifyResetCodeMock(code);
  const res = await api.post("/auth/advisor/verify-reset-code", { email, code });
  return res.data;
}

// 3) تعيين كلمة المرور الجديدة
export async function resetPassword({ email, code, newPassword }) {
  if (USE_MOCK) return resetPasswordMock();
  const res = await api.post("/auth/advisor/reset-password", { email, code, newPassword });
  return res.data;
}