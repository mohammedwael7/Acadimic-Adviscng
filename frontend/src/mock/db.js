import { AHMED_RESULTS, MATH_PROGRAMS, course, transcript } from "./catalog";
import {
  HANA_RESULTS,
  KARIM_RESULTS,
  MAHMOUD_RESULTS,
  MARIAM_RESULTS,
  NADA_RESULTS,
  OMAR_RESULTS,
  SALMA_RESULTS,
  YUSUF_RESULTS,
} from "./results";

/** The demo accounts. Nothing here is a real person. */
export const DEMO = {
  /** Level 3, registration is open. */
  student: { nationalId: "29901011234567", studentCode: "ZAG-2025-00421" },
  /** Level 2, CGPA 0.92, first warning. */
  lowGpa: { nationalId: "30501011234501", studentCode: "ZAG-2025-00502" },
  /** Level 1, chooses programs. */
  levelOne: { nationalId: "30701011234502", studentCode: "ZAG-2026-00503" },
  /** Level 2, the summer registration is open. */
  summer: { nationalId: "30501011234503", studentCode: "ZAG-2025-00504" },
  /** Level 2, the registration period ended. */
  closed: { nationalId: "30501011234504", studentCode: "ZAG-2025-00505" },
  advisor: { email: "advisor.demo@zagazig-university.test", password: "AdvisorDemo123!" },
  /** A temporary password that must be changed first. */
  newAdvisor: { email: "new.advisor@zagazig-university.test", password: "Temp-12345" },
};

/** The mock's clock stands still, so that the demo dates always make sense. */
export const NOW = "2026-09-15T09:00:00Z";

const FALL = { semesterId: 5, term: "First", academicYear: "2026/2027" };
const SUMMER = { semesterId: 4, term: "Summer", academicYear: "2025/2026" };
const NEXT_SUMMER = { semesterId: 7, term: "Summer", academicYear: "2026/2027" };
const LAST = { semesterId: 3, term: "Second", academicYear: "2025/2026" };

const REGULAR = {
  periodId: 1,
  type: "Regular",
  state: "Open",
  semester: FALL,
  opensAt: "2026-09-07T06:00:00Z",
  closesAt: "2026-09-18T20:00:00Z",
  editableUntil: "2026-09-22T20:00:00Z",
};
const SUMMER_PERIOD = {
  periodId: 2,
  type: "Summer",
  state: "Open",
  semester: SUMMER,
  opensAt: "2026-06-28T06:00:00Z",
  closesAt: "2026-07-02T20:00:00Z",
  editableUntil: null,
};

const kind = (code, type, reason) => ({ code, kind: type, reason });
const NEXT = "مقرر الفصل القادم في الخطة";
const SUGGESTED = [
  kind("ر243", "Retake", "لم يتم اجتيازه، وهو متطلب سابق لمقرر نظرية الاحتمالات (1) ر242"),
  kind("ر361", "Mandatory", NEXT),
  kind("ر363", "Mandatory", "مقرر الفصل القادم في الخطة، ومتطلب سابق لمشروع برمجة ويب ر366"),
  kind("ر365", "Mandatory", NEXT),
  kind("ر311", "Mandatory", NEXT),
  kind("ر367", "Mandatory", NEXT),
];
const FAILED = "لم يتم اجتيازه في الفصل الثاني";

/**
 * The CGPA, the earned credits and the failed courses come from the transcript, so that every screen of a student
 * agrees with the others.
 */
function fromTranscript(t) {
  const all = t.terms.flatMap((term) => term.courses);
  const passed = new Set(all.filter((c) => c.isPassed).map((c) => c.code));
  const credits = (keep) =>
    all.filter((c) => c.isPassed && keep(c.code)).reduce((sum, c) => sum + c.credits, 0);
  const levelOf = (code) => Number(code.match(/\d/)?.[0]);
  return {
    cgpa: t.summary.cgpa,
    isAtRisk: t.summary.cgpa !== null && t.summary.cgpa < 1,
    earned: {
      UNIV: credits((code) => code.startsWith("ع")),
      COLL: credits((code) => !code.startsWith("ع") && levelOf(code) === 1),
      MAJOR: credits((code) => !code.startsWith("ع") && levelOf(code) > 1),
    },
    failed: [...new Set(all.filter((c) => !passed.has(c.code)).map((c) => c.code))],
  };
}

