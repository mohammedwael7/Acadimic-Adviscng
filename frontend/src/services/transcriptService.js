import api from "./api";
import { USE_MOCK, transcriptMock } from "./mockApi";

export async function getTranscript() {
  if (USE_MOCK) return transcriptMock();
  const res = await api.get("/student/transcript"); // افتراضي، اتأكدي من الباك
  return res.data;
}