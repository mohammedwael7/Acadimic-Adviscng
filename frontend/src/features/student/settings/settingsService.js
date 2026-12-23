import api from "../../../shared/api/api";
import { USE_MOCK } from "../../../mock/mockApi";

export async function changePassword({ currentPassword, newPassword }) {
  if (USE_MOCK) return { ok: true }; // الباك مفيهوش endpoint لده لحد دلوقتي
  const res = await api.post("/auth/change-password", { currentPassword, newPassword }); // افتراضي
  return res.data;
}