const student = (studentId, fullName, demo, more) => ({
  studentId,
  fullName,
  ...demo,
  // The university number is the same string as the student code (StudentNumber in the backend).
  studentNumber: demo.studentCode ?? `ZAG-2025-${String(600 + studentId).padStart(5, "0")}`,
  universityEmail: `student${studentId}@zu.edu.eg`,
  alternateEmail: null,
  phoneNumber: null,
  faculty: "العلوم",
  department: "الرياضيات",
  division: "الرياضيات",
  program: "علوم حاسب",
  level: 2,
  cgpa: 2.5,
  earned: { UNIV: 8, COLL: 30, MAJOR: 0 },
  researchEarned: 0,
  isAtRisk: false,
  transcript: transcript([]),
  period: REGULAR,
  suggested: [],
  failed: [],
  available: ["ر319", "ر242", "ر315"],
  request: null,
  enrolled: null,
  risks: [],
  warnings: [],
  plans: [],
  streaming: null,
  history: [],
  ...more,
  ...(more?.transcript?.terms.length ? fromTranscript(more.transcript) : {}),
});

const listed = (studentId, fullName, nationalId, program, level, results, more = {}) =>
  student(
    studentId,
    fullName,
    { nationalId, studentCode: null },
    { program, level, department: program, transcript: transcript(results), ...more },
  );

const risk = (riskId, type, severity, status, description, measure, suggestedAction) => ({
  riskId,
  type,
  severity,
  status,
  description,
  measure,
  suggestedAction,
});

const item = (itemId, actionType, code, targetSemester, reasonText, more) => ({
  itemId,
  actionType,
  courseId: code ? course(code).courseId : null,
  courseCode: code,
  courseName: code && course(code).name,
  targetCredits: null,
  targetSemester,
  reasonText,
  changeType: "Added",
  ...more,
});
const RETAKE = item(1, "RepeatCourse", "ر243", FALL, "لم يتم اجتيازه، ومتطلب سابق لمقرر ر242");
const MEETING = item(3, "OptionalMeeting", null, FALL, "مناقشة نتائج منتصف الفصل");

const notice = (notificationId, category, title, body, createdAt, isRead = false, more = {}) => ({
  notificationId,
  category,
  title,
  body,
  createdAt,
  isRead,
  ...more,
});

