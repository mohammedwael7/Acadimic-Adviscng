import api from "../../../shared/api/api";
import {
  USE_MOCK,
  acceptMeetingMock,
  addMeetingNoteMock,
  advisorMeetingMock,
  advisorMeetingsMock,
  proposeMeetingMock,
  rejectMeetingMock,
  scheduleMeetingMock,
} from "../../../mock/mockApi";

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
