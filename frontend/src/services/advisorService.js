import api from "./api";
import {
  USE_MOCK,
  advisorDashboardMock,
  advisorMeetingsMock,
  advisorMeetingMock,
  acceptMeetingMock,
  rejectMeetingMock,
  proposeMeetingMock,
  addMeetingNoteMock,
  scheduleMeetingMock,
  advisorStudentsMock,
  advisorStudentMock,
  advisorStudentOverviewMock,
  advisorStudentTranscriptMock,
  advisorStudentStudyPlanMock,
  advisorStudentRegistrationMock,
  improvementPlanMock,
  saveImprovementPlanMock,
  closeImprovementPlanMock,
  updateClosedPlanMock,
} from "./mockApi";

export async function getAdvisorDashboard() {
  if (USE_MOCK) return advisorDashboardMock();
  const res = await api.get("/advisor/dashboard"); // افتراضي، اتأكدي من الباك
  return res.data;
}

export async function getAdvisorMeetings() {
  if (USE_MOCK) return advisorMeetingsMock();
  const res = await api.get("/advisor/meetings");
  return res.data;
}

export async function getAdvisorMeeting(id) {
  if (USE_MOCK) return advisorMeetingMock(id);
  const res = await api.get(`/advisor/meetings/${id}`);
  return res.data;
}

export async function acceptMeeting(id) {
  if (USE_MOCK) return acceptMeetingMock(id);
  const res = await api.post(`/advisor/meetings/${id}/accept`);
  return res.data;
}

export async function rejectMeeting(id) {
  if (USE_MOCK) return rejectMeetingMock(id);
  const res = await api.post(`/advisor/meetings/${id}/reject`);
  return res.data;
}

export async function proposeMeeting(id, date) {
  if (USE_MOCK) return proposeMeetingMock(id, date);
  const res = await api.post(`/advisor/meetings/${id}/propose`, { date });
  return res.data;
}

export async function addMeetingNote(id, text) {
  if (USE_MOCK) return addMeetingNoteMock(id, text);
  const res = await api.post(`/advisor/meetings/${id}/notes`, { text });
  return res.data;
}

export async function scheduleMeeting(payload) {
  if (USE_MOCK) return scheduleMeetingMock(payload);
  const res = await api.post("/advisor/meetings", payload);
  return res.data;
}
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
