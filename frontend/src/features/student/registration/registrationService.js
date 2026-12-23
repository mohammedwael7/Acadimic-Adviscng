import { api } from "../../../shared/api/client";

const data = (response) => response.data;
const path = (request) => `/registration-requests/${request.requestId}`;

export const getCurrentPeriod = () => api.get("/registration-periods/current").then(data);
export const getRequest = (requestId) => api.get(`/registration-requests/${requestId}`).then(data);
/** Creates a draft, or answers the open one. */
export const openDraft = (periodId) => api.post("/registration-requests", { periodId }).then(data);
export const saveItems = (request, courseIds) =>
  api.put(`${path(request)}/items`, { courseIds, rowVersion: request.rowVersion }).then(data);
export const addSuggestedPlan = (request, recommendationSetId) =>
  api
    .post(`${path(request)}/items/from-recommendation`, {
      recommendationSetId,
      rowVersion: request.rowVersion,
    })
    .then(data);
export const confirmRequest = (request) =>
  api.post(`${path(request)}/confirm`, { rowVersion: request.rowVersion }).then(data);
export const cancelRequest = (request) =>
  api.post(`${path(request)}/cancel`, { rowVersion: request.rowVersion });
