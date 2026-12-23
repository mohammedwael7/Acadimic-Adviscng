import api from "../../../shared/api/api";
import {
  USE_MOCK,
  advisorDashboardMock,
} from "../../../mock/mockApi";

export async function getAdvisorDashboard() {
  if (USE_MOCK) return advisorDashboardMock();
  const res = await api.get("/advisor/dashboard"); // افتراضي، اتأكدي من الباك
  return res.data;
}
