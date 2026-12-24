import { PLAN, course, courseById } from "./catalog";
import { progressOf } from "./academics";

/** The student's file in the exact shape of the backend. `mock.test.js` compares it with recorded answers. */

const named = (id, code, nameAr) => ({ id, code, nameAr, nameEn: null });
const divisionOf = (s) => named(1, "MATH", `شعبة ${s.division}`);
const programOf = (s) => s.program && named(9, "س", s.program);
const semesterOf = ({ semesterId, academicYear, term }) => ({ semesterId, academicYear, term });
const courseOf = (c) => ({
  courseId: c.courseId,
  courseCode: c.code,
  titleAr: c.name,
  titleEn: null,
  creditHours: c.credits,
});

function standingOf(s) {
  if (s.cgpa === null) return null;
  return s.warnings.some((w) => w.status === "Active")
    ? { code: "Warning", nameAr: "إنذار أول", nameEn: "First warning" }
    : { code: "Good", nameAr: "منتظم", nameEn: "Good standing" };
}

export const advisorAnswer = (a) => ({
  advisorId: 1,
  fullNameAr: a.fullName,
  fullNameEn: null,
  academicTitle: null,
  email: a.email,
  officeHours: a.officeHours ?? null,
  officeLocation: a.officeLocation ?? null,
  department: named(1, "ر", a.department),
});

export const profileAnswer = (s, advisor, isStudent) => {
  const last = s.transcript.terms.at(-1);
  return {
    studentId: s.studentId,
    studentNumber: s.studentNumber,
    // Null for the advisor, because with the code it opens the student's account.
    nationalId: isStudent ? s.nationalId : null,
    fullNameAr: s.fullName,
    fullNameEn: null,
    email: s.universityEmail,
    alternateEmail: s.alternateEmail,
    phoneNumber: s.phoneNumber,
    gender: null,
    nationality: null,
    division: divisionOf(s),
    program: programOf(s),
    department: s.program ? named(1, "ر", s.department) : null,
    academicLevel: s.level,
    status: "Active",
    admissionSemester: semesterOf(semesters(s)[0] ?? s.period.semester),
    graduationDate: null,
    advisor: advisorAnswer(advisor),
    cumulativeGpa: s.cgpa,
    standing: standingOf(s),
    figuresOf: last ? semesterOf(semesters(s).at(-1)) : null,
    earnedCredits: progressOf(s).totalEarned,
    progress: progressOf(s),
  };
};

/** The published semesters, with ids that end at the one before the running semester. */
const semesters = (s) =>
  s.transcript.terms.map((t, i, all) => ({ ...t, semesterId: 3 - (all.length - 1 - i) }));

const LETTER = { ممتاز: "أ", "جيد جدًا": "ب", جيد: "ج", مقبول: "د", راسب: "ر" };
const attempt = (c, result) => ({
  ...courseOf(c),
  attemptNo: 1,
  isExempted: false,
  status: "Registered",
  gradeLetter: null,
  gradeName: null,
  gradePoints: null,
  percentage: null,
  ...result,
});

export function transcriptAnswer(s) {
  const sum = (courses) => courses.reduce((all, c) => all + c.credits, 0);
  const published = semesters(s).map((t) => ({
    ...semesterOf(t),
    resultsPublished: true,
    semesterGpa: t.semester.gpa,
    cumulativeGpa: t.cumulative.gpa,
    standing: standingOf(s),
    registeredCredits: sum(t.courses),
    earnedCredits: t.semester.earnedCredits,
    courses: t.courses.map((c) =>
      attempt(c, {
        status: c.isPassed ? "Passed" : "Failed",
        gradeLetter: LETTER[c.grade],
        gradeName: c.grade,
        gradePoints: Number((c.points / c.credits).toFixed(2)),
        percentage: c.mark,
      }),
    ),
  }));
  const running = (s.enrolled ?? []).map(courseById);
  return {
    cumulativeGpa: s.cgpa,
    standing: standingOf(s),
    earnedCredits: progressOf(s).totalEarned,
    semesters: running.length
      ? [
          ...published,
          {
            ...semesterOf(s.period.semester),
            resultsPublished: false,
            semesterGpa: null,
            cumulativeGpa: null,
            standing: null,
            registeredCredits: sum(running),
            earnedCredits: null,
            courses: running.map((c) => attempt(c)),
          },
        ]
      : published,
  };
}

/** The courses a free elective place offers. */
const FREE_ELECTIVES = ["ر315*", "ر319*"];

