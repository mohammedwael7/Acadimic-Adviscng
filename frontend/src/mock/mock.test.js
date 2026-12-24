import { beforeEach, describe, expect, test } from "vitest";
import { api } from "../shared/api/client";
import * as session from "../shared/api/session";
import { AHMED_RESULTS, PLAN, course, transcript } from "./catalog";
import answers from "../test/apiAnswers.json";
import { DEMO, reset } from "./db";

const get = async (url) => (await api.get(url)).data;
const post = async (url, body = {}) => (await api.post(url, body)).data;
const put = async (url, body = {}) => (await api.put(url, body)).data;

async function signIn({ nationalId, studentCode, email, password }) {
  const path = email ? "/auth/staff/login" : "/auth/student/login";
  const { data } = await api.post(path, { nationalId, studentCode, email, password }, { anonymous: true });
  session.save(data);
  return data;
}

beforeEach(reset);

describe("demo data", () => {
  test("the results add up to the numbers of the design", () => {
    const { summary, terms } = transcript(AHMED_RESULTS);
    expect(summary).toEqual({ cgpa: 2.87, earnedCredits: 68, gpaCredits: 71, qualityPoints: 203.8 });
    expect(terms.map((t) => t.semester.points)).toEqual([57.3, 54.4, 47.7, 44.4]);
    expect(terms.at(-1).semester).toMatchObject({ gpa: 2.96, earnedCredits: 15, grade: "جيد جدًا" });
  });

  test("the plan holds the 146 hours of Article 9", () => {
    const hours = PLAN.flatMap((t) => t.codes).map((c) =>
      c === "-" ? 3 : course(c.replace("*", "")).credits,
    );
    expect(hours.reduce((a, b) => a + b)).toBe(146);
  });
});

describe("auth", () => {
  test("a student signs in with the national id and the code, and gets the T05 session", async () => {
    const data = await signIn(DEMO.student);
    expect(data).toMatchObject({
      expiresInSeconds: 900,
      user: { role: "Student", mustChangePassword: false },
    });
    expect(data.refreshToken).toBeTruthy();
  });

  test("refuses wrong details without saying which one is wrong", async () => {
    await expect(signIn({ ...DEMO.student, studentCode: "x" })).rejects.toMatchObject({
      status: 401,
      code: "LOGIN_FAILED",
    });
    await expect(signIn({ ...DEMO.advisor, password: "x" })).rejects.toMatchObject({
      status: 401,
      code: "LOGIN_FAILED",
    });
  });

  test("nothing private answers without a token, and a student cannot read somebody else", async () => {
    await expect(get("/students/me/profile")).rejects.toMatchObject({ status: 401 });
    await signIn(DEMO.student);
    await expect(get("/students/2/profile")).rejects.toMatchObject({ status: 404 });
    await expect(get("/advisor/dashboard")).rejects.toMatchObject({ status: 403 });
  });
});

describe("the student's file has the shape of the real API", () => {
  /** The names of the fields, at every depth that both answers fill. */
  function compare(mine, real, path = "") {
    if (mine === null || real === null || typeof real !== "object") return;
    if (Array.isArray(real)) {
      if (mine.length && real.length) compare(mine[0], real[0], `${path}[]`);
      return;
    }
    expect({ path, fields: Object.keys(mine).sort() }).toEqual({ path, fields: Object.keys(real).sort() });
    for (const key of Object.keys(real)) compare(mine[key], real[key], `${path}.${key}`);
  }

  test.each([
    ["profile", "profile"],
    ["progress", "progress"],
    ["transcript", "transcript"],
    ["study-plan", "studyPlan"],
    ["advisor", "advisor"],
    ["dashboard", "newStudentDashboard"],
    ["dashboard", "dashboard"],
  ])("%s, like %s", async (path, name) => {
    await signIn(DEMO.student);
    compare(await get(`/students/me/${path}`), answers[name]);
  });
});

