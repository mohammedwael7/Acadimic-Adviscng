/**
 * Turns the answers of the API into the names the student's pages read. Only names change here: every academic number
 * and state is the server's, and what is not published stays null.
 */

/** The API says "شعبة الرياضيات", and the pages write the word themselves. */
const divisionName = (division) => division?.nameAr.replace(/^شعبة\s+/, "") ?? null;
const nameOf = (item) => item?.nameAr ?? null;
const STATUS = { Registered: "InProgress" };
const statusOf = (status) => STATUS[status] ?? status;

const courseOf = (c) => ({
  courseId: c.courseId,
  code: c.courseCode,
  name: c.titleAr,
  credits: c.creditHours,
});

export const toProgress = (p) => ({
  totalRequired: p.totalRequired,
  totalEarned: p.totalEarned,
  percent: p.percent,
  categories: p.categories.map(({ code, nameAr, required, earned }) => ({
    code,
    name: nameAr,
    required,
    earned,
  })),
  // Null: the server cannot tell yet.
  trainingCompleted: p.trainingCompleted,
  eligibleToGraduate: p.eligibleToGraduate,
});

export const toProfile = (p) => ({
  studentId: p.studentId,
  studentNumber: p.studentNumber,
  nationalId: p.nationalId,
  fullName: p.fullNameAr,
  universityEmail: p.email,
  alternateEmail: p.alternateEmail,
  phoneNumber: p.phoneNumber,
  division: divisionName(p.division),
  program: nameOf(p.program),
  department: nameOf(p.department),
  level: p.academicLevel,
  advisorName: p.advisor?.fullNameAr ?? null,
  cgpa: p.cumulativeGpa,
  standing: p.standing?.code ?? null,
  earnedCredits: p.progress.totalEarned,
  totalCredits: p.progress.totalRequired,
});

const toRegistration = (r) =>
  r && {
    state: r.state,
    isOpen: r.state !== "Closed",
    type: r.periodType,
    semester: r.semester,
    closesAt: r.closesAt,
    maxCredits: r.maxCredits,
    credits: r.totalCredits,
    courses: r.courses.map((c) => ({ ...courseOf(c), isRegistered: c.isRegistered })),
  };

export const toDashboard = (d) => ({
  fullName: d.fullNameAr,
  level: d.academicLevel,
  programName: nameOf(d.program),
  divisionName: divisionName(d.division),
  cgpa: d.cumulativeGpa,
  standing: d.standing?.code ?? null,
  progress: toProgress(d.progress),
  registration: toRegistration(d.registration),
  nextMeeting: d.nextMeeting,
  lastSemester: d.lastResults && {
    ...d.lastResults.semester,
    gpa: d.lastResults.semesterGpa,
    earnedCredits: d.lastResults.earnedCredits,
  },
});

export const toTranscript = (t) => ({
  summary: { cgpa: t.cumulativeGpa, earnedCredits: t.earnedCredits },
  terms: t.semesters.map((s) => ({
    semesterId: s.semesterId,
    academicYear: s.academicYear,
    term: s.term,
    isPublished: s.resultsPublished,
    gpa: s.semesterGpa,
    cgpa: s.cumulativeGpa,
    registeredCredits: s.registeredCredits,
    earnedCredits: s.earnedCredits,
    courses: s.courses.map((c) => ({
      ...courseOf(c),
      isExempted: c.isExempted,
      percent: c.percentage,
      points: c.gradePoints,
      grade: c.gradeName,
      status: statusOf(c.status),
    })),
  })),
});

/** Every group is needed, and one course of a group is enough. */
const prerequisitesOf = (c) => [
  ...c.prerequisites.map((group) => group.oneOf.map((one) => one.courseCode).join(" أو ")),
  ...(c.unknownPrerequisites ? [c.unknownPrerequisites] : []),
];

const TERM = { 1: "First", 2: "Second" };

/** One list of terms out of the division plan and the program plan. Courses of any level come last. */
export function toStudyPlan({ plans }) {
  const current = plans.find((p) => p.isCurrent) ?? null;
  const terms = new Map();
  for (const plan of plans) {
    const groups = new Map(plan.electiveGroups.map((g) => [g.electiveGroupId, g]));
    for (const c of plan.courses) {
      const key = `${c.level ?? 9}-${c.term ?? 9}`;
      if (!terms.has(key))
        terms.set(key, { level: c.level, term: TERM[c.term] ?? null, credits: 0, choices: [], courses: [] });
      const term = terms.get(key);
      term.courses.push({
        ...courseOf(c),
        prerequisites: prerequisitesOf(c),
        isElective: !c.isRequired,
        status: statusOf(c.status),
      });
      // The hours of a group count once, however many courses it offers.
      const group = groups.get(c.electiveGroupId);
      if (c.isRequired) term.credits += c.creditHours;
      else if (group) {
        term.credits += group.requiredCredits;
        term.choices.push({
          name: group.nameAr,
          credits: group.requiredCredits,
          courses: group.requiredCourses,
        });
        groups.delete(c.electiveGroupId);
      }
    }
  }
  return {
    programName: nameOf(current?.program),
    divisionName: divisionName(plans.find((p) => p.division)?.division),
    totalCredits: plans.reduce((sum, p) => sum + p.totalCredits, 0),
    terms: [...terms].sort(([a], [b]) => a.localeCompare(b)).map(([, term]) => term),
  };
}

export const toAdvisor = (a) => ({
  fullName: a.fullNameAr,
  academicTitle: a.academicTitle,
  department: nameOf(a.department),
  email: a.email,
  officeHours: a.officeHours,
  officeLocation: a.officeLocation,
});
