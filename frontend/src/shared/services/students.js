import { api } from "../api/client";

const get = (path, params) => api.get(path, { params }).then((r) => r.data);

// `id` is "me" for the student, and a student id for the advisor.
export const getDashboard = () => get("/students/me/dashboard");
export const getProfile = (id = "me") => get(`/students/${id}/profile`);
export const getProgress = (id = "me") => get(`/students/${id}/progress`);
export const getTranscript = (id = "me") => get(`/students/${id}/transcript`);
export const getStudyPlan = (id = "me") => get(`/students/${id}/study-plan`);
export const getMyAdvisor = () => get("/students/me/advisor");
export const getEnrollments = (id = "me") => get(`/students/${id}/enrollments`);
export const getSuggestedPlan = (id = "me") => get(`/students/${id}/recommendations/system`);
export const getEligibleCourses = (id = "me") => get(`/students/${id}/eligible-courses`).then((r) => r.items);

/** Proposed path: the contract has no way to change the contact details yet. */
export const updateContact = (contact) => api.put("/students/me/contact", contact);

export const searchCourses = (search) => get("/courses", { search, pageSize: 50 }).then((r) => r.items);
export const getCourse = (id) => get(`/courses/${id}`);
