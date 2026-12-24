import { describe, expect, test, vi } from "vitest";
import answers from "../../test/apiAnswers.json";
import { api } from "../api/client";
import {
  getDashboard,
  getMyAdvisor,
  getProfile,
  getProgress,
  getStudyPlan,
  getTranscript,
  updateContact,
} from "./students";

/** The answers were recorded from the real API with its demo data, so a page never depends on the mock alone. */
const answerWith = (data) =>
  vi.spyOn(api.defaults, "adapter").mockImplementation(async (config) => ({
    status: 200,
    data,
    headers: {},
    config,
  }));
const copy = (data) => structuredClone(data);

describe("profile", () => {
  test("gives the pages their own names", async () => {
    answerWith(answers.profile);
    expect(await getProfile()).toMatchObject({
      studentId: 3,
      studentNumber: "DEMO-003",
      fullName: "طالب تجريبي 3 (إنذار أول)",
      universityEmail: "student3@demo.example.edu",
      division: "الرياضيات",
      program: null,
      department: null,
      level: 1,
      advisorName: "مرشد تجريبي للرياضيات",
      cgpa: 0.73,
      standing: "Warning",
      earnedCredits: 18,
      totalCredits: 146,
    });
  });

  test("of a new student has no average and no standing", async () => {
    answerWith({ ...answers.newStudentProfile, advisor: null });
    expect(await getProfile()).toMatchObject({ cgpa: null, standing: null, advisorName: null });
  });

  test("names the program after the streaming", async () => {
    const program = { id: 5, code: "س", nameAr: "علوم الحاسب", nameEn: null };
    answerWith({ ...answers.profile, program, department: { ...program, nameAr: "قسم الرياضيات" } });
    expect(await getProfile()).toMatchObject({ program: "علوم الحاسب", department: "قسم الرياضيات" });
  });

  test("saves the contact details and answers what was saved", async () => {
    const adapter = answerWith({ phoneNumber: "01000000001", alternateEmail: null });
    expect(await updateContact({ phoneNumber: " 01000000001", alternateEmail: "" })).toEqual({
      phoneNumber: "01000000001",
      alternateEmail: null,
    });
    expect(adapter.mock.calls[0][0]).toMatchObject({ method: "put", url: "/students/me/contact" });
  });
});

test("the progress names every category as the server does", async () => {
  answerWith({
    ...answers.progress,
    categories: [{ code: "GRADPROJ", nameAr: "مشروع التخرج", required: 2, earned: 0 }],
  });
  expect(await getProgress()).toEqual({
    totalRequired: 146,
    totalEarned: 18,
    percent: 12.33,
    categories: [{ code: "GRADPROJ", name: "مشروع التخرج", required: 2, earned: 0 }],
    trainingCompleted: null,
    eligibleToGraduate: false,
  });
});

describe("dashboard", () => {
  test("shows the published figures and the last results", async () => {
    answerWith(answers.dashboard);
    expect(await getDashboard()).toMatchObject({
      fullName: "طالب تجريبي 3 (إنذار أول)",
      level: 1,
      programName: null,
      divisionName: "الرياضيات",
      cgpa: 0.73,
      standing: "Warning",
      progress: { totalEarned: 18 },
      lastSemester: { academicYear: "2025/2026", term: "Second", gpa: 0.42, earnedCredits: 6 },
      nextMeeting: null,
    });
  });

  test("lists the courses of the semester", async () => {
    answerWith(answers.newStudentDashboard);
    const { registration, lastSemester, standing } = await getDashboard();
    expect(registration).toMatchObject({
      state: "Closed",
      isOpen: false,
      credits: 15,
      semester: { term: "First" },
    });
    expect(registration.courses[0]).toEqual({
      courseId: 1,
      code: "ر 101",
      name: "تفاضل وتكامل (1)",
      credits: 3,
      isRegistered: true,
    });
    expect([lastSemester, standing]).toEqual([null, null]);
  });

  test("works between two semesters, when there is no registration at all", async () => {
    answerWith({ ...answers.dashboard, registration: null });
    expect((await getDashboard()).registration).toBeNull();
  });
});

