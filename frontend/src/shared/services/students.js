import { api } from "../api/client";
import { toAdvisor, toDashboard, toProfile, toProgress, toStudyPlan, toTranscript } from "./studentAnswers";

const get = (path, params) => api.get(path, { params }).then((r) => r.data);

// `id` is "me" for the student, and a student id for the advisor.
export const getDashboard = (id = "me") => get(`/students/${id}/dashboard`).then(toDashboard);
export const getProfile = (id = "me") => get(`/students/${id}/profile`).then(toProfile);
export const getProgress = (id = "me") => get(`/students/${id}/progress`).then(toProgress);
export const getTranscript = (id = "me") => get(`/students/${id}/transcript`).then(toTranscript);
export const getStudyPlan = (id = "me") => get(`/students/${id}/study-plan`).then(toStudyPlan);
export const getMyAdvisor = () => get("/students/me/advisor").then(toAdvisor);
export const getEnrollments = (id = "me") => get(`/students/${id}/enrollments`);
export const getSuggestedPlan = (id = "me") => get(`/students/${id}/recommendations/system`);
export const getEligibleCourses = (id = "me") => get(`/students/${id}/eligible-courses`).then((r) => r.items);

/** Answers the phone number and the alternate email as they were saved. */
export const updateContact = ({ phoneNumber, alternateEmail }) =>
  api.put("/students/me/contact", { phoneNumber, alternateEmail }).then((r) => r.data);

export const searchCourses = (search) => get("/courses", { search, pageSize: 50 }).then((r) => r.items);
export const getCourse = (id) => get(`/courses/${id}`);
