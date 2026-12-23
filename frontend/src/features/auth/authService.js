
// import api from "../../shared/api/api";

// export async function login({ nationalId, studentCode }) {
//   const res = await api.post("/auth/login", { nationalId, studentCode });
//   return res.data; 
// }

import api from "../../shared/api/api";
import { USE_MOCK, loginMock } from "../../mock/mockApi";

export async function login({ nationalId, studentCode }) {
  if (USE_MOCK) return loginMock({ nationalId, studentCode });
  const res = await api.post("/auth/login", { nationalId, studentCode });
  return res.data;
}