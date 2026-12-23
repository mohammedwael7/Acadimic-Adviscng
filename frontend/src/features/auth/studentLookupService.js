
// import api from "../../shared/api/api";

// export async function getStudentByNationalId(nationalId) {
//   const res = await api.post("/students/get-code", { nationalId });
//   return res.data; 
// }


import api from "../../shared/api/api";
import { USE_MOCK, studentLookupMock } from "../../mock/mockApi";

export async function getStudentByNationalId(nationalId) {
  if (USE_MOCK) return studentLookupMock(nationalId);
  const res = await api.post("/students/get-code", { nationalId });
  return res.data;
}