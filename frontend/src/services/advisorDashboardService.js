import api from "./api";
import {
  USE_MOCK,
  advisorDashboardMock,
} from "./mockApi";

export async function getAdvisorDashboard() {
  if (USE_MOCK) return advisorDashboardMock();
  const res = await api.get("/advisor/dashboard"); // افتراضي، اتأكدي من الباك
  return res.data;
}
