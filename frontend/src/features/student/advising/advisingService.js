import api from "../../../shared/api/api";
import { USE_MOCK, studentAdvisingMock, requestMeetingMock } from "../../../mock/mockApi";

// الرد: { advisor: { name, role, email, officeHours, office }, upcoming: [...], past: [...], notes: [...] }
export async function getStudentAdvising() {
  if (USE_MOCK) return studentAdvisingMock();
  const res = await api.get("/students/me/advising"); // افتراضي
  return res.data;
}

// body: { reason, date, time, mode, notes }
export async function requestMeeting(body) {
  if (USE_MOCK) return requestMeetingMock(body);
  const res = await api.post("/meetings", body);
  return res.data;
}
