// import api from "./api";

// export async function getProfile() {
//   const res = await api.get("/student/profile"); // افتراضي، اتأكدي من الباك
//   return res.data;
// }

// export async function updateContact({ phone }) {
//   const res = await api.put("/student/contact", { phone });
//   return res.data;
// }
/////////////////////////////////////////////////////////////////////////////
import api from "./api";
import { USE_MOCK, profileMock } from "./mockApi";

export async function getProfile() {
  if (USE_MOCK) return profileMock();
  const res = await api.get("/student/profile");
  return res.data;
}

export async function updateContact({ phone }) {
  if (USE_MOCK) return { ok: true };
  const res = await api.put("/student/contact", { phone });
  return res.data;
}
