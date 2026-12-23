// الحسابات الأكاديمية في الـ Mock، بنفس قواعد اللايحة اللي الباك هيطبقها (Business Logic)
// المرجع: db.regulations (اللايحة 2015) — المواد مكتوبة جنب كل قاعدة
import { db } from "./db";

export const LEVELS = ["", "الأول", "الثاني", "الثالث", "الرابع"];
const R = () => db.regulations;

/* ---------- فهارس ---------- */
export const course = (code) => db.courses.find((c) => c.code === code);
export const prerequisitesOf = (code) =>
  db.coursePrerequisites.filter((p) => p.courseCode === code).map((p) => p.prerequisiteCode);
export const semester = (id) => db.semesters.find((s) => s.semesterId === id);
export const currentSemester = () => semester(db.meta.currentSemesterId);
export const studentById = (id) => db.students.find((s) => String(s.studentId) === String(id));
export const advisorById = (id) => db.advisors.find((a) => a.advisorId === id);
export const programOf = (s) => db.programs.find((p) => p.programId === s.programId);
export const divisionOf = (s) => db.divisions.find((d) => d.divisionId === s.divisionId);
export const advisorOf = (s) => {
  const a = db.advisorAssignments.find((x) => x.studentId === s.studentId);
  return a ? advisorById(a.advisorId) : null;
};

/* ---------- الدرجات (مادة 20) ---------- */
export const points = (score) => (score >= R().passMark.value ? Math.round((score - 50)) / 10 : 0);
export const gradeName = (score) =>
  score == null ? "" : db.gradeScale.find((g) => score >= g.minScore && score <= g.maxScore)?.nameAr ?? "";

// كل محاولات الطالب المكتملة/المنسحب منها مرتبة بالفصل
export function attemptsOf(studentId) {
  return db.enrollments
    .filter((e) => e.studentId === studentId && e.status !== "Registered")
    .sort((a, b) => a.semesterId - b.semesterId || a.enrollmentId - b.enrollmentId)
    .map((e) => {
      const g = db.grades.find((x) => x.enrollmentId === e.enrollmentId);
      const c = course(e.courseCode);
      const score = e.status === "Withdrawn" ? null : g?.totalScore ?? null;
      return {
        ...e,
        course: c,
        score,
        withdrawn: e.status === "Withdrawn",
        passed: score != null && score >= R().passMark.value,
        failed: score != null && score < R().passMark.value,
      };
    });
}

export const currentEnrollments = (studentId) =>
  db.enrollments.filter((e) => e.studentId === studentId && e.semesterId === db.meta.currentSemesterId && e.status === "Registered");

// المعدل: المنسحب مش محسوب، والرسوب المتكرر في نفس المقرر يتحسب مرة واحدة (مادة 20)
export function gpaOf(attempts) {
  const seenFail = new Set();
  let pts = 0;
  let hrs = 0;
  attempts.forEach((a) => {
    if (a.score == null) return;
    if (a.failed) {
      if (seenFail.has(a.courseCode)) return;
      seenFail.add(a.courseCode);
    }
    pts += points(a.score) * a.course.credits;
    hrs += a.course.credits;
  });
  return { gpa: hrs ? +(pts / hrs).toFixed(2) : null, qualityPoints: +pts.toFixed(1), gpaHours: hrs };
}

export const passedSet = (attempts) => new Set(attempts.filter((a) => a.passed).map((a) => a.courseCode));
export const earnedCredits = (attempts) =>
  [...passedSet(attempts)].reduce((s, code) => s + (course(code)?.credits ?? 0), 0);

/* ---------- ملخص الطالب ---------- */
export function summaryOf(student) {
  const attempts = attemptsOf(student.studentId);
  const { gpa, qualityPoints, gpaHours } = gpaOf(attempts);
  const current = currentEnrollments(student.studentId);
  const earned = earnedCredits(attempts);
  const passed = passedSet(attempts);
  return {
    attempts,
    passed,
    gpa,
    qualityPoints,
    gpaHours,
    earned,
    required: R().graduationCredits.value,
    remaining: R().graduationCredits.value - earned,
    currentHours: current.reduce((s, e) => s + course(e.courseCode).credits, 0),
    current,
    activeWarning: db.academicWarnings.find((w) => w.studentId === student.studentId && w.status === "Active") ?? null,
  };
}

// الحالة الأكاديمية (مادة 22). "معرّض للتعثر" = المعدل أقل من 1.00
export function standingOf(student, sum = summaryOf(student)) {
  if (student.status === "Dismissed") return { key: "dismissed", label: "مفصول من الكلية", type: "error" };
  const w = sum.activeWarning;
  if (w?.level === 2) return { key: "probation", label: "مراقب أكاديميًا", type: "error" };
  if (w?.level === 1) return { key: "warning", label: "إنذار أكاديمي أول", type: "warning" };
  if (sum.gpa == null) return { key: "new", label: "مستجد", type: "info" };
  return { key: "regular", label: "منتظم", type: "success" };
}
export const isAtRisk = (sum) => sum.gpa != null && sum.gpa < R().warning.gpaBelow;
export const riskBadge = (student, sum) =>
  student.status === "Dismissed"
    ? { label: "مفصول", type: "muted" }
    : isAtRisk(sum)
      ? { label: "معرّض للتعثر", type: "error" }
      : { label: "منتظم", type: "success" };

