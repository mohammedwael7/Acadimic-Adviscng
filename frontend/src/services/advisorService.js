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
  advisorStudentMock,
  advisorStudentTranscriptMock,
  advisorStudentStudyPlanMock,
  advisorStudentRegistrationMock,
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
/* ---------- ملف الطالب عند المرشد ---------- */
// كل المسارات افتراضية، اتأكدي منها من الباك

export async function getAdvisorStudent(id) {
  if (USE_MOCK) return advisorStudentMock(id);
  const res = await api.get(`/advisor/students/${id}`);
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
