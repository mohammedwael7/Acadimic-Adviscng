import api from "./api";
import { USE_MOCK, advisorNotificationsMock, advisorMarkAllReadMock } from "./mockApi";

export async function getAdvisorNotifications() {
  if (USE_MOCK) return advisorNotificationsMock();
  const res = await api.get("/advisor/notifications"); // افتراضي، اتأكدي من الباك
  return res.data;
}

export async function markAdvisorNotificationsRead() {
  if (USE_MOCK) return advisorMarkAllReadMock();
  const res = await api.put("/advisor/notifications/read-all");
  return res.data;
}