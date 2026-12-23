import {
  DEMO_STUDENTS,
  DEMO_YEAR,
  DEMO_TERM,
  DEMO_PLAN_TERMS,
  DEMO_OVERVIEW,
  DEMO_TRANSCRIPT,
  DEMO_STUDY_PLAN,
  DEMO_REGISTRATION,
  DEMO_IMPROVEMENT,
} from "../data/advisorStudentsDemo";
import raw from "../data/backendData.json";

export const USE_MOCK = import.meta.env.VITE_USE_MOCK === "true";

const P = raw.portal;
const pr = P.profile;

const wait = (v) => new Promise((res) => setTimeout(() => res(structuredClone(v)), 250));
const fail = (message, rule) => Promise.reject({ response: { data: { message, rule } } });

const LEVELS = ["", "الأول", "الثاني", "الثالث", "الرابع"];
const fmtDate = (iso) =>
  new Date(iso).toLocaleDateString("ar-EG-u-nu-latn", { day: "numeric", month: "long", year: "numeric" });
const fmtTime = (iso) =>
  new Date(iso).toLocaleTimeString("ar-EG-u-nu-latn", { hour: "2-digit", minute: "2-digit" });
const TONE = { success: "success", warning: "warning", danger: "error", error: "error", info: "info" };

const sem = P.semesters.find((s) => s.isCurrent) ?? P.dashboard.currentSemester;
const termNo = sem.term.includes("الأول") ? 1 : 2;
const termLabel = `الفصل الدراسي ${sem.term.replace("الفصل ", "")}`;
const yearLabel = sem.academicYear.replace("/", " / ");
const levelLabel = `المستوى ${LEVELS[pr.academicLevel]}`;
const [facultyName, deptName] = pr.department.nameAr.split(" - ");

const STATUS = {
  Passed: { key: "passed", label: "مجتازة", type: "success" },
  InProgress: { key: "inProgress", label: "قيد الدراسة", type: "info" },
  Planned: { key: "planned", label: "مخطط لها", type: "warning" },
  Available: { key: "remaining", label: "متبقية", type: "muted" },
};

/* ---------- فهارس مساعدة ---------- */
const courseIndex = {};
[...P.studyPlan.courses, ...P.enrollments.items, ...P.registration.availableOfferings].forEach((c) => {
  courseIndex[c.courseId] = { id: c.courseId, name: c.titleAr, code: c.courseCode, hours: c.creditHours };
});
P.academicRegulations.courseCatalog.forEach((c) => {
  courseIndex[c.code] = { id: c.code, name: c.titleAr, code: c.code, hours: c.creditHours };
});

const passedIds = new Set(P.studyPlan.courses.filter((c) => c.status === "Passed").map((c) => c.courseId));
const offerings = P.registration.availableOfferings;
const unmetOf = (o) => o.prerequisites.filter((id) => !passedIds.has(id));
const prereqText = (id) => {
  const o = offerings.find((x) => x.courseId === id);
  return o ? o.prerequisites.map((p) => courseIndex[p]?.code).filter(Boolean).join("، ") : "";
};

/* ---------- الدخول والكود (الطالب) ---------- */
export function loginMock() {
  return wait({
    token: raw.auth.studentLoginResponse.accessToken,
    student: { name: pr.fullNameAr, nationalId: pr.nationalNumber },
  });
}

export function studentLookupMock(nationalId) {
  if (nationalId !== pr.nationalNumber) return fail("لم يتم العثور على بيانات لهذا الرقم القومي");
  return wait({
    name: pr.fullNameAr,
    nationalId: pr.nationalNumber,
    studentCode: pr.studentNumber,
    faculty: facultyName,
    level: levelLabel,
    department: pr.division.nameAr,
    gender: pr.gender,
    nationality: pr.nationality,
  });
}

