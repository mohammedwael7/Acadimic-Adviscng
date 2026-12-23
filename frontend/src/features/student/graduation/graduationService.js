// import api from "../../../shared/api/api";

// export async function getGraduationProgress() {
//   const res = await api.get("/student/graduation-progress"); // افتراضي، اتأكدي من الباك
//   return res.data;
// }

import api from "../../../shared/api/api";
import { USE_MOCK, graduationMock } from "../../../mock/mockApi";

export async function getGraduationProgress() {
  if (USE_MOCK) return graduationMock();
  const res = await api.get("/student/graduation-progress");
  return res.data;
}