describe("transcript", () => {
  test("keeps the published results and the figures of each semester", async () => {
    answerWith(answers.transcript);
    const { summary, terms } = await getTranscript();
    expect(summary).toEqual({ cgpa: 0.73, earnedCredits: 18 });
    expect(terms[1]).toMatchObject({
      academicYear: "2025/2026",
      term: "Second",
      isPublished: true,
      gpa: 0.42,
      cgpa: 0.73,
      registeredCredits: 15,
      earnedCredits: 6,
    });
    expect(terms[1].courses[0]).toMatchObject({
      code: "ر 102",
      name: "جبر وهندسة تحليلية",
      credits: 3,
      percent: 40,
      points: 0,
      grade: "راسب",
      status: "Failed",
    });
  });

  test("shows no result before it is published", async () => {
    answerWith(answers.transcript);
    const last = (await getTranscript()).terms.at(-1);
    expect(last).toMatchObject({ isPublished: false, gpa: null, earnedCredits: null });
    expect(last.courses[0]).toMatchObject({ status: "InProgress", grade: null, points: null, percent: null });
  });
});

describe("study plan", () => {
  test("puts the courses in their terms, and the rest apart", async () => {
    answerWith(answers.studyPlan);
    const plan = await getStudyPlan();
    expect(plan).toMatchObject({ programName: null, divisionName: "الرياضيات", totalCredits: 38 });
    expect(plan.terms.map((t) => [t.level, t.term, t.courses.length])).toEqual([
      [1, "First", 2],
      [1, "Second", 1],
      [null, null, 3],
    ]);
    expect(plan.terms[0].courses[0]).toMatchObject({
      code: "ر 101",
      status: "Passed",
      prerequisites: [],
      isElective: false,
    });
  });

  test("counts the hours to choose, not every elective course", async () => {
    answerWith(answers.studyPlan);
    const anyLevel = (await getStudyPlan()).terms.at(-1);
    // ع 1 is required (2 hours), and 4 hours are chosen out of the group.
    expect(anyLevel.credits).toBe(6);
    expect(anyLevel.choices).toEqual([{ name: "متطلبات الجامعة الاختيارية", credits: 4, courses: 2 }]);
  });

  test("joins the program plan to the division plan, and shows every way to a prerequisite", async () => {
    const [division] = copy(answers.studyPlan).plans;
    const program = { id: 9, code: "س", nameAr: "علوم الحاسب", nameEn: null };
    const link = (courseCode) => ({ courseId: 1, courseCode, titleAr: "" });
    const course = {
      ...division.courses[0],
      courseId: 90,
      courseCode: "ر 322",
      level: 3,
      term: 2,
      status: "Registered",
      prerequisites: [{ oneOf: [link("ر 211"), link("ر 212")] }, { oneOf: [link("ر 213")] }],
      unknownPrerequisites: "ر 999",
    };
    answerWith({
      plans: [
        { ...division, isCurrent: false },
        { ...division, division: null, program, totalCredits: 108, electiveGroups: [], courses: [course] },
      ],
    });
    const plan = await getStudyPlan();
    expect(plan).toMatchObject({ programName: "علوم الحاسب", totalCredits: 146 });
    expect(plan.terms.map((t) => t.level)).toEqual([1, 1, 3, null]);
    expect(plan.terms[2].courses[0]).toMatchObject({
      status: "InProgress",
      prerequisites: ["ر 211 أو ر 212", "ر 213", "ر 999"],
    });
  });

  test("of a student without a plan is empty", async () => {
    answerWith({ plans: [] });
    expect(await getStudyPlan()).toMatchObject({ terms: [], programName: null, divisionName: null });
  });
});

test("the advisor card", async () => {
  answerWith(answers.advisor);
  expect(await getMyAdvisor()).toEqual({
    fullName: "مرشد تجريبي للرياضيات",
    academicTitle: "دكتور",
    department: "قسم الرياضيات",
    email: "advisor.math@demo.example.edu",
    officeHours: "الأحد 10-12",
    officeLocation: "مكتب تجريبي 1",
  });
});