/* ---------- الرئيسية ---------- */
export function dashboardMock() {
  const d = P.dashboard;
  const s = P.academicSummary;
  const sp = P.studyPlan;
  const cat = (code) => {
    const c = sp.categories.find((x) => x.code === code);
    return c ? { done: c.earnedCredits, total: c.requiredCredits } : undefined;
  };
  const sumBy = (st) => sp.courses.filter((c) => c.status === st).reduce((a, c) => a + c.creditHours, 0);
  const inProgress = sumBy("InProgress");
  const planned = sumBy("Planned");
  const history = [...s.semesterHistory].sort((a, b) => b.semesterId - a.semesterId)[0];
  const meeting = P.advising.meetings.find((m) => m.status === "Scheduled");
  const rs = d.registrationStatus;

  return wait({
    student: {
      firstName: pr.fullNameAr.split(" ")[0],
      level: levelLabel,
      department: pr.division.nameAr,
      semester: termLabel,
      year: yearLabel,
    },
    registration: {
      open: rs.state === "Open",
      deadline: fmtDate(P.registration.period.closesAt),
      statusLabel: rs.label,
      draftHours: rs.registeredCredits,
      maxHours: rs.maximumCredits,
      steps: { review: "done", select: "current", submit: "todo" },
    },
    summary: {
      gpa: s.cumulativeGpa.toFixed(2),
      earnedHours: s.cumulativeEarnedCredits,
      progressPercent: d.creditProgress.percent,
      academicStatus: { label: d.academicStanding.nameAr, type: TONE[d.academicStanding.tone] ?? "muted" },
    },
    graduation: {
      earned: d.creditProgress.earned,
      total: d.creditProgress.required,
      requirements: { university: cat("UNI"), college: cat("COLLEGE"), major: cat("CORE") },
    },
    plan: {
      earned: sp.earnedCredits,
      inProgress,
      planned,
      remaining: sp.totalRequiredCredits - sp.earnedCredits - inProgress - planned,
    },
    currentCourses: P.enrollments.items.map((e) => ({
      id: e.enrollmentId,
      name: e.titleAr,
      code: e.courseCode,
      hours: e.creditHours,
      status: { label: "مسجلة", type: "success" },
    })),
    meeting: meeting && {
      advisor: meeting.advisorName,
      date: `${fmtDate(meeting.scheduledAt)} · ${fmtTime(meeting.scheduledAt)}`,
      place: meeting.location,
    },
    transcript: {
      lastSemester: history.label,
      semesterGpa: history.gpa,
      semesterHours: history.credits,
      gpa: s.cumulativeGpa.toFixed(2),
    },
  });
}

/* ---------- الملف الأكاديمي ---------- */
export function profileMock() {
  const s = P.academicSummary;
  return wait({
    profile: {
      name: pr.fullNameAr,
      universityCode: pr.studentNumber,
      nationalId: pr.nationalNumber,
      universityEmail: pr.email,
      phone: pr.phoneNumber,
    },
    academic: {
      faculty: facultyName,
      department: deptName,
      program: pr.program.nameAr,
      level: levelLabel,
      advisor: pr.advisor.nameAr,
      status: { label: s.standing.nameAr, type: "success" },
      gpa: s.cumulativeGpa.toFixed(2),
      earnedHours: s.cumulativeEarnedCredits,
      totalHours: s.requiredCredits,
    },
  });
}

/* ---------- التقدم نحو التخرج ---------- */
export function graduationMock() {
  const sp = P.studyPlan;
  const cat = (code) => {
    const c = sp.categories.find((x) => x.code === code);
    return c ? { done: c.earnedCredits, total: c.requiredCredits } : undefined;
  };
  return wait({
    programName: pr.division.nameAr,
    overall: {
      total: sp.totalRequiredCredits,
      earned: sp.earnedCredits,
      remaining: sp.remainingCredits,
      percent: sp.progressPercent,
      status: { label: "قيد التقدم", type: "info" },
    },
    requirements: { university: cat("UNI"), college: cat("COLLEGE"), major: cat("CORE") },
  });
}

/* ---------- الإشعارات ---------- */
let notifs = P.notifications.items.map((n) => ({
  id: n.notificationId,
  title: n.title,
  body: n.body,
  source: { Registration: "تسجيل المقررات", Advising: "الإرشاد الأكاديمي" }[n.type] ?? "إشعار",
  time: fmtDate(n.createdAt),
  isRead: n.isRead,
  link: { Registration: "/course-registration", Advising: "/advising" }[n.type] ?? "/notifications",
}));
export const notificationsMock = () => wait(notifs);
export function markAllReadMock() {
  notifs = notifs.map((n) => ({ ...n, isRead: true }));
  return wait({ ok: true });
}

