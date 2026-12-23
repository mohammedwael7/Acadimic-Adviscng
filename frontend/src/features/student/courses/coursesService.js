// import api from "../../../shared/api/api";

// export async function getCourses() {
//   const res = await api.get("/student/courses"); // افتراضي، اتأكدي من الباك
//   return res.data;
// }

import api from "../../../shared/api/api";
import { USE_MOCK, coursesMock } from "../../../mock/mockApi";

export async function getCourses() {
  if (USE_MOCK) return coursesMock();
  const res = await api.get("/student/courses");
  return res.data;
}