import { api } from "../../../shared/api/client";

const data = (response) => response.data;

export const getMyStreaming = () => api.get("/streaming/me").then(data);
/** The order of the ids is the order of the choices. */
export const saveChoices = (programIds) => api.put("/streaming/me/choices", { programIds }).then(data);
export const getStreamingCases = () => api.get("/advisor/streaming-cases").then((r) => r.data.items);
export const notifyStreamingCase = (studentId) => api.post(`/advisor/streaming-cases/${studentId}/notify`);