// العبء المسموح (مادة 14): 14–19، والحد 14 لو المعدل أقل من 1.00، وزيادة 3 بموافقة مجلس الكلية في الفصل الأخير
export function loadLimitsOf(student, sum = summaryOf(student)) {
  const low = isAtRisk(sum);
  const req = db.registrationRequests.find((r) => r.studentId === student.studentId && r.semesterId === db.meta.currentSemesterId);
  const extra = (req?.approvals ?? []).filter((a) => a.type === "FinalSemesterExtraCredits").reduce((s, a) => s + a.credits, 0);
  return {
    min: R().courseLoad.min,
    max: (low ? R().lowGpaLoad.max : R().courseLoad.max) + extra,
    low,
    extra,
  };
}

// المقررات المتاحة للطالب في فصل (مادة 10-5: مش من مستوى أعلى من مستواه)
export function offeringsFor(student, sum = summaryOf(student), term = currentSemester().term) {
  const inProgress = new Set(sum.current.map((e) => e.courseCode));
  return db.studyPlanCourses
    .filter((p) => p.studyPlanId === student.studyPlanId && p.term === term && p.level <= student.academicLevel)
    .map((p) => course(p.courseCode))
    .filter((c) => !sum.passed.has(c.code) && !inProgress.has(c.code))
    .map((c) => ({ course: c, missing: prerequisitesOf(c.code).filter((x) => !sum.passed.has(x)) }));
}

/* ---------- المخاطر (يرصدها النظام من النتائج والخطة) ---------- */
export function risksOf(student, sum = summaryOf(student)) {
  const risks = [];
  if (isAtRisk(sum)) {
    risks.push({
      id: "low-gpa", title: "انخفاض المعدل التراكمي", severity: { label: "شدة عالية", type: "error" },
      state: { label: "مستمر", type: "warning" },
      text: `المعدل التراكمي أقل من الحد الأدنى ${R().warning.gpaBelow.toFixed(2)} (مادة 22).`,
      measure: `المعدل التراكمي ${sum.gpa.toFixed(2)} من 5.00`,
      step: `التركيز على إعادة المقررات التي لم يتم اجتيازها في حدود ${R().lowGpaLoad.max} ساعة (مادة 14).`,
    });
  }
  const fails = {};
  sum.attempts.filter((a) => a.failed).forEach((a) => (fails[a.courseCode] = (fails[a.courseCode] ?? 0) + 1));
  Object.entries(fails)
    .filter(([code, n]) => n >= 2 && !sum.passed.has(code))
    .forEach(([code, n]) =>
      risks.push({
        id: `repeat-${code}`, title: "تكرار الرسوب في مقرر", severity: { label: "شدة متوسطة", type: "warning" },
        state: { label: "جديد", type: "info" },
        text: `لم يتم اجتياز ${course(code).nameAr} ${code} ${n === 2 ? "مرتين" : `${n} مرات`}.`,
        measure: `عدد مرات الرسوب: ${n}`, step: "إعادة المقرر في أول فصل يُطرح فيه.",
      }),
    );
  // مقرر راسب أو منسحب منه ومتوقف عليه مقرر في الخطة
  const blocked = new Set([...sum.attempts.filter((a) => (a.failed || a.withdrawn) && !sum.passed.has(a.courseCode)).map((a) => a.courseCode)]);
  blocked.forEach((code) => {
    const dependents = db.coursePrerequisites.filter((p) => p.prerequisiteCode === code).map((p) => p.courseCode);
    if (!dependents.length) return;
    risks.push({
      id: `prereq-${code}`, title: "متطلب سابق ناقص", severity: { label: "شدة متوسطة", type: "warning" },
      state: { label: "مستمر", type: "warning" },
      text: `لا يمكن تسجيل ${dependents.map((d) => `${course(d).nameAr} ${d}`).join("، ")} قبل اجتياز ${code}.`,
      measure: `المقرر المتوقف: ${dependents.join("، ")}`, step: `تقديم تسجيل ${code} على باقي المقررات.`,
    });
  });
  return risks;
}

/* ---------- عرض المقرر في جدول ---------- */
export const hoursText = (h) => (h === 1 ? "ساعة واحدة" : h === 2 ? "ساعتان" : `${h} ساعات`);
export const semesterName = (id) => semester(id)?.nameAr ?? "";
export const termName = (t) => (t === 1 ? "الفصل الأول" : "الفصل الثاني");
export const yearLabel = (y) => y.replace("/", " / ");
export const fmtDate = (iso) =>
  iso ? new Date(iso.length === 10 ? `${iso}T00:00:00` : iso).toLocaleDateString("ar-EG-u-nu-latn", { day: "numeric", month: "long", year: "numeric" }) : "";
export const fmtTime = (iso) => new Date(iso).toLocaleTimeString("ar-EG-u-nu-latn", { hour: "2-digit", minute: "2-digit" });
export const fmtStamp = (iso) => `${new Date(iso).toLocaleDateString("ar-EG-u-nu-latn", { day: "numeric", month: "long" })} · ${fmtTime(iso)}`;