/* ---------- المقررات الدراسية ---------- */
export function coursesMock() {
  const row = (o) => {
    const unmet = unmetOf(o);
    return {
      id: o.courseId,
      name: o.titleAr,
      code: o.courseCode,
      hours: o.creditHours,
      prerequisite: prereqText(o.courseId),
      status: unmet.length
        ? { label: "متطلب ناقص", type: "warning" }
        : { label: "متاح", type: "success" },
      reason: unmet.length
        ? `يلزم اجتياز ${unmet.map((id) => courseIndex[id]?.code).join("، ")}. لا يمكن تسجيله قبل استيفاء المتطلب.`
        : undefined,
      unmet: unmet.length > 0,
    };
  };
  const rows = offerings.map(row);
  return wait({
    currentLevel: LEVELS[pr.academicLevel],
    available: rows.filter((r) => !r.unmet),
    unavailable: rows.filter((r) => r.unmet),
  });
}

/* ---------- تسجيل المقررات (بيتغير فعلًا في الذاكرة) ---------- */
let draft = [...P.registration.currentRequest.courseIds];
let submitted = false;
const draftHours = () => draft.reduce((a, id) => a + (courseIndex[id]?.hours ?? 0), 0);

const offerRow = (o) => ({
  id: o.courseId,
  name: o.titleAr,
  code: o.courseCode,
  hours: o.creditHours,
  prerequisite: prereqText(o.courseId),
  canAdd: unmetOf(o).length === 0,
});
const catRow = (c) => ({
  id: c.code, name: c.titleAr, code: c.code, hours: c.creditHours, prerequisite: "", canAdd: true,
});

// مقررات المستوى الحالي من الـ catalog + مقررات الباك المتاحة
function suggestedList(onlyCurrentTerm) {
  const cat = P.academicRegulations.courseCatalog.filter(
    (c) => c.level === pr.academicLevel && (!onlyCurrentTerm || c.term === termNo)
  );
  return [
    ...cat.filter((c) => !draft.includes(c.code)).map(catRow),
    ...offerings.filter((o) => !draft.includes(o.courseId)).map(offerRow),
  ];
}

export function registrationMock(page = 1) {
  const period = P.registration.period;
  const selected = draft
    .map((id) => courseIndex[id])
    .filter(Boolean)
    .map((c) => ({ ...c, prerequisite: prereqText(c.id) }));

  const all = suggestedList(false);
  const PAGE = 5;
  const pages = Math.max(1, Math.ceil(all.length / PAGE));

  return wait({
    term: `${termLabel} ${yearLabel}`,
    level: LEVELS[pr.academicLevel],
    isOpen: period.state === "Open",
    status: submitted ? { label: "تم الإرسال", type: "info" } : { label: "مسودة", type: "muted" },
    period: `${fmtDate(period.opensAt)} – ${fmtDate(period.closesAt)}`,
    minHours: period.minCredits,
    maxHours: period.maxCredits,
    selectedHours: draftHours(),
    steps: submitted
      ? { select: "done", submit: "current", approve: "todo" }
      : { select: "current", submit: "todo", approve: "todo" },
    selected,
    checks: [
      "المتطلبات السابقة للمقررات المختارة مستوفاة.",
      "لا يوجد مقرر مجتاز مكرر.",
      `العبء الدراسي ضمن الحد المسموح (${period.minCredits}–${period.maxCredits} ساعة).`,
    ],
    suggested: suggestedList(true),
    catalog: { items: all.slice((page - 1) * PAGE, page * PAGE), page, pages },
  });
}

export function addCourseMock(id) {
  const o = offerings.find((x) => x.courseId === id);
  if (draft.includes(id)) return fail("المقرر مضاف بالفعل", "عدم تكرار مقرر في المسودة.");
  const unmet = o ? unmetOf(o) : [];
  if (unmet.length) {
    const prereq = unmet.map((p) => `${courseIndex[p]?.name} (${courseIndex[p]?.code})`).join("، ");
    return fail(
      `لا يمكن تسجيل مقرر ${o.titleAr} (${o.courseCode})`,
      `المتطلب السابق ${prereq} لم يُجتز بعد. لم تتغير المقررات أو الساعات المختارة.`
    );
  }
  if (draftHours() + (courseIndex[id]?.hours ?? 0) > P.registration.period.maxCredits)
    return fail("تجاوز الحد الأقصى للساعات", `الحد الأقصى ${P.registration.period.maxCredits} ساعة.`);
  draft.push(id);
  return wait({ ok: true });
}

export function removeCourseMock(id) {
  draft = draft.filter((x) => x !== id);
  return wait({ ok: true });
}