describe("registration", () => {
  const draft = () => post("/registration-requests", { periodId: 1 });
  const ids = (...codes) => codes.map((c) => course(c).courseId);

  test("adds the whole suggested plan and does not register before confirm", async () => {
    await signIn(DEMO.student);
    const { requestId, rowVersion } = await draft();
    const set = await get("/students/me/recommendations/system");
    const answer = await post(`/registration-requests/${requestId}/items/from-recommendation`, {
      recommendationSetId: set.recommendationSetId,
      rowVersion,
    });
    expect(answer).toMatchObject({ status: "Draft", totalCredits: 18, validation: { canConfirm: true } });
    expect((await get("/students/me/enrollments")).items).toEqual([]);

    await post(`/registration-requests/${requestId}/confirm`, { rowVersion: answer.rowVersion });
    expect((await get("/students/me/enrollments")).items).toHaveLength(6);
  });

  test("refuses an old rowVersion", async () => {
    await signIn(DEMO.student);
    const { requestId, rowVersion } = await draft();
    await put(`/registration-requests/${requestId}/items`, { courseIds: ids("ر361"), rowVersion });
    await expect(
      put(`/registration-requests/${requestId}/items`, { courseIds: [], rowVersion }),
    ).rejects.toMatchObject({ status: 409 });
  });

  test("refuses a course without its prerequisite, and a load under the minimum", async () => {
    await signIn(DEMO.student);
    const { requestId, rowVersion } = await draft();
    const path = `/registration-requests/${requestId}`;
    await expect(put(`${path}/items`, { courseIds: ids("ر242"), rowVersion })).rejects.toMatchObject({
      status: 422,
      rules: [{ ruleCode: "PREREQ" }],
    });
    const saved = await put(`${path}/items`, { courseIds: ids("ر361"), rowVersion });
    expect(saved.validation.canConfirm).toBe(false);
    await expect(post(`${path}/confirm`, { rowVersion: saved.rowVersion })).rejects.toMatchObject({
      status: 422,
      rules: [{ ruleCode: "CREDIT_MIN" }],
    });
  });
});

describe("streaming", () => {
  test("saves every possible choice in order, and refuses a short list, repeats and other divisions", async () => {
    await signIn(DEMO.levelOne);
    const order = [3, 1, 2, 4, 5, 6, 7, 8, 9, 10];
    const saved = await put("/streaming/me/choices", { programIds: order });
    expect(saved.choices.map((c) => c.programId)).toEqual(order);
    expect(saved.choices[0].rank).toBe(1);
    for (const programIds of [
      [3, 1],
      [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11],
      [1, 1, 2, 3, 4, 5, 6, 7, 8, 9],
      [21],
    ]) {
      await expect(put("/streaming/me/choices", { programIds })).rejects.toMatchObject({ status: 422 });
    }
  });
});

describe("advisor", () => {
  test("sets the meeting time or rejects with a reason", async () => {
    await signIn(DEMO.advisor);
    const pending = (await get("/meetings")).items.filter((m) => m.status === "Requested");
    const [a, b] = pending;
    await expect(post(`/meetings/${a.meetingId}/cancel`, { rowVersion: a.rowVersion })).rejects.toMatchObject(
      { status: 400 },
    );
    expect(
      await post(`/meetings/${a.meetingId}/cancel`, { reason: "تعارض", rowVersion: a.rowVersion }),
    ).toMatchObject({
      status: "Cancelled",
      cancelReason: "تعارض",
    });
    expect(
      await put(`/meetings/${b.meetingId}/schedule`, {
        scheduledAt: "2026-09-18T08:15:00Z",
        location: "المكتب",
        rowVersion: b.rowVersion,
      }),
    ).toMatchObject({ status: "Scheduled", location: "المكتب" });
  });

  test("a plan reaches the student only after the advisor saves it", async () => {
    await signIn(DEMO.lowGpa);
    expect((await get("/improvement-plans?studentId=me")).items).toEqual([]);
    await signIn(DEMO.advisor);
    const { items, suggestions } = await get("/improvement-plans?studentId=2");
    expect(items).toEqual([]);
    await post("/improvement-plans", {
      studentId: 2,
      warningId: 1,
      goals: "هدف",
      rationale: "سبب",
      startDate: "2026-09-19",
      targetDate: "2027-01-14",
      items: suggestions,
    });
    await signIn(DEMO.lowGpa);
    expect((await get("/improvement-plans?studentId=me")).items[0]).toMatchObject({
      status: "Active",
      goals: "هدف",
    });
  });

  test("the streaming notice reaches the student once", async () => {
    await signIn(DEMO.advisor);
    const [one] = (await get("/advisor/streaming-cases")).items;
    await post(`/advisor/streaming-cases/${one.studentId}/notify`);
    await post(`/advisor/streaming-cases/${one.studentId}/notify`);
    await signIn(DEMO.levelOne);
    const mine = (await get("/notifications")).items.filter((n) => n.category === "Streaming");
    expect(mine).toHaveLength(1);
  });
});
