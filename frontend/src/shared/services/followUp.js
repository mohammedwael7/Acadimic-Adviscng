import { api } from "../api/client";

const data = (response) => response.data;
const items = (response) => response.data.items;
const of = (studentId) => ({ params: { studentId } });

export const getRisks = (studentId = "me") => api.get("/risks", of(studentId)).then(items);
export const getWarnings = (studentId = "me") => api.get("/warnings", of(studentId)).then(items);

/** `suggestions` comes only to the advisor: what the system proposes, before a plan is written. */
export const getImprovementPlans = (studentId = "me") =>
  api.get("/improvement-plans", of(studentId)).then(data);
export const activePlan = (plans) => plans?.items.find((p) => p.status === "Active") ?? null;
export const createPlan = (plan) => api.post("/improvement-plans", plan).then(data);
export const updatePlan = (planId, plan) => api.put(`/improvement-plans/${planId}`, plan).then(data);
export const closePlan = (plan, status, outcomeNote) =>
  api
    .post(`/improvement-plans/${plan.planId}/close`, { status, outcomeNote, rowVersion: plan.rowVersion })
    .then(data);

/** Proposed path: the contract cannot change a closed plan yet. Corrects its result and note only. */
export const updatePlanOutcome = (plan, status, outcomeNote) =>
  api
    .put(`/improvement-plans/${plan.planId}/outcome`, { status, outcomeNote, rowVersion: plan.rowVersion })
    .then(data);

const change = (meeting, action, body, method = "put") =>
  api[method](`/meetings/${meeting.meetingId}/${action}`, { ...body, rowVersion: meeting.rowVersion }).then(
    data,
  );

export const getMeetings = () => api.get("/meetings").then(items);
export const getMeeting = (id) => api.get(`/meetings/${id}`).then(data);
export const requestMeeting = ({ topic, studentNote }) =>
  api.post("/meetings", { topic, studentNote }).then(data);
export const arrangeMeeting = (meeting) => api.post("/meetings", meeting).then(data);
export const scheduleMeeting = (meeting, { scheduledAt, location }) =>
  change(meeting, "schedule", { scheduledAt, location });
export const completeMeeting = (meeting) => change(meeting, "complete");
export const markNoShow = (meeting) => change(meeting, "no-show");
export const cancelMeeting = (meeting, reason) => change(meeting, "cancel", { reason }, "post");

export const getNotes = (studentId) => api.get("/notes", of(studentId)).then(items);
export const addNote = ({ studentId, meetingId, text }) =>
  api.post("/notes", { studentId, meetingId, text }).then(data);