function seed() {
  const ahmed = student(1, "أحمد محمود", DEMO.student, {
    universityEmail: "ahmed43@zu.edu.eg",
    phoneNumber: "01000000043",
    level: 3,
    transcript: transcript(AHMED_RESULTS),
    suggested: SUGGESTED,
    plans: [
      {
        planId: 1,
        studentId: 1,
        status: "Active",
        goals: "اجتياز النظرية الإحصائية دون تأخير باقي الخطة",
        startDate: "2026-09-19",
        targetDate: "2027-01-14",
        advisorName: "د. أسامة شتا",
        rationale: "النظرية الإحصائية متطلب سابق لنظرية الاحتمالات (1)، وتأخيرها يؤخر الخطة.",
        items: [
          RETAKE,
          item(2, "PrioritizePrereq", "ر367", FALL, "متطلب سابق لنظم تشغيل متقدم ر362"),
          MEETING,
        ],
        rowVersion: "1",
      },
    ],
  });
  const mariam = student(2, "مريم حاتم العشري", DEMO.lowGpa, {
    transcript: transcript(MARIAM_RESULTS),
    suggested: SUGGESTED.slice(0, 1),
    risks: [
      risk(
        1,
        "LowCgpa",
        "High",
        "Ongoing",
        "المعدل التراكمي أقل من الحد الأدنى 1.00.",
        "المعدل التراكمي 0.92 من 5.00",
        "التركيز على إعادة المقررات التي لم يتم اجتيازها في حدود 14 ساعة.",
      ),
      risk(
        2,
        "RepeatedFailure",
        "Medium",
        "New",
        "لم يتم اجتياز النظرية الإحصائية ر243 مرتين.",
        "عدد مرات الرسوب: 2",
        "إعادة المقرر في أول فصل يُطرح فيه.",
      ),
      risk(
        3,
        "MissingPrereq",
        "Medium",
        "Ongoing",
        "لا يمكن تسجيل نظرية الاحتمالات (1) ر242 قبل اجتياز ر243.",
        "المقرر المتوقف: ر242",
        "تقديم تسجيل ر243 على باقي المقررات.",
      ),
    ],
    warnings: [{ warningId: 1, number: 1, semester: LAST, cgpaAtWarning: 0.92, status: "Active" }],
    suggestions: [
      RETAKE,
      item(2, "AdjustLoad", null, FALL, "المعدل التراكمي أقل من 1.00 (مادة 14)", { targetCredits: 14 }),
      item(4, "SummerCourse", "ر264", NEXT_SUMMER, "متطلب سابق لشبكات حاسب (2) ر367، إذا طُرح صيفًا"),
    ],
  });
  const omar = student(3, "عمر طارق سالم", DEMO.levelOne, {
    level: 1,
    program: null,
    transcript: transcript(OMAR_RESULTS),
    available: [],
    streaming: {
      state: "Open",
      academicYear: "2026/2027",
      passedCourses: 9,
      passedCredits: 27,
      requiredCourses: 8,
      requiredCredits: 24,
      maxChoices: 10,
      programs: MATH_PROGRAMS,
      choiceIds: [1, 2, 3, 4],
      outcome: null,
      remainingCourses: [],
    },
  });
  const karim = student(4, "كريم وائل أحمد", DEMO.summer, {
    transcript: transcript(KARIM_RESULTS),
    period: SUMMER_PERIOD,
    available: ["ر266", "ر242"],
    suggested: [kind("ر264", "Retake", `${FAILED}، ومتطلب سابق لمقرر ر367`), kind("ر216", "Retake", FAILED)],
  });
  const hana = student(5, "هنا سامح كامل", DEMO.closed, {
    transcript: transcript(HANA_RESULTS),
    program: "فيزياء",
    suggested: SUGGESTED,
    period: { ...REGULAR, state: "Closed" },
  });
  const students = [
    ahmed,
    mariam,
    omar,
    karim,
    hana,
    listed(6, "سلمى عماد فوزي", "30401011234505", "رياضيات", 3, SALMA_RESULTS, {
      warnings: [{ warningId: 2, number: 1, semester: LAST, cgpaAtWarning: 0.93, status: "Active" }],
    }),
    listed(7, "يوسف شريف منصور", "30301011234506", "كيمياء", 4, YUSUF_RESULTS),
    listed(8, "محمود إبراهيم علي", "30401011234507", "رياضيات / علوم حاسب", 3, MAHMOUD_RESULTS),
    listed(9, "ندى حسن محمد", "30301011234508", "رياضيات / إحصاء", 4, NADA_RESULTS),
  ];

  const users = [
    ...students.map((s) => ({
      userId: s.studentId,
      studentId: s.studentId,
      fullName: s.fullName,
      role: "Student",
      mustChangePassword: false,
      login: s,
    })),
    {
      userId: 101,
      fullName: "د. أسامة شتا",
      role: "AcademicAdvisor",
      mustChangePassword: false,
      login: { ...DEMO.advisor },
    },
    {
      userId: 102,
      fullName: "د. مرشد جديد",
      role: "AcademicAdvisor",
      mustChangePassword: true,
      login: { ...DEMO.newAdvisor },
    },
  ];

  const meet = (meetingId, studentId, status, topic, requestedAt, more = {}) => ({
    meetingId,
    studentId,
    status,
    topic,
    requestedAt,
    studentNote: null,
    mode: "InPerson",
    scheduledAt: null,
    location: null,
    cancelReason: null,
    advisorNote: null,
    rowVersion: "1",
    ...more,
  });
  const place = "مكتب الإرشاد · الدور الثاني";

  return {
    students,
    users,
    version: 1,
    advisor: {
      advisorId: 1,
      fullName: "د. أسامة شتا",
      title: "أستاذ مساعد",
      faculty: "العلوم",
      department: "الرياضيات",
      email: "osama@zu.edu.eg",
      phoneNumber: null,
      officeHours: "الأحد والثلاثاء · 10:00–12:00",
      officeLocation: "مبنى الكلية · الدور الثاني",
    },
    meetings: [
      meet(1, 1, "Scheduled", "مراجعة خطة التسجيل", "2026-09-10T08:00:00Z", {
        scheduledAt: "2026-09-15T07:00:00Z",
        location: place,
        advisorNote: "يرجى مراجعة الخطة وتجهيز قائمة بالمقررات المقترحة.",
      }),
      meet(2, 1, "Completed", "متابعة التقدم الدراسي", "2026-04-12T08:00:00Z", {
        scheduledAt: "2026-04-18T08:00:00Z",
        location: place,
        advisorNote: "أداء مستقر. الاستمرار في متابعة المهام الأسبوعية، وموازنة العبء الدراسي قبل التسجيل.",
      }),
      meet(3, 2, "Scheduled", "متابعة الإنذار الأكاديمي", "2026-09-11T08:00:00Z", {
        scheduledAt: "2026-09-16T07:30:00Z",
        location: place,
      }),
      meet(4, 7, "Scheduled", "خطة الفصل الأخير", "2026-09-12T08:00:00Z", {
        scheduledAt: "2026-09-20T09:00:00Z",
        location: place,
      }),
      meet(5, 6, "Requested", "مراجعة خطة التحسين", "2026-09-15T07:20:00Z"),
      meet(6, 4, "Requested", "اختيار المقررات", "2026-09-14T10:00:00Z", {
        studentNote: "أحتاج رأيك في ترتيب مقررات الإعادة.",
      }),
      meet(7, 7, "Completed", "مراجعة السجل", "2026-09-05T08:00:00Z", {
        scheduledAt: "2026-09-09T09:00:00Z",
        location: place,
      }),
      meet(8, 4, "Cancelled", "موعد متابعة", "2026-09-06T08:00:00Z", {
        cancelReason: "تعارض مع موعد محاضرة",
      }),
    ],
    notes: [
      {
        noteId: 1,
        meetingId: 0,
        studentId: 6,
        text: "تمت مراجعة متطلبات الخطة وتوضيح ترتيب تسجيل المقررات.",
        createdAt: "2026-09-02T09:00:00Z",
      },
    ],
    streamingCases: [{ studentId: 3, reason: "ChoicesExhausted", notifiedAt: null }],
    preferences: {},
    notifications: {
      1: [
        notice(
          1,
          "Registration",
          "فترة تسجيل المقررات مفتوحة",
          "يمكن اختيار المقررات وتأكيد التسجيل قبل 18 سبتمبر 2026.",
          "2026-09-15T08:00:00Z",
        ),
        notice(
          2,
          "ImprovementPlan",
          "خطة تحسين من المرشد الأكاديمي",
          "وضع د. أسامة شتا خطة تحسين لك. راجع الأهداف والبنود المطلوبة.",
          "2026-09-15T06:00:00Z",
        ),
        notice(
          3,
          "Meeting",
          "تأكيد الاجتماع الإرشادي",
          "تم تأكيد الموعد يوم 15 سبتمبر الساعة 10:00 صباحًا.",
          "2026-09-14T09:00:00Z",
          true,
        ),
        notice(
          4,
          "Results",
          "تم نشر نتيجة الفصل الثاني",
          "يمكن عرض النتيجة من السجل الأكاديمي.",
          "2026-09-12T09:00:00Z",
          true,
        ),
      ],
      101: [
        notice(
          11,
          "Streaming",
          "حالة تشعيب تحتاج إلى توجيه",
          "لا توجد سعة في رغبات عمر طارق سالم. أرسل إليه إشعارًا بمراجعة مجلس الكلية أو شئون الطلبة.",
          "2026-09-15T09:05:00Z",
          false,
          { studentId: 3 },
        ),
        notice(
          12,
          "Meeting",
          "طلب لقاء جديد",
          "طلب لقاء من سلمى عماد فوزي بعنوان: مراجعة خطة التحسين.",
          "2026-09-15T07:20:00Z",
          false,
          { meetingId: 5 },
        ),
        notice(
          13,
          "Warning",
          "إنذار أكاديمي أول",
          "المعدل التراكمي للطالب/ة مريم حاتم العشري 0.92، ولا توجد خطة تحسين.",
          "2026-09-14T10:20:00Z",
          false,
          { studentId: 2 },
        ),
        notice(
          14,
          "Registration",
          "تحديث تسجيل",
          "تم تحديث تسجيل المقررات ليوسف شريف منصور.",
          "2026-09-07T08:00:00Z",
          true,
          { studentId: 7 },
        ),
      ],
    },
  };
}

export let db = seed();

/** Starts the demo again. Tests call it, and a page reload does the same. */
export function reset() {
  db = seed();
}