export function addFullPlanMock() {
  suggestedList(true)
    .filter((c) => c.canAdd)
    .forEach((c) => {
      if (draftHours() + c.hours <= P.registration.period.maxCredits) draft.push(c.id);
    });
  return wait({ ok: true });
}

export function submitRegistrationMock() {
  submitted = true;
  return wait({ ok: true });
}

/* ---------- الخطة الدراسية ---------- */
export function studyPlanMock() {
  const byCode = Object.fromEntries(P.studyPlan.courses.map((c) => [c.courseCode, c.status]));
  const currentIdx = pr.academicLevel * 2 + termNo; // ترتيب الفصل الحالي
  const terms = {};
  for (let l = 1; l <= 4; l++) for (let t = 1; t <= 2; t++) terms[`${l}-${t}`] = [];

  P.academicRegulations.courseCatalog.forEach((c) => {
    const idx = c.level * 2 + c.term;
    // استنتاج مؤقت لو المقرر مالوش حالة في الملف
    const inferred = idx < currentIdx ? "passed" : idx === currentIdx ? "inProgress" : "remaining";
    terms[`${c.level}-${c.term}`].push({
      id: c.code,
      name: c.titleAr,
      code: c.code,
      hours: c.creditHours,
      prerequisite: "",
      status: STATUS[byCode[c.code]]?.key ?? inferred,
    });
  });
  return wait({ currentTerm: `${pr.academicLevel}-${termNo}`, terms });
}

/* ---------- السجل الأكاديمي ---------- */
const gradeAr = (pct) =>
  pct == null ? "—" : pct >= 85 ? "ممتاز" : pct >= 75 ? "جيد جدًا" : pct >= 65 ? "جيد" : pct >= 50 ? "مقبول" : "راسب";

export function transcriptMock() {
  const s = P.academicSummary;
  const allYears = [...new Set(P.semesters.map((x) => x.academicYear))].sort();
  const hist = Object.fromEntries(s.semesterHistory.map((h) => [h.semesterId, h]));
  const completed = P.semesters
    .filter((x) => x.status === "Completed")
    .sort((a, b) => a.semesterId - b.semesterId); // الأقدم أولًا زي التصميم

  let complete = true; // التراكمي يتحسب بس لو كل الفصول اللي قبله فيها مقررات
  let cumHours = 0;
  const cum = { score: 0, max: 0, points: 0, hours: 0 };

  const sums = (list) => {
    const counted = list.filter((c) => c.status !== "withdrawn");
    return {
      score: counted.reduce((a, c) => a + (c.score ?? 0), 0),
      max: counted.reduce((a, c) => a + c.max, 0),
      points: counted.reduce((a, c) => a + (c.points ?? 0), 0),
      hours: counted.filter((c) => c.status === "passed").reduce((a, c) => a + c.hours, 0),
    };
  };
  const stat = (t) => ({
    total: t.score,
    max: t.max,
    percent: t.max ? +((t.score / t.max) * 100).toFixed(2) : null,
    grade: t.max ? gradeAr((t.score / t.max) * 100) : "",
    points: t.points,
    hours: t.hours,
  });

  const terms = completed.map((sm) => {
    const courses = P.grades.items
      .filter((g) => g.semesterLabel === sm.label)
      .map((g) => {
        const status = { Passed: "passed", Failed: "failed", Withdrawn: "withdrawn" }[g.status] ?? "passed";
        return {
          id: g.courseId,
          code: g.courseCode,
          name: g.titleAr,
          hours: g.creditHours,
          max: 100,
          min: 60,
          score: g.totalScorePct,
          points: g.gradePoints == null ? null : +(g.gradePoints * g.creditHours).toFixed(1),
          grade: status === "withdrawn" ? "—" : gradeAr(g.totalScorePct),
          status,
        };
      });

    let semester;
    if (courses.length) {
      semester = stat(sums(courses));
      cumHours += semester.hours;
    } else {
      semester = { hours: hist[sm.semesterId]?.credits };
      cumHours += semester.hours ?? 0;
      complete = false;
    }

    let cumulative = { hours: cumHours };
    if (complete) {
      const t = sums(courses);
      cum.score += t.score;
      cum.max += t.max;
      cum.points += t.points;
      cum.hours += t.hours;
      cumulative = stat(cum);
    }

    return {
      id: sm.semesterId,
      academicYear: sm.academicYear.replace("/", "-"),
      level: `المستوى ${LEVELS[allYears.indexOf(sm.academicYear) + 1]}`,
      term: sm.term,
      department: pr.division.nameAr,
      cumulative,
      semester,
      courses,
    };
  });

  return wait({
    summary: {
      gpa: s.cumulativeGpa.toFixed(2),
      earnedHours: s.cumulativeEarnedCredits,
      gpaHours: s.cumulativeAttemptedCredits,
      registeredHours: P.enrollments.items.reduce((a, e) => a + e.creditHours, 0),
      qualityPoints: +(s.cumulativeGpa * s.cumulativeAttemptedCredits).toFixed(1),
    },
    terms,
  });
}

