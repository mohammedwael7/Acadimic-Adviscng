// import api from "../../../shared/api/api";

// export async function getNotifications() {
//   const res = await api.get("/student/notifications"); // افتراضي
//   return res.data;
// }

// export async function markAllRead() {
//   const res = await api.put("/student/notifications/read-all");
//   return res.data;
// }

import api from "../../../shared/api/api";
import { USE_MOCK, notificationsMock, markAllReadMock } from "../../../mock/mockApi";

export async function getNotifications() {
  if (USE_MOCK) return notificationsMock();
  const res = await api.get("/student/notifications");
  return res.data;
}

export async function markAllRead() {
  if (USE_MOCK) return markAllReadMock();
  const res = await api.put("/student/notifications/read-all");
  return res.data;
}