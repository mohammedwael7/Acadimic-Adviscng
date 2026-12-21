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

/* ---------- الدخول والكود ---------- */
export function loginMock() {
  return wait({
    token: raw.auth.studentLoginResponse.accessToken,
    student: { name: pr.fullNameAr, nationalId: pr.nationalNumber },
  });
}

// دخول المرشد (بنفس أسلوب loginMock: من غير تحقق)
export function advisorLoginMock() {
  return wait({
    token: raw.auth.studentLoginResponse.accessToken,
    advisor: { name: pr.advisor.nameAr, email: pr.email },
  });
}

/* ---------- نسيت كلمة المرور (للمرشد) ---------- */
// كود التأكيد الصحيح في وضع الـ mock
const MOCK_RESET_CODE = "12345";

export const forgotPasswordMock = () => wait({ ok: true });

export function verifyResetCodeMock(code) {
  if (code !== MOCK_RESET_CODE) return fail("كود التأكيد غير صحيح");
  return wait({ ok: true });
}

export const resetPasswordMock = () => wait({ ok: true });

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
      open: isRegOpen(),
      deadline: fmtDate(P.registration.period.closesAt),
      statusLabel: submitted ? "مسجلة" : rs.label,
      draftHours: draftHours(),
      maxHours: rs.maximumCredits,
      steps: submitted
        ? { review: "done", select: "done", submit: "done" }
        : { review: "done", select: "current", submit: "todo" },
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
    // مقررات الفصل الحالي: تظهر فقط بعد "إرسال طلب التسجيل"، وقبله الصفحة تعرض الحالة الفاضية
    currentCourses: submitted
      ? draft
          .map((id) => courseIndex[id])
          .filter(Boolean)
          .map((c) => ({
            id: c.id,
            name: c.name,
            code: c.code,
            hours: c.hours,
            status: { label: "مسجلة", type: "success" },
          }))
      : [],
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

/* ---------- تسجيل المقررات (بيتغير فعلًا ويتحفظ في localStorage) ---------- */
const STORE_KEY = "mock_registration";
const readStore = () => {
  try { return JSON.parse(localStorage.getItem(STORE_KEY)); } catch { return null; }
};
const saved = readStore();

let draft = saved?.draft ?? [...P.registration.currentRequest.courseIds];
let submitted = saved?.submitted ?? false;
let submittedAt = saved?.submittedAt ?? null;

const persist = () => {
  try {
    localStorage.setItem(STORE_KEY, JSON.stringify({ draft, submitted, submittedAt }));
  } catch { /* ignore */ }
};
// للتجربة: localStorage.setItem("mock_registration_closed","true") يقفل التسجيل، removeItem يفتحه
const isRegOpen = () =>
  P.registration.period.state === "Open" &&
  localStorage.getItem("mock_registration_closed") !== "true";
const draftHours = () => draft.reduce((a, id) => a + (courseIndex[id]?.hours ?? 0), 0);
const locked = () =>
  fail("تم إرسال الطلب", "لا يمكن تعديل المقررات بعد إرسال طلب التسجيل.");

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
    isOpen: isRegOpen(),
    submitted, // ← الصفحة بتعتمد عليه لعرض شاشة "تم التسجيل"
    canEdit: isRegOpen(),
    semester: termLabel,
    registeredAt: submittedAt ? fmtDate(submittedAt) : null,
    editUntil: fmtDate(period.closesAt),
    status: submitted ? { label: "تم إرسال الطلب", type: "info" } : { label: "مسودة", type: "muted" },
    period: `${fmtDate(period.opensAt)} – ${fmtDate(period.closesAt)}`,
    periodStart: fmtDate(period.opensAt),
    periodEnd: fmtDate(period.closesAt),
    minHours: period.minCredits,
    maxHours: period.maxCredits,
    selectedHours: draftHours(),
    steps: submitted
      ? { select: "done", submit: "done", approve: "current" }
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
  if (submitted) return locked();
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
  persist();
  return wait({ ok: true });
}

export function removeCourseMock(id) {
  if (submitted) return locked();
  draft = draft.filter((x) => x !== id);
  persist();
  return wait({ ok: true });
}

export function addFullPlanMock() {
  if (submitted) return locked();
  suggestedList(true)
    .filter((c) => c.canAdd)
    .forEach((c) => {
      if (draftHours() + c.hours <= P.registration.period.maxCredits) draft.push(c.id);
    });
  persist();
  return wait({ ok: true });
}

export function submitRegistrationMock() {
  if (submitted) return locked();
  if (draft.length === 0)
    return fail("لا توجد مقررات مختارة", "اختر مقررًا واحدًا على الأقل قبل إرسال الطلب.");
  submitted = true;
  submittedAt = new Date().toISOString();
  persist();
  return wait({ ok: true });
}

// تعديل التسجيل: يرجّع الطلب مسودة طالما فترة التسجيل مفتوحة
export function editRegistrationMock() {
  if (!submitted) return wait({ ok: true });
  if (!isRegOpen())
    return fail("انتهت فترة التعديل", "لا يمكن تعديل التسجيل بعد إغلاق الفترة.");
  submitted = false;
  persist();
  return wait({ ok: true });
}

// لقطة من حالة التسجيل الحالية (بيستخدمها dashboardService في وضع الـ mock)
export function registrationSnapshot() {
  return {
    submitted,
    hours: draftHours(),
    courses: draft.map((id) => courseIndex[id]).filter(Boolean),
  };
}

// للتجربة فقط: يرجّع التسجيل لحالته الأولى (استدعيه من الـ console أو من زر مؤقت)
export function resetRegistrationMock() {
  draft = [...P.registration.currentRequest.courseIds];
  submitted = false;
  submittedAt = null;
  localStorage.removeItem(STORE_KEY);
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
  pct == null ? "—" : pct >= 90 ? "ممتاز" : pct >= 75 ? "جيد جدًا" : pct >= 65 ? "جيد" : pct >= 50 ? "مقبول" : "راسب";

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
      cum.score += t.score; cum.max += t.max; cum.points += t.points; cum.hours += t.hours;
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