import api from "../../../shared/api/api";
import {
  USE_MOCK,
  advisorStudentMock,
  advisorStudentOverviewMock,
  advisorStudentRegistrationMock,
  advisorStudentStudyPlanMock,
  advisorStudentTranscriptMock,
  advisorStudentsMock,
  closeImprovementPlanMock,
  improvementPlanMock,
  saveImprovementPlanMock,
  updateClosedPlanMock,
} from "../../../mock/mockApi";

/* ---------- طلاب المرشد ---------- */
// كل المسارات افتراضية، اتأكدي منها من الباك

// params: { q, program, level, standing, page, pageSize }
// الرد: { items, total, assignedTotal, page, pageSize, filters: { programs, levels, standings } }
export async function getAdvisorStudents(params) {
  if (USE_MOCK) return advisorStudentsMock(params);
  const res = await api.get("/advisor/students", { params });
  return res.data;
}

export async function getAdvisorStudent(id) {
  if (USE_MOCK) return advisorStudentMock(id);
  const res = await api.get(`/advisor/students/${id}`);
  return res.data;
}

export async function getAdvisorStudentOverview(id) {
  if (USE_MOCK) return advisorStudentOverviewMock(id);
  const res = await api.get(`/advisor/students/${id}/overview`);
  return res.data;
}

export async function getAdvisorStudentTranscript(id) {
  if (USE_MOCK) return advisorStudentTranscriptMock(id);
  const res = await api.get(`/advisor/students/${id}/transcript`);
  return res.data;
}

export async function getAdvisorStudentStudyPlan(id) {
  if (USE_MOCK) return advisorStudentStudyPlanMock(id);
  const res = await api.get(`/advisor/students/${id}/study-plan`);
  return res.data;
}

export async function getAdvisorStudentRegistration(id) {
  if (USE_MOCK) return advisorStudentRegistrationMock(id);
  const res = await api.get(`/advisor/students/${id}/registration`);
  return res.data;
}

/* ---------- خطة التحسين ---------- */
// الرد: { warning, plan, suggestions, risks, warnings, ... } (الشكل في data/advisorStudentsDemo.js)
export async function getImprovementPlan(id) {
  if (USE_MOCK) return improvementPlanMock(id);
  const res = await api.get(`/advisor/students/${id}/improvement-plan`);
  return res.data;
}

// body: { goal, startDate, reviewDate, justification, items: [...] }
export async function saveImprovementPlan(id, body) {
  if (USE_MOCK) return saveImprovementPlanMock(id, body);
  const res = await api.put(`/advisor/students/${id}/improvement-plan`, body);
  return res.data;
}

// تعديل خطة سابقة (مغلقة). body: { goal, startDate, reviewDate, outcome, note }
export async function updateClosedImprovementPlan(id, planId, body) {
  if (USE_MOCK) return updateClosedPlanMock(id, planId, body);
  const res = await api.put(`/advisor/students/${id}/improvement-plans/${planId}`, body);
  return res.data;
}

// outcome: "completed" | "cancelled"
export async function closeImprovementPlan(id, { outcome, note }) {
  if (USE_MOCK) return closeImprovementPlanMock(id, { outcome, note });
  const res = await api.post(`/advisor/students/${id}/improvement-plan/close`, { outcome, note });
  return res.data;
}