/* ---------- المرشد: الدخول واستعادة كلمة المرور ---------- */
export function advisorLoginMock(email, password) {
  const c = raw.demoCredentials.advisor;
  if (email.trim().toLowerCase() !== c.email || password !== c.password)
    return fail("البريد الإلكتروني أو كلمة المرور غير صحيحة");
  const a = raw.auth.advisorLoginResponse;
  return wait({ token: a.accessToken, user: { name: a.user.displayName, email: c.email } });
}

export const resetRequestMock = () => wait({ message: raw.auth.passwordResetCodeResponse.message });

export function resetVerifyMock(code) {
  return code === raw.demoCredentials.passwordResetCode
    ? wait({ ok: true })
    : fail("رمز التحقق غير صحيح");
}

export const resetPasswordMock = () => wait({ ok: true });

/* ---------- لوحة المرشد ---------- */
export function advisorDashboardMock() {
  // ملف الباك مفيهوش بيانات المرشد (طلاب، إحصائيات)، فبنرجّع الفصل بس
  return wait({ semester: { term: termLabel, year: yearLabel } });
}
/* ---------- لقاءات المرشد (بتتغير في الذاكرة) ---------- */
const MEET_LABEL = { scheduled: "مجدول", pending: "بانتظار الرد", completed: "مكتمل", cancelled: "ملغي" };
const SEED_STATUS = { Scheduled: "scheduled", Completed: "completed", Cancelled: "cancelled", Pending: "pending" };
// ملف الباك مفيهوش "نوع اللقاء"، فبنعتبره حضوري إلا لو المكان فيه "عن بعد"
const modeOf = (loc) => (/عن بعد|أونلاين|online/i.test(loc ?? "") ? "عن بعد" : "حضوري");

// true = يضيف لقاءين تجريبيين (بانتظار الرد + ملغي) لمعاينة الشاشات. خليها false في التسليم
const DEMO_PREVIEW = false;

// لقاءات الملف هي لقاءات الطالبة مع مرشدها، فهي لقاءات المرشد مع هذه الطالبة
const meetings = P.advising.meetings.map((m) => ({
  id: m.meetingId,
  student: pr.fullNameAr,
  studentCode: pr.studentNumber,
  program: pr.division.nameAr,
  iso: m.scheduledAt,
  type: modeOf(m.location),
  topic: m.purpose,
  status: SEED_STATUS[m.status] ?? "scheduled",
  notes: P.advising.notes
    .filter((n) => n.meetingId === m.meetingId)
    .map((n) => ({ id: n.noteId, text: n.noteText, date: fmtDate(n.createdAt) })),
}));

if (DEMO_PREVIEW) {
  meetings.push(
    { id: 9901, student: "سلمى عماد فوزي", studentCode: "26018366", program: "علوم الحاسب", iso: "2026-12-18T11:15:00", type: "حضوري", topic: "", status: "pending", notes: [] },
    { id: 9902, student: "يوسف شريف منصور", studentCode: "26018457", program: "علوم الحاسب", iso: "2026-12-09T12:00:00", type: "عن بعد", topic: "", status: "cancelled", notes: [] }
  );
}

const meetingView = (m) => ({
  id: m.id,
  student: m.student,
  studentCode: m.studentCode,
  program: m.program,
  isoDate: m.iso.slice(0, 10),
  date: fmtDate(m.iso),
  time: fmtTime(m.iso),
  type: m.type,
  topic: m.topic,
  status: m.status,
  statusLabel: MEET_LABEL[m.status],
  notes: m.notes,
});
const meetingById = (id) => meetings.find((x) => String(x.id) === String(id));

export const advisorMeetingsMock = () => wait({ meetings: meetings.map(meetingView) });

