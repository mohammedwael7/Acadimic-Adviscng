import api from "./api";
import { USE_MOCK, advisorProfileMock, advisorProfileSaveMock } from "./mockApi";

export async function getAdvisorProfile() {
  if (USE_MOCK) return advisorProfileMock();
  const res = await api.get("/advisor/profile"); // افتراضي، اتأكدي من الباك
  return res.data;
}

export async function saveAdvisorProfile({ phone }) {
  if (USE_MOCK) return advisorProfileSaveMock(phone);
  const res = await api.put("/advisor/profile", { phone });
  return res.data;
}