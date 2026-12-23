import { api } from "../../shared/api/client";

const data = (response) => response.data;

export const getAdvisorDashboard = () => api.get("/advisor/dashboard").then(data);
export const getAdvisorStudents = (filters) => api.get("/advisor/students", { params: filters }).then(data);

/** Proposed paths: the contract has no profile of the advisor yet. */
export const getAdvisorProfile = () => api.get("/advisor/profile").then(data);
export const saveAdvisorProfile = ({ phoneNumber }) =>
  api.put("/advisor/profile", { phoneNumber }).then(data);