export function advisorMeetingMock(id) {
  const m = meetingById(id);
  if (!m) return fail("اللقاء غير موجود");
  const previousNotes = meetings
    .filter((x) => x.id !== m.id && x.studentCode === m.studentCode)
    .flatMap((x) => x.notes.map((n) => ({ id: n.id, date: fmtDate(x.iso), type: x.type, text: n.text })));
  return wait({ ...meetingView(m), previousNotes });
}

export function acceptMeetingMock(id) {
  const m = meetingById(id);
  if (!m) return fail("اللقاء غير موجود");
  m.status = "scheduled";
  return wait({ ok: true });
}

export function rejectMeetingMock(id) {
  const m = meetingById(id);
  if (!m) return fail("اللقاء غير موجود");
  m.status = "cancelled";
  return wait({ ok: true });
}

export function proposeMeetingMock(id, isoDate) {
  const m = meetingById(id);
  if (!m) return fail("اللقاء غير موجود");
  m.iso = `${isoDate}${m.iso.slice(10)}`; // نفس الوقت بتاريخ جديد، والحالة تفضل بانتظار الرد
  return wait({ ok: true });
}

export function addMeetingNoteMock(id, text) {
  const m = meetingById(id);
  if (!m) return fail("اللقاء غير موجود");
  if (!text?.trim()) return fail("اكتب نص الملاحظة");
  m.notes.push({ id: Date.now(), text: text.trim(), date: fmtDate(new Date()) });
  return wait({ ok: true });
}

export function scheduleMeetingMock({ student, studentCode, date, time, type, topic }) {
  if (!student?.trim()) return fail("اسم الطالب مطلوب");
  if (!date || !time || !type) return fail("أكمل التاريخ والوقت ونوع اللقاء");
  meetings.push({
    id: Date.now(),
    student: student.trim(),
    studentCode: studentCode ?? "",
    program: "",
    iso: `${date}T${time}:00`,
    type,
    topic: topic ?? "",
    status: "scheduled",
    notes: [],
  });
  return wait({ ok: true });
}
/* ---------- إشعارات المرشد ---------- */
// ملف الباك مفيهوش إشعارات مرشد. true = يضيف إشعارين تجريبيين للمعاينة. خليها false في التسليم
const DEMO_NOTIFS = false;

const stamp = (iso) =>
  `${new Date(iso).toLocaleDateString("ar-EG-u-nu-latn", { day: "numeric", month: "long" })} · ${new Date(
    iso
  ).toLocaleTimeString("ar-EG-u-nu-latn", { hour: "2-digit", minute: "2-digit", hour12: false })}`;

const advisorNotifs = DEMO_NOTIFS
  ? [
      {
        id: 9801, type: "registration", category: "الإرشاد الأكاديمي", title: "تحديث تسجيل",
        body: "أضيف تحديث إلى طلب تسجيل يوسف شريف منصور.", time: stamp("2026-12-07T11:00:00"),
        isRead: true, link: "/advisor/students",
      },
      {
        id: 9802, type: "meeting", category: "الإرشاد الأكاديمي", title: "تذكير بلقاء إرشادي",
        body: "لقاء مع عمر طارق سالم يوم 10 ديسمبر الساعة 11:00.", time: stamp("2026-12-06T09:15:00"),
        isRead: false, link: "/advisor/meetings",
      },
    ]
  : [];

export const advisorNotificationsMock = () => wait(advisorNotifs);

export function advisorMarkAllReadMock() {
  advisorNotifs.forEach((n) => {
    n.isRead = true;
  });
  return wait({ ok: true });
}
/* ---------- إعدادات المرشد ---------- */
let advisorPhone = "";

export function advisorProfileMock() {
  // ملف الباك فيه اسم المرشد ودرجته وبريده بس (مفيش كلية ولا قسم ولا رقم تواصل)
  return wait({
    name: raw.auth.advisorLoginResponse.user.displayName,
    title: pr.advisor.academicTitle,
    email: raw.demoCredentials.advisor.email,
    phone: advisorPhone,
  });
}

export function advisorProfileSaveMock(phone) {
  advisorPhone = phone ?? "";
  return wait({ ok: true });
}
/* ---------- طلاب المرشد (قائمة الطلاب + ملف الطالب + خطة التحسين) ----------
البيانات من data/advisorStudentsDemo.js (منقولة من تصميم الفيجما) */

