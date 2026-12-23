import { api } from "../api/client";

const data = (response) => response.data;

export const getNotifications = () => api.get("/notifications").then(data);
export const markRead = (id) => api.post(`/notifications/${id}/mark-read`);
export const markAllRead = () => api.post("/notifications/mark-all-read");
export const getPreferences = () => api.get("/notifications/preferences").then(data);
export const savePreferences = ({ emailEnabled }) =>
  api.put("/notifications/preferences", { emailEnabled }).then(data);