export function studyPlanAnswer(s) {
  const results = s.transcript.terms.flatMap((t) => t.courses);
  const passed = new Set(results.filter((c) => c.isPassed).map((c) => c.code));
  const failed = new Set(results.filter((c) => !c.isPassed).map((c) => c.code));
  const enrolled = new Set((s.enrolled ?? []).map((id) => courseById(id).code));
  const statusOf = (code) =>
    passed.has(code)
      ? "Passed"
      : enrolled.has(code)
        ? "Registered"
        : failed.has(code)
          ? "Failed"
          : "Remaining";

  const plan = (id, name, terms, owner, isCurrent) => {
    const electiveGroups = [];
    const courses = terms.flatMap(({ level, term, codes }) =>
      codes
        .flatMap((code) => (code === "-" ? FREE_ELECTIVES : [code]))
        .map((marked) => {
          const c = course(marked.replace("*", ""));
          const isRequired = !marked.endsWith("*");
          const electiveGroupId = isRequired ? null : level * 10 + (term === "First" ? 1 : 2);
          if (electiveGroupId && !electiveGroups.some((g) => g.electiveGroupId === electiveGroupId))
            electiveGroups.push({
              electiveGroupId,
              nameAr: "مقرر اختياري",
              requiredCredits: c.credits,
              requiredCourses: 1,
            });
          return {
            ...courseOf(c),
            category: level === 1 ? (c.code.startsWith("ع") ? "UNIV" : "COLL") : "MAJOR",
            level,
            term: term === "First" ? 1 : 2,
            isRequired,
            electiveGroupId,
            status: statusOf(c.code),
            prerequisites: c.prerequisites.map((code) => {
              const { courseId, courseCode, titleAr } = courseOf(course(code));
              return { oneOf: [{ courseId, courseCode, titleAr }] };
            }),
            unknownPrerequisites: null,
          };
        }),
    );
    const categories = progressOf(s).categories.filter((c) => (c.code === "MAJOR") !== (id === 1));
    return {
      studyPlanId: id,
      name,
      versionNo: 1,
      totalCredits: categories.reduce((all, c) => all + c.required, 0),
      isCurrent,
      division: null,
      program: null,
      ...owner,
      requirements: categories.map(({ code, nameAr, required }) => ({
        category: code,
        nameAr,
        minCredits: required,
      })),
      electiveGroups,
      courses,
    };
  };
  const division = plan(
    1,
    `خطة المستوى الأول - شعبة ${s.division}`,
    PLAN.filter((t) => t.level === 1),
    { division: divisionOf(s) },
    !s.program,
  );
  const program =
    s.program &&
    plan(
      2,
      `برنامج ${s.program}`,
      PLAN.filter((t) => t.level > 1),
      { program: programOf(s) },
      true,
    );
  return { plans: program ? [division, program] : [division] };
}

function registrationAnswer(s, { minCredits, maxCredits }) {
  const isOpen = s.period.state === "Open";
  const enrolled = new Set(s.enrolled ?? []);
  const courses = (s.request?.courseIds ?? [...enrolled]).map((id) => {
    const { courseId, courseCode, titleAr, creditHours } = courseOf(courseById(id));
    return { courseId, courseCode, titleAr, creditHours, isRegistered: enrolled.has(id) };
  });
  const state = !isOpen
    ? "Closed"
    : s.request?.status === "Draft"
      ? "Draft"
      : courses.length
        ? "Registered"
        : "NotStarted";
  return {
    state,
    semester: semesterOf(s.period.semester),
    periodType: isOpen ? s.period.type : null,
    closesAt: isOpen ? s.period.closesAt : null,
    minCredits: isOpen ? minCredits : null,
    maxCredits: isOpen ? maxCredits : null,
    totalCredits: courses.reduce((all, c) => all + c.creditHours, 0),
    courses,
  };
}

export function dashboardAnswer(s, { advisor, meeting, limits }) {
  const last = semesters(s).at(-1);
  return {
    studentId: s.studentId,
    fullNameAr: s.fullName,
    division: divisionOf(s),
    program: programOf(s),
    academicLevel: s.level,
    cumulativeGpa: s.cgpa,
    standing: standingOf(s),
    earnedCredits: progressOf(s).totalEarned,
    progress: progressOf(s),
    lastResults: last
      ? {
          semester: semesterOf(last),
          semesterGpa: last.semester.gpa,
          earnedCredits: last.semester.earnedCredits,
        }
      : null,
    advisor: advisorAnswer(advisor),
    registration: registrationAnswer(s, limits),
    nextMeeting: meeting && {
      meetingId: meeting.meetingId,
      status: meeting.status,
      topic: meeting.topic,
      studentId: s.studentId,
      studentName: s.fullName,
      advisorId: 1,
      advisorName: advisor.fullName,
      requestedByStudent: true,
      riskId: null,
      scheduledAt: meeting.scheduledAt,
      location: meeting.location,
      meetingMode: meeting.mode,
      cancelReason: null,
      completedAt: null,
      createdAt: meeting.requestedAt,
    },
    // The pages read these two from their own endpoints.
    activeRisks: [],
    notifications: null,
  };
}