const findDemoStudent = (id) => DEMO_STUDENTS.find((s) => s.id === String(id));
const notAssigned = () => fail("الطالب غير موجود ضمن طلاب المرشد");
// بيانات تاب معين للطالب، أو null لو ملهوش بيانات تجريبية
const byStudent = (map, id) => (findDemoStudent(id) ? wait(map[String(id)] ?? null) : notAssigned());

export function advisorStudentsMock({ q = "", program = "", level = "", standing = "", page = 1, pageSize = 10 } = {}) {
  const term = q.trim();
  const rows = DEMO_STUDENTS.filter(
    (s) =>
      (!term || s.name.includes(term) || s.id.includes(term)) &&
      (!program || s.program === program) &&
      (!level || s.level === level) &&
      (!standing || s.standing.label === standing),
  );
  const start = (page - 1) * pageSize;
  return wait({
    items: rows.slice(start, start + pageSize),
    total: rows.length,
    assignedTotal: DEMO_STUDENTS.length,
    page,
    pageSize,
    filters: {
      programs: [...new Set(DEMO_STUDENTS.map((s) => s.program).filter(Boolean))],
      levels: ["الأول", "الثاني", "الثالث", "الرابع"],
      standings: [...new Set(DEMO_STUDENTS.map((s) => s.standing.label))],
    },
  });
}

export function advisorStudentMock(id) {
  const s = findDemoStudent(id);
  if (!s) return notAssigned();
  return wait({
    id: s.id,
    name: s.name,
    studentCode: s.id,
    program: s.program,
    level: s.level ? `المستوى ${s.level}` : "",
    year: DEMO_YEAR,
    term: DEMO_TERM,
    assignmentActive: true,
  });
}

export const advisorStudentOverviewMock = (id) => byStudent(DEMO_OVERVIEW, id);
export const advisorStudentTranscriptMock = (id) => byStudent(DEMO_TRANSCRIPT, id);
export const advisorStudentStudyPlanMock = (id) => byStudent(DEMO_STUDY_PLAN, id);
export const advisorStudentRegistrationMock = (id) => byStudent(DEMO_REGISTRATION, id);

// خطة التحسين بتتحفظ في الذاكرة طول ما الصفحة مفتوحة (Mock بس)
const improvementStore = {};
const emptyImprovement = { warning: null, plan: null, suggestions: [], risks: [], warnings: [], closedPlans: [] };

function improvementOf(id) {
  if (!improvementStore[id]) {
    improvementStore[id] = {
      planTerms: DEMO_PLAN_TERMS,
      closedPlans: [],
      ...structuredClone(DEMO_IMPROVEMENT[id] ?? emptyImprovement),
    };
  }
  return improvementStore[id];
}

export function improvementPlanMock(id) {
  if (!findDemoStudent(id)) return notAssigned();
  return wait(structuredClone(improvementOf(String(id))));
}

export function saveImprovementPlanMock(id, body) {
  if (!findDemoStudent(id)) return notAssigned();
  const data = improvementOf(String(id));
  data.plan = {
    ...body,
    id: data.plan?.id ?? `plan-${Date.now()}`,
    status: { label: "نشطة", type: "success" },
  };
  return wait(structuredClone(data));
}

export function closeImprovementPlanMock(id, { outcome, note }) {
  if (!findDemoStudent(id)) return notAssigned();
  const data = improvementOf(String(id));
  if (!data.plan) return fail("لا توجد خطة نشطة");
  // الخطة المغلقة بتروح لسجل الخطط السابقة (الأحدث الأول)
  const closedAt = new Date().toISOString().slice(0, 10);
  data.closedPlans = [{ ...data.plan, outcome, note, closedAt }, ...(data.closedPlans ?? [])];
  data.plan = null;
  return wait(structuredClone(data));
}

// تعديل خطة سابقة: الهدف والفترة والنتيجة والملاحظة
export function updateClosedPlanMock(id, planId, { goal, startDate, reviewDate, outcome, note }) {
  if (!findDemoStudent(id)) return notAssigned();
  const data = improvementOf(String(id));
  const plan = (data.closedPlans ?? []).find((p) => p.id === planId);
  if (!plan) return fail("الخطة غير موجودة");
  if (!goal?.trim() || !startDate || !reviewDate) return fail("أكمل الحقول المطلوبة");
  if (reviewDate <= startDate) return fail("تاريخ المراجعة لازم يكون بعد تاريخ البدء");
  Object.assign(plan, { goal: goal.trim(), startDate, reviewDate, outcome, note: note ?? "" });
  return wait(structuredClone(data));
}
