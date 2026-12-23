// import api from "../../../shared/api/api";

// export async function getDashboard() {
//   const res = await api.get("/student/dashboard"); // الـ endpoint  مع الباك
//   return res.data;
// }

import api from "../../../shared/api/api";
import { USE_MOCK, dashboardMock } from "../../../mock/mockApi";

export async function getDashboard() {
  if (USE_MOCK) return dashboardMock();
  const res = await api.get("/student/dashboard");
  return res.data;
}