// import api from "../../../shared/api/api";

// export async function getRegistration(page = 1) {
//   const res = await api.get("/student/registration", { params: { page } });
//   return res.data;
// }
// export async function addCourse(courseId) {
//   const res = await api.post("/student/registration/courses", { courseId });
//   return res.data;
// }
// export async function removeCourse(courseId) {
//   const res = await api.delete(`/student/registration/courses/${courseId}`);
//   return res.data;
// }
// export async function addFullPlan() {
//   const res = await api.post("/student/registration/add-plan");
//   return res.data;
// }
// export async function submitRegistration() {
//   const res = await api.post("/student/registration/submit");
//   return res.data;
// }

import api from "../../../shared/api/api";
import {
  USE_MOCK, registrationMock, addCourseMock, removeCourseMock,
  addFullPlanMock, submitRegistrationMock,
} from "../../../mock/mockApi";

export async function getRegistration(page = 1) {
 if (USE_MOCK) return registrationMock(page);
  const res = await api.get("/student/registration", { params: { page } });
  return res.data;
}
export async function addCourse(courseId) {
  if (USE_MOCK) return addCourseMock(courseId);
  const res = await api.post("/student/registration/courses", { courseId });
  return res.data;
}
export async function removeCourse(courseId) {
  if (USE_MOCK) return removeCourseMock(courseId);
  const res = await api.delete(`/student/registration/courses/${courseId}`);
  return res.data;
}
export async function addFullPlan() {
  if (USE_MOCK) return addFullPlanMock();
  const res = await api.post("/student/registration/add-plan");
  return res.data;
}
export async function submitRegistration() {
  if (USE_MOCK) return submitRegistrationMock();
  const res = await api.post("/student/registration/submit");
  return res.data;
}