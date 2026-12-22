// import api from "./api";

// export async function getStudyPlan() {
//   const res = await api.get("/student/study-plan"); // افتراضي، اتأكدي من الباك
//   return res.data;
// }

import api from "./api";
import { USE_MOCK, studyPlanMock } from "./mockApi";

export async function getStudyPlan() {
  if (USE_MOCK) return studyPlanMock();
  const res = await api.get("/student/study-plan");
  return res.data;
}