
// import api from "./api";

// export async function login({ nationalId, studentCode }) {
//   const res = await api.post("/auth/login", { nationalId, studentCode });
//   return res.data; 
// }

import api from "./api";
import { USE_MOCK, loginMock } from "./mockApi";

export async function login({ nationalId, studentCode }) {
  if (USE_MOCK) return loginMock({ nationalId, studentCode });
  const res = await api.post("/auth/login", { nationalId, studentCode });
  return res.data;
}