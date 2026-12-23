/* الـ Mock API: بيرد زي الباك، والردود بتتحسب من جداول data/backendData.json
   - الجداول في mock/db.js (محفوظة في المتصفح، فبوابة الطالب والمرشد بيشوفوا نفس التغييرات)
   - الحسابات بقواعد اللايحة في mock/engine.js
   المسارات المخططة للـ API في backendData.json ← apiEndpoints */
import { db, save, nextId, session } from "../mock/db";
import {
  LEVELS, course, prerequisitesOf, semester, currentSemester, studentById, advisorById, programOf, divisionOf,
  advisorOf, points, gradeName, summaryOf, standingOf, riskBadge, isAtRisk, loadLimitsOf, offeringsFor, risksOf,
  termName, yearLabel, fmtDate, fmtTime, fmtStamp,
} from "../mock/engine";

export const USE_MOCK = import.meta.env.VITE_USE_MOCK === "true";

const wait = (v) => new Promise((res) => setTimeout(() => res(structuredClone(v)), 200));
const fail = (message, rule) => Promise.reject({ response: { data: { message, rule } } });

const DEMO_RESET_CODE = "73104";
const sem = () => currentSemester();
const termLabelOf = (s) => `الفصل الدراسي ${s.term === 1 ? "الأول" : "الثاني"}`;
const levelText = (n) => `المستوى ${LEVELS[n]}`;
const programText = (s) => programOf(s)?.nameAr ?? divisionOf(s).nameAr;
const prereqText = (code) => prerequisitesOf(code).join("، ");

/* ---------- الجلسة ---------- */
const me = () => {
  const s = studentById(session.get().studentId);
  return s ?? studentById(db.students[0].studentId);
};
const myAdvisor = () => advisorById(session.get().advisorId) ?? db.advisors[0];
const assigned = (advisorId = myAdvisor().advisorId) =>
  db.advisorAssignments.filter((a) => a.advisorId === advisorId).map((a) => studentById(a.studentId));
const assignedStudent = (id) => {
  const s = studentById(id);
  return s && db.advisorAssignments.some((a) => a.studentId === s.studentId && a.advisorId === myAdvisor().advisorId) ? s : null;
};
const notAssigned = () => fail("الطالب غير موجود ضمن طلاب المرشد");

function notify(n) {
  db.notifications.push({ notificationId: nextId("notifications", "notificationId"), isRead: false, createdAt: new Date().toISOString(), ...n });
}

/* ================================================================= الطالب ================================================================= */

/* ---------- الدخول والكود ---------- */
export function loginMock({ nationalId, studentCode } = {}) {
  const s = db.students.find((x) => x.nationalNumber === nationalId?.trim());
  if (!s || (studentCode && s.studentNumber !== studentCode.trim())) return fail("الرقم القومي أو كود الطالب غير صحيح");
  if (s.status === "Dismissed") return fail("القيد ملغى (مفصول من الكلية)");
  session.set({ role: "student", studentId: s.studentId });
  return wait({ token: `mock-student-${s.studentId}`, student: { name: s.fullNameAr, nationalId: s.nationalNumber } });
}

export function studentLookupMock(nationalId) {
  const s = db.students.find((x) => x.nationalNumber === nationalId?.trim());
  if (!s) return fail("لم يتم العثور على بيانات لهذا الرقم القومي");
  return wait({
    name: s.fullNameAr, nationalId: s.nationalNumber, studentCode: s.studentNumber,
    faculty: db.faculties[0].nameAr, level: levelText(s.academicLevel), department: divisionOf(s).nameAr,
    gender: s.gender === "F" ? "أنثى" : "ذكر", nationality: s.nationality,
  });
}

/* ---------- التقدم في متطلبات التخرج (مادة 9) ---------- */
function requirementsOf(sum) {
  const by = (cat) => {
    const done = [...sum.passed].map(course).filter((c) => c.category === cat).reduce((a, c) => a + c.credits, 0);
    const key = { university: "universityCredits", college: "collegeCredits", major: "majorCredits" }[cat];
    return { done, total: db.regulations[key].value };
  };
  return { university: by("university"), college: by("college"), major: by("major") };
}

/* ---------- الرئيسية ---------- */
export function dashboardMock() {
  const s = me();
  const sum = summaryOf(s);
  const st = standingOf(s, sum);
  const period = db.registrationPeriods.find((p) => p.semesterId === sem().semesterId);
  const req = db.registrationRequests.find((r) => r.studentId === s.studentId && r.semesterId === sem().semesterId);
  const lim = loadLimitsOf(s, sum);
  const lastTerm = [...new Set(sum.attempts.map((a) => a.semesterId))].pop();
  const lastGpa = lastTerm ? summaryLike(sum.attempts.filter((a) => a.semesterId === lastTerm)) : null;
  const meeting = db.meetings.find((m) => m.studentId === s.studentId && m.status === "scheduled");
  return wait({
    student: { firstName: s.fullNameAr.split(" ")[0], level: levelText(s.academicLevel), department: programText(s), semester: termLabelOf(sem()), year: yearLabel(sem().academicYear) },
    registration: {
      open: period?.state === "Open", deadline: fmtDate(period?.closesAt),
      statusLabel: req ? "تم تأكيد التسجيل" : "لم يتم التسجيل",
      draftHours: sum.currentHours, maxHours: lim.max,
      steps: req ? { review: "done", select: "done", submit: "done" } : { review: "done", select: "current", submit: "todo" },
    },
    summary: {
      gpa: sum.gpa?.toFixed(2) ?? "—", earnedHours: sum.earned,
      progressPercent: Math.round((sum.earned / sum.required) * 100), academicStatus: { label: st.label, type: st.type },
    },
    graduation: { earned: sum.earned, total: sum.required, requirements: requirementsOf(sum) },
    plan: { earned: sum.earned, inProgress: sum.currentHours, planned: 0, remaining: sum.remaining - sum.currentHours },
    currentCourses: sum.current.map((e) => ({ id: e.enrollmentId, name: course(e.courseCode).nameAr, code: e.courseCode, hours: course(e.courseCode).credits, status: { label: "مسجلة", type: "success" } })),
    meeting: meeting && { advisor: `${advisorOf(s)?.academicTitle ?? ""} ${advisorOf(s)?.nameAr ?? ""}`.trim(), date: `${fmtDate(meeting.scheduledAt)} · ${fmtTime(meeting.scheduledAt)}`, place: meeting.location },
    transcript: lastGpa && { lastSemester: semester(lastTerm).nameAr, semesterGpa: lastGpa.gpa, semesterHours: lastGpa.hours, gpa: sum.gpa?.toFixed(2) },
  });
}

function summaryLike(attempts) {
  let pts = 0;
  let hrs = 0;
  attempts.forEach((a) => {
    if (a.score == null) return;
    pts += points(a.score) * a.course.credits;
    hrs += a.course.credits;
  });
  return { gpa: hrs ? (pts / hrs).toFixed(2) : null, hours: attempts.filter((a) => a.passed).reduce((x, a) => x + a.course.credits, 0) };
}

/* ---------- الملف الأكاديمي ---------- */
export function profileMock() {
  const s = me();
  const sum = summaryOf(s);
  const st = standingOf(s, sum);
  const a = advisorOf(s);
  return wait({
    profile: { name: s.fullNameAr, universityCode: s.studentNumber, nationalId: s.nationalNumber, universityEmail: s.email, phone: s.phone },
    academic: {
      faculty: db.faculties[0].nameAr, department: divisionOf(s).nameAr, program: programOf(s)?.nameAr ?? "—",
      level: levelText(s.academicLevel), advisor: a ? `${a.academicTitle} ${a.nameAr}` : "",
      status: { label: st.label, type: st.type }, gpa: sum.gpa?.toFixed(2) ?? "—", earnedHours: sum.earned, totalHours: sum.required,
    },
  });
}

/* ---------- التقدم نحو التخرج ---------- */
export function graduationMock() {
  const s = me();
  const sum = summaryOf(s);
  return wait({
    programName: programText(s),
    overall: {
      total: sum.required, earned: sum.earned, remaining: sum.remaining, percent: Math.round((sum.earned / sum.required) * 100),
      status: sum.remaining <= sum.currentHours ? { label: "مرشح للتخرج", type: "success" } : { label: "قيد التقدم", type: "info" },
    },
    requirements: requirementsOf(sum),
  });
}

/* ---------- الإشعارات ---------- */
const SOURCE = { Registration: "تسجيل المقررات", Advising: "الإرشاد الأكاديمي", Warning: "الإنذارات", ImprovementPlan: "خطة التحسين", Meeting: "الإرشاد الأكاديمي", MeetingRequest: "الإرشاد الأكاديمي" };
const LINK = { Registration: "/course-registration", Advising: "/advising", Meeting: "/advising", ImprovementPlan: "/notifications", Warning: "/academic-profile" };
const myNotifs = () => db.notifications.filter((n) => n.userRole === "student" && n.studentId === me().studentId);

export const notificationsMock = () =>
  wait(
    myNotifs()
      .sort((a, b) => b.createdAt.localeCompare(a.createdAt))
      .map((n) => ({ id: n.notificationId, title: n.title, body: n.body, source: SOURCE[n.type] ?? "إشعار", time: fmtDate(n.createdAt), isRead: n.isRead, link: LINK[n.type] ?? "/notifications" })),
  );
export function markAllReadMock() {
  myNotifs().forEach((n) => (n.isRead = true));
  save();
  return wait({ ok: true });
}

/* ---------- المقررات الدراسية ---------- */
export function coursesMock() {
  const s = me();
  const rows = offeringsFor(s).map(({ course: c, missing }) => ({
    id: c.code, name: c.nameAr + (c.isElective ? " · اختياري" : ""), code: c.code, hours: c.credits, prerequisite: prereqText(c.code),
    status: missing.length ? { label: "متطلب ناقص", type: "warning" } : { label: "متاح", type: "success" },
    reason: missing.length ? `يلزم اجتياز ${missing.join("، ")}. لا يمكن تسجيله قبل استيفاء المتطلب.` : undefined,
    unmet: missing.length > 0,
  }));
  return wait({ currentLevel: LEVELS[s.academicLevel], available: rows.filter((r) => !r.unmet), unavailable: rows.filter((r) => r.unmet) });
}

/* ---------- تسجيل المقررات ---------- */
// الفترة الحالية مقفولة في البيانات (التسجيل اتأكد)، فالتعديل بيترفض زي الباك
const myRequest = () => db.registrationRequests.find((r) => r.studentId === me().studentId && r.semesterId === sem().semesterId);
const periodNow = () => db.registrationPeriods.find((p) => p.semesterId === sem().semesterId);

export function registrationMock(page = 1) {
  const s = me();
  const sum = summaryOf(s);
  const lim = loadLimitsOf(s, sum);
  const period = periodNow();
  const req = myRequest();
  const selected = sum.current.map((e) => {
    const c = course(e.courseCode);
    return { id: c.code, name: c.nameAr, code: c.code, hours: c.credits, prerequisite: prereqText(c.code) };
  });
  const all = offeringsFor(s, sum).map(({ course: c, missing }) => ({ id: c.code, name: c.nameAr, code: c.code, hours: c.credits, prerequisite: prereqText(c.code), canAdd: !missing.length }));
  const PAGE = 5;
  return wait({
    term: `${termLabelOf(sem())} ${yearLabel(sem().academicYear)}`,
    level: LEVELS[s.academicLevel],
    isOpen: period?.state === "Open",
    status: req ? { label: "مؤكد", type: "success" } : { label: "مسودة", type: "muted" },
    period: `${fmtDate(period?.opensAt)} – ${fmtDate(period?.closesAt)}`,
    minHours: lim.min,
    maxHours: lim.max,
    selectedHours: sum.currentHours,
    steps: req ? { select: "done", submit: "done", approve: "done" } : { select: "current", submit: "todo", approve: "todo" },
    selected,
    checks: [
      "المتطلبات السابقة للمقررات المختارة مستوفاة.",
      "لا يوجد مقرر مجتاز مكرر.",
      lim.low
        ? `المعدل التراكمي أقل من 1.00، فالحد الأقصى ${lim.max} ساعة (مادة 14).`
        : `العبء الدراسي ضمن الحد المسموح (${lim.min}–${lim.max} ساعة) (مادة 14).`,
      ...(lim.extra ? [`زيادة ${lim.extra} ساعات في الفصل الأخير بموافقة مجلس الكلية (مادة 14).`] : []),
    ],
    suggested: all.filter((c) => c.canAdd).slice(0, 6),
    catalog: { items: all.slice((page - 1) * PAGE, page * PAGE), page, pages: Math.max(1, Math.ceil(all.length / PAGE)) },
  });
}

const closed = () => (periodNow()?.state !== "Open" ? fail("فترة التسجيل مغلقة", "الإضافة والحذف متاحة حتى نهاية الأسبوع الأول فقط (مادة 15).") : null);
export const addCourseMock = () => closed() ?? wait({ ok: true });
export const removeCourseMock = () => closed() ?? wait({ ok: true });
export const addFullPlanMock = () => closed() ?? wait({ ok: true });
export const submitRegistrationMock = () => closed() ?? wait({ ok: true });

/* ---------- الخطة الدراسية ---------- */
function planTermsOf(s, sum = summaryOf(s)) {
  const inProgress = new Set(sum.current.map((e) => e.courseCode));
  const failed = new Set(sum.attempts.filter((a) => a.failed || a.withdrawn).map((a) => a.courseCode));
  const terms = [];
  for (let l = 1; l <= 4; l++)
    for (let t = 1; t <= 2; t++) {
      const rows = db.studyPlanCourses.filter((p) => p.studyPlanId === s.studyPlanId && p.level === l && p.term === t);
      const courses = rows.map((p) => {
        const c = course(p.courseCode);
        const status = sum.passed.has(c.code) ? "passed" : inProgress.has(c.code) ? "inProgress" : failed.has(c.code) ? "failed" : "remaining";
        return { id: c.code, name: c.nameAr + (c.isElective ? " · اختياري" : ""), code: c.code, hours: c.credits, prerequisite: prereqText(c.code), status, retake: status === "inProgress" && failed.has(c.code) };
      });
      const hours = rows.filter((p) => !p.isElective).reduce((a, p) => a + course(p.courseCode).credits, 0) + (rows.some((p) => p.isElective) ? Math.max(...rows.filter((p) => p.isElective).map((p) => course(p.courseCode).credits)) : 0);
      terms.push({ key: `${l}-${t}`, level: LEVELS[l], semester: t === 1 ? "الأول" : "الثاني", hours, courses });
    }
  return terms;
}

export function studyPlanMock() {
  const s = me();
  const terms = planTermsOf(s);
  return wait({ currentTerm: `${s.academicLevel}-${sem().term}`, terms: Object.fromEntries(terms.map((t) => [t.key, t.courses])) });
}

/* ---------- السجل الأكاديمي ---------- */
const PASS_STATE = (a) => (a.withdrawn ? "withdrawn" : a.passed ? "passed" : "failed");
const pct = (score, max) => (max ? +((score / max) * 100).toFixed(2) : null);

function transcriptOf(s) {
  const sum = summaryOf(s);
  const termIds = [...new Set(sum.attempts.map((a) => a.semesterId))];
  const cum = { total: 0, max: 0, attempts: [] };
  const admission = semester(s.admissionSemesterId);
  const terms = termIds.map((id) => {
    const list = sum.attempts.filter((a) => a.semesterId === id);
    const counted = list.filter((a) => !a.withdrawn);
    const total = counted.reduce((x, a) => x + a.score, 0);
    const max = counted.length * 100;
    cum.total += total;
    cum.max += max;
    cum.attempts.push(...list);
    const seenFail = new Set();
    const cumPts = cum.attempts.reduce((x, a) => {
      if (a.score == null) return x;
      if (a.failed) {
        if (seenFail.has(a.courseCode)) return x;
        seenFail.add(a.courseCode);
      }
      return x + points(a.score) * a.course.credits;
    }, 0);
    const sm = semester(id);
    const yearNo = Number(sm.academicYear.slice(0, 4)) - Number(admission.academicYear.slice(0, 4)) + 1;
    const lvl = Math.max(...list.map((a) => a.course.level));
    return {
      id, academicYear: sm.academicYear.replace("/", "-"), term: termName(sm.term),
      level: levelText(Math.min(lvl, yearNo)), department: lvl > 1 ? `برنامج ${programOf(s)?.nameAr ?? ""}` : divisionOf(s).nameAr,
      semester: {
        total, max, percent: pct(total, max), grade: gradeName(Math.round(pct(total, max))),
        points: +counted.reduce((x, a) => x + points(a.score) * a.course.credits, 0).toFixed(1),
        hours: list.filter((a) => a.passed).reduce((x, a) => x + a.course.credits, 0),
      },
      cumulative: {
        total: cum.total, max: cum.max, percent: pct(cum.total, cum.max), grade: gradeName(Math.round(pct(cum.total, cum.max))),
        points: +cumPts.toFixed(1), hours: [...new Set(cum.attempts.filter((a) => a.passed).map((a) => a.courseCode))].reduce((x, c) => x + course(c).credits, 0),
      },
      courses: list.map((a) => ({
        id: a.enrollmentId, code: a.courseCode, name: a.course.nameAr, hours: a.course.credits, max: 100, min: 60, score: a.score,
        points: a.score == null ? 0 : +(points(a.score) * a.course.credits).toFixed(1), grade: a.withdrawn ? "منسحب" : gradeName(a.score), status: PASS_STATE(a),
      })),
    };
  });
  return {
    summary: { gpa: sum.gpa?.toFixed(2) ?? "—", gpaScale: "5.00", earnedHours: sum.earned, gpaHours: sum.gpaHours, registeredHours: sum.currentHours, qualityPoints: sum.qualityPoints },
    gradeScale: `سلم الدرجات (مادة 20): ${db.gradeScale.map((g) => (g.maxPoints ? `${g.nameAr} ${g.minPoints.toFixed(1)}–${g.maxPoints.toFixed(1)}` : `${g.nameAr} 0`)).join(" · ")}`,
    terms,
  };
}
export const transcriptMock = () => wait(transcriptOf(me()));

/* ---------- الإرشاد الأكاديمي (الطالب) ---------- */
const MEET_LABEL = { scheduled: "مؤكد", pending: "بانتظار الرد", completed: "مكتمل", cancelled: "ملغي" };

export function studentAdvisingMock() {
  const s = me();
  const a = advisorOf(s);
  const mine = db.meetings.filter((m) => m.studentId === s.studentId).sort((x, y) => y.scheduledAt.localeCompare(x.scheduledAt));
  const view = (m) => ({
    id: m.meetingId, status: MEET_LABEL[m.status], statusKey: m.status, subject: m.topic, date: fmtDate(m.scheduledAt), time: fmtTime(m.scheduledAt),
    type: `${m.type} · ${m.location}`, note: m.notes.filter((n) => n.visibleToStudent !== false).map((n) => n.text).join(" "),
  });
  return wait({
    advisor: a && { name: `${a.academicTitle} ${a.nameAr}`, role: `${db.departments[0].nameAr} · مرشد أكاديمي`, email: a.email, officeHours: a.officeHours, office: a.office },
    upcoming: mine.filter((m) => m.status === "scheduled" || m.status === "pending").map(view),
    past: mine.filter((m) => m.status === "completed").map(view),
    notes: db.advisingNotes.filter((n) => n.studentId === s.studentId && n.visibleToStudent).map((n) => ({ id: n.noteId, text: n.text, date: fmtDate(n.createdAt) })),
  });
}

// طلب لقاء من الطالب: يظهر للمرشد كـ "بانتظار الرد" ويوصله إشعار
export function requestMeetingMock({ reason, date, time, mode, notes }) {
  const s = me();
  const a = advisorOf(s);
  if (!reason?.trim() || !date || !time) return fail("أكمل سبب اللقاء والتاريخ والوقت");
  db.meetings.push({
    meetingId: nextId("meetings", "meetingId"), studentId: s.studentId, advisorId: a.advisorId, requestedBy: "student", status: "pending",
    scheduledAt: `${date}T${time}:00`, type: mode || "حضوري", location: mode === "عن بعد" ? "Microsoft Teams" : a.office, topic: reason.trim(),
    studentNotes: notes ?? "", notes: [],
  });
  notify({ userRole: "advisor", advisorId: a.advisorId, type: "MeetingRequest", title: "طلب لقاء جديد", body: `${s.fullNameAr} طلب لقاء إرشادي يوم ${fmtDate(date)}.` });
  save();
  return wait({ ok: true });
}

/* ================================================================= المرشد ================================================================= */

/* ---------- الدخول واستعادة كلمة المرور ---------- */
export function advisorLoginMock(email, password) {
  const u = db.users.find((x) => x.role === "advisor" && x.email === email?.trim().toLowerCase());
  if (!u || u.password !== password) return fail("البريد الإلكتروني أو كلمة المرور غير صحيحة");
  const a = db.advisors.find((x) => x.userId === u.userId);
  session.set({ role: "advisor", advisorId: a.advisorId });
  return wait({ token: `mock-advisor-${a.advisorId}`, user: { name: u.displayName, email: u.email } });
}
export const resetRequestMock = () => wait({ message: "تم إرسال رمز التحقق إلى بريدك الجامعي." });
export const resetVerifyMock = (code) => (code === DEMO_RESET_CODE ? wait({ ok: true }) : fail("رمز التحقق غير صحيح"));
export const resetPasswordMock = () => wait({ ok: true });

/* ---------- لوحة المرشد ---------- */
export function advisorDashboardMock() {
  const students = assigned().filter((s) => s.status === "Active");
  const rows = students.map((s) => ({ s, sum: summaryOf(s) }));
  const now = new Date(db.meta.today);
  const upcoming = myMeetings().filter((m) => m.status === "scheduled" && new Date(m.scheduledAt) >= now);
  const pending = myMeetings().filter((m) => m.status === "pending");
  const atRisk = rows.filter((r) => isAtRisk(r.sum));
  const noPlan = atRisk.filter((r) => !db.improvementPlans.some((p) => p.studentId === r.s.studentId && p.status === "Active"));
  return wait({
    semester: { term: termLabelOf(sem()), year: yearLabel(sem().academicYear) },
    stats: {
      students: students.length,
      newRegistrations: db.registrationRequests.filter((r) => r.semesterId === sem().semesterId && students.some((s) => s.studentId === r.studentId)).length,
      atRisk: atRisk.length,
      upcomingMeetings: upcoming.length,
    },
    meetings: upcoming.slice(0, 2).map((m) => ({ id: m.meetingId, student: studentById(m.studentId).fullNameAr, date: `${fmtDate(m.scheduledAt)} · ${fmtTime(m.scheduledAt)}`, status: { label: "مجدول", type: "info" } })),
    alerts: [
      ...noPlan.map((r) => ({ id: `plan-${r.s.studentId}`, title: "طالب يحتاج خطة تحسين", text: `${r.s.fullNameAr}: المعدل التراكمي ${r.sum.gpa.toFixed(2)} أقل من 1.00 (مادة 22).`, type: "danger", link: `/advisor/students/${r.s.studentId}/improvement-plan` })),
      ...pending.map((m) => ({ id: `meet-${m.meetingId}`, title: "طلب لقاء بانتظار الرد", text: `${studentById(m.studentId).fullNameAr} · ${fmtDate(m.scheduledAt)}`, type: "info", link: `/advisor/meetings/${m.meetingId}` })),
    ],
    followUp: atRisk.map((r) => ({ id: r.s.studentId, name: r.s.fullNameAr, nationalId: r.s.studentNumber, program: programText(r.s), level: LEVELS[r.s.academicLevel], gpa: r.sum.gpa.toFixed(2), status: standingOf(r.s, r.sum) })),
    recentRegistrations: db.registrationRequests
      .filter((r) => r.semesterId === sem().semesterId && students.some((s) => s.studentId === r.studentId))
      .slice(0, 5)
      .map((r) => {
        const s = studentById(r.studentId);
        return { id: s.studentId, name: s.fullNameAr, code: s.studentNumber, program: programText(s), level: LEVELS[s.academicLevel], updatedAt: fmtDate(r.submittedAt), status: { label: "مؤكد", type: "success" } };
      }),
  });
}

/* ---------- لقاءات المرشد ---------- */
const ADV_LABEL = { scheduled: "مجدول", pending: "بانتظار الرد", completed: "مكتمل", cancelled: "ملغي" };
const myMeetings = () => db.meetings.filter((m) => m.advisorId === myAdvisor().advisorId);
const meetingView = (m) => {
  const s = studentById(m.studentId);
  return {
    id: m.meetingId, student: s.fullNameAr, studentCode: s.studentNumber, studentId: s.studentId, program: programText(s),
    isoDate: m.scheduledAt.slice(0, 10), date: fmtDate(m.scheduledAt), time: fmtTime(m.scheduledAt), type: m.type, topic: m.topic,
    status: m.status, statusLabel: ADV_LABEL[m.status], notes: m.notes.map((n) => ({ id: n.noteId, text: n.text, date: fmtDate(n.createdAt) })),
  };
};
const meetingById = (id) => myMeetings().find((m) => String(m.meetingId) === String(id));
const meetingNotice = (m, title, body) =>
  notify({ userRole: "student", studentId: m.studentId, type: "Meeting", title, body });

export const advisorMeetingsMock = () => wait({ meetings: myMeetings().map(meetingView) });

export function advisorMeetingMock(id) {
  const m = meetingById(id);
  if (!m) return fail("اللقاء غير موجود");
  const previousNotes = myMeetings()
    .filter((x) => x.meetingId !== m.meetingId && x.studentId === m.studentId)
    .flatMap((x) => x.notes.map((n) => ({ id: n.noteId, date: fmtDate(x.scheduledAt), type: x.type, text: n.text })));
  return wait({ ...meetingView(m), previousNotes });
}

function changeMeeting(id, fn) {
  const m = meetingById(id);
  if (!m) return fail("اللقاء غير موجود");
  const err = fn(m);
  if (err) return err;
  save();
  return wait({ ok: true });
}
export const acceptMeetingMock = (id) =>
  changeMeeting(id, (m) => {
    m.status = "scheduled";
    meetingNotice(m, "تم تأكيد اللقاء", `أكد المرشد لقاءك يوم ${fmtDate(m.scheduledAt)} الساعة ${fmtTime(m.scheduledAt)}.`);
  });
export const rejectMeetingMock = (id) =>
  changeMeeting(id, (m) => {
    m.status = "cancelled";
    meetingNotice(m, "تم رفض طلب اللقاء", "اعتذر المرشد عن موعد اللقاء المطلوب. يمكنك طلب موعد آخر.");
  });
export const proposeMeetingMock = (id, isoDate) =>
  changeMeeting(id, (m) => {
    m.scheduledAt = `${isoDate}${m.scheduledAt.slice(10)}`;
    meetingNotice(m, "اقتراح موعد بديل", `اقترح المرشد موعدًا بديلًا يوم ${fmtDate(isoDate)}.`);
  });
export const addMeetingNoteMock = (id, text) =>
  changeMeeting(id, (m) => {
    if (!text?.trim()) return fail("اكتب نص الملاحظة");
    m.notes.push({ noteId: Date.now(), text: text.trim(), visibleToStudent: true, createdAt: new Date().toISOString() });
  });

export function scheduleMeetingMock({ student, studentCode, date, time, type, topic }) {
  if (!date || !time || !type) return fail("أكمل التاريخ والوقت ونوع اللقاء");
  const s = assigned().find((x) => String(x.studentId) === String(studentCode) || x.studentNumber === studentCode || x.fullNameAr === student?.trim());
  if (!s) return fail("الطالب غير موجود ضمن طلابك");
  const m = {
    meetingId: nextId("meetings", "meetingId"), studentId: s.studentId, advisorId: myAdvisor().advisorId, requestedBy: "advisor", status: "scheduled",
    scheduledAt: `${date}T${time}:00`, type, location: type === "عن بعد" ? "Microsoft Teams" : myAdvisor().office, topic: topic ?? "", notes: [],
  };
  db.meetings.push(m);
  meetingNotice(m, "لقاء إرشادي جديد", `حدد المرشد لقاءً يوم ${fmtDate(date)} الساعة ${fmtTime(m.scheduledAt)}.`);
  save();
  return wait({ ok: true });
}

/* ---------- إشعارات المرشد ---------- */
const advisorNotifs = () => db.notifications.filter((n) => n.userRole === "advisor" && n.advisorId === myAdvisor().advisorId);
export const advisorNotificationsMock = () =>
  wait(
    advisorNotifs()
      .sort((a, b) => b.createdAt.localeCompare(a.createdAt))
      .map((n) => ({ id: n.notificationId, type: n.type === "MeetingRequest" ? "meeting" : "registration", category: "الإرشاد الأكاديمي", title: n.title, body: n.body, time: fmtStamp(n.createdAt), isRead: n.isRead, link: n.type === "MeetingRequest" ? "/advisor/meetings" : "/advisor/students" })),
  );
export function advisorMarkAllReadMock() {
  advisorNotifs().forEach((n) => (n.isRead = true));
  save();
  return wait({ ok: true });
}

/* ---------- إعدادات المرشد ---------- */
export function advisorProfileMock() {
  const a = myAdvisor();
  return wait({ name: `${a.academicTitle} ${a.nameAr}`, title: a.academicTitle, email: a.email, phone: a.phone });
}
export function advisorProfileSaveMock(phone) {
  myAdvisor().phone = phone ?? "";
  save();
  return wait({ ok: true });
}

/* ---------- طلاب المرشد ---------- */
export function advisorStudentsMock({ q = "", program = "", level = "", standing = "", page = 1, pageSize = 10 } = {}) {
  const all = assigned().map((s) => {
    const sum = summaryOf(s);
    return { id: s.studentId, code: s.studentNumber, name: s.fullNameAr, program: programOf(s)?.nameAr ?? "", level: LEVELS[s.academicLevel], gpa: sum.gpa?.toFixed(2) ?? "—", standing: riskBadge(s, sum) };
  });
  const term = q.trim();
  const rows = all.filter(
    (s) => (!term || s.name.includes(term) || s.code.includes(term)) && (!program || s.program === program) && (!level || s.level === level) && (!standing || s.standing.label === standing),
  );
  const start = (page - 1) * pageSize;
  return wait({
    items: rows.slice(start, start + pageSize), total: rows.length, assignedTotal: all.length, page, pageSize,
    filters: { programs: [...new Set(all.map((s) => s.program).filter(Boolean))], levels: LEVELS.slice(1), standings: [...new Set(all.map((s) => s.standing.label))] },
  });
}

export function advisorStudentMock(id) {
  const s = assignedStudent(id);
  if (!s) return notAssigned();
  return wait({ id: s.studentId, name: s.fullNameAr, studentCode: s.studentNumber, program: programText(s), level: levelText(s.academicLevel), year: sem().academicYear, term: termName(sem().term) });
}

const ENROLL_TEXT = { Active: "مقيد · نظام الساعات المعتمدة", Dismissed: "مفصول من الكلية (مادة 22)", Suspended: "موقوف القيد (مادة 10)" };

export function advisorStudentOverviewMock(id) {
  const s = assignedStudent(id);
  if (!s) return notAssigned();
  const sum = summaryOf(s);
  const stillFailed = sum.attempts.filter((a) => (a.failed || a.withdrawn) && !sum.passed.has(a.courseCode));
  const latest = Object.values(Object.fromEntries(stillFailed.map((a) => [a.courseCode, a])));
  return wait({
    personal: {
      name: s.fullNameAr, studentCode: s.studentNumber, email: s.email, program: programOf(s)?.nameAr ?? "—", department: divisionOf(s).nameAr,
      level: LEVELS[s.academicLevel], academicYear: yearLabel(sem().academicYear), enrollment: ENROLL_TEXT[s.status], term: termName(sem().term),
    },
    academic: {
      gpa: sum.gpa?.toFixed(2) ?? "—", gpaScale: "5.00", earnedHours: sum.earned, requiredHours: sum.required, registeredHours: sum.currentHours,
      passedCourses: sum.passed.size, currentTerm: `${termName(sem().term)} ${yearLabel(sem().academicYear)}`,
    },
    currentCourses: sum.current.map((e) => {
      const c = course(e.courseCode);
      return { id: e.enrollmentId, name: c.nameAr, code: c.code, hours: c.credits, prerequisite: prereqText(c.code), status: { label: e.attemptNo > 1 ? "إعادة" : "قيد الدراسة", type: "warning" } };
    }),
    failedCourses: latest.map((a) => ({
      id: a.enrollmentId, name: a.course.nameAr, code: a.courseCode, hours: a.course.credits, score: a.withdrawn ? "—" : a.score,
      status: a.withdrawn ? { label: "منسحب", type: "muted" } : { label: "راسب", type: "error" },
    })),
  });
}

export function advisorStudentTranscriptMock(id) {
  const s = assignedStudent(id);
  if (!s) return notAssigned();
  const t = transcriptOf(s);
  return wait(t.terms.length ? t : null);
}

export function advisorStudentStudyPlanMock(id) {
  const s = assignedStudent(id);
  if (!s) return notAssigned();
  const plan = db.studyPlans.find((p) => p.studyPlanId === s.studyPlanId);
  return wait({
    title: `${plan.nameAr} · ${plan.totalCredits} ساعة`,
    summary: `8 فصول دراسية · ${plan.totalCredits} ساعة: ${db.regulations.universityCredits.value} متطلبات جامعة، و${db.regulations.collegeCredits.value} متطلبات كلية، و${db.regulations.majorCredits.value} متطلبات تخصص (مادة 9).`,
    currentTerm: s.status === "Active" ? `${s.academicLevel}-${sem().term}` : "",
    terms: planTermsOf(s),
  });
}

export function advisorStudentRegistrationMock(id) {
  const s = assignedStudent(id);
  if (!s) return notAssigned();
  const sum = summaryOf(s);
  const req = db.registrationRequests.find((r) => r.studentId === s.studentId && r.semesterId === sem().semesterId);
  if (!req) return wait(null);
  return wait({
    semester: `${sem().term === 1 ? "الأول" : "الثاني"} · ${yearLabel(sem().academicYear)}`,
    submittedAt: fmtDate(req.submittedAt), hours: sum.currentHours, count: sum.current.length,
    status: { label: "مؤكد", type: "success" }, termLabel: termLabelOf(sem()),
    courses: sum.current.map((e) => {
      const c = course(e.courseCode);
      return { id: e.enrollmentId, name: c.nameAr, code: c.code, hours: c.credits, type: e.attemptNo > 1 ? "إعادة" : c.isElective ? "اختياري" : "إجباري", status: { label: "مسجل", type: "success" } };
    }),
    log: [...req.log].reverse().map((l, i) => ({ id: i, text: l.textAr, time: fmtStamp(l.at) })).concat(
      (req.approvals ?? []).map((a, i) => ({ id: `a${i}`, text: `موافقة ${a.by} على زيادة ${a.credits} ساعات في الفصل الأخير (مادة ${a.article})`, time: fmtDate(a.approvedAt) })),
    ),
  });
}

/* ---------- خطة التحسين ---------- */
const KIND_FROM_ITEM = (i) => ({ id: String(i.itemId ?? i.id), kind: i.kind, title: i.title, reason: i.reason, term: i.termLabel ?? (i.semesterId ? semester(i.semesterId).nameAr : "") });
const planView = (p) => ({
  id: p.planId, goal: p.goal, startDate: p.startDate, reviewDate: p.reviewDate, justification: p.justification,
  items: p.items.map(KIND_FROM_ITEM), status: { label: "نشطة", type: "success" }, outcome: p.outcome, note: p.note, closedAt: p.closedAt,
});
const PLAN_TERMS = () => {
  const y = sem().academicYear;
  return [`الفصل الأول ${yearLabel(y)}`, `الفصل الثاني ${yearLabel(y)}`, `الفصل الصيفي ${yearLabel(y)}`];
};

function improvementOf(s) {
  const sum = summaryOf(s);
  const low = isAtRisk(sum);
  const termNow = `${termName(sem().term)} ${yearLabel(sem().academicYear)}`;
  const active = db.improvementPlans.find((p) => p.studentId === s.studentId && p.status === "Active");
  const w = sum.activeWarning;
  const offered = offeringsFor(s, sum).filter((o) => !o.missing.length).map((o) => o.course.code);
  const retakes = [...new Set(sum.attempts.filter((a) => (a.failed || a.withdrawn) && !sum.passed.has(a.courseCode)).map((a) => a.courseCode))];
  const suggestions = [
    ...retakes.map((code) => {
      const deps = db.coursePrerequisites.filter((p) => p.prerequisiteCode === code).map((p) => p.courseCode);
      return { id: `retake-${code}`, kind: "retake", title: `إعادة مقرر: ${course(code).nameAr} ${code}`, reason: deps.length ? `لم يتم اجتيازه، ومتطلب سابق لمقرر ${deps.join("، ")}` : "لم يتم اجتيازه", term: offered.includes(code) || sum.current.some((e) => e.courseCode === code) ? termNow : PLAN_TERMS()[1] };
    }),
    ...(low ? [{ id: "load-14", kind: "load", title: `تعديل العبء إلى ${db.regulations.lowGpaLoad.max} ساعة`, reason: `المعدل التراكمي أقل من 1.00 (مادة 14)`, term: termNow }] : []),
  ];
  const WARN = ["", "الأول", "الثاني", "الثالث (فصل)"];
  return {
    warning: w && s.status === "Active" ? {
      title: w.level === 1 ? "إنذار أكاديمي أول" : "إنذار أكاديمي ثانٍ · مراقبة أكاديمية",
      text: `المعدل التراكمي ${w.cgpaAtIssue.toFixed(2)} عند إغلاق ${semester(w.semesterId).nameAr}، وهو أقل من 1.00 (مادة 22).${w.level === 2 ? " لا يُسمح بالتسجيل إلا في حدود 14 ساعة." : ""}`,
    } : null,
    plan: active ? planView(active) : null,
    closedPlans: db.improvementPlans.filter((p) => p.studentId === s.studentId && p.status === "Closed").sort((a, b) => b.closedAt.localeCompare(a.closedAt)).map(planView),
    suggestions,
    defaultItems: suggestions.filter((x) => x.kind === "load" || x.term === termNow).map((x) => x.id),
    meetingItem: { id: "meeting", kind: "meeting", title: "لقاء مع المرشد (اختياري)", reason: "مناقشة نتائج منتصف الفصل", term: termNow },
    draft: low ? { goal: "رفع المعدل التراكمي إلى 1.00 أو أكثر بنهاية الفصل", startDate: sem().startDate, reviewDate: sem().endDate, justification: "" } : { goal: "", startDate: sem().startDate, reviewDate: sem().endDate, justification: "" },
    loadNote: low ? `حد العبء لهذا الطالب ${db.regulations.lowGpaLoad.max} ساعة لأن المعدل التراكمي أقل من 1.00 (مادة 14). يصل الطالب إشعار بعد الحفظ.` : "يصل الطالب إشعار بعد الحفظ.",
    risks: s.status === "Active" ? risksOf(s, sum) : [],
    warnings: db.academicWarnings.filter((x) => x.studentId === s.studentId).map((x) => ({
      id: x.warningId, term: semester(x.semesterId).nameAr, level: WARN[x.level], gpa: x.cgpaAtIssue.toFixed(2),
      status: x.status === "Active" ? { label: "نشط", type: "warning" } : { label: "سابق", type: "muted" },
    })),
    warningsNote: "إذا تكرر المعدل المتدني يصدر الإنذار الثاني ويصبح الطالب مراقبًا أكاديميًا، وإذا استمر بعد ذلك يُفصل من الكلية (مادة 22).",
    planTerms: PLAN_TERMS(),
  };
}

export function improvementPlanMock(id) {
  const s = assignedStudent(id);
  return s ? wait(improvementOf(s)) : notAssigned();
}

export function saveImprovementPlanMock(id, body) {
  const s = assignedStudent(id);
  if (!s) return notAssigned();
  if (!body.goal?.trim() || !body.startDate || !body.reviewDate || !body.justification?.trim()) return fail("أكمل الحقول المطلوبة");
  if (body.reviewDate <= body.startDate) return fail("تاريخ المراجعة لازم يكون بعد تاريخ البدء");
  if (!body.items?.length) return fail("أضف بندًا واحدًا على الأقل للخطة");
  const items = body.items.map((i, n) => ({ itemId: n + 1, kind: i.kind, title: i.title, reason: i.reason, termLabel: i.term }));
  let p = db.improvementPlans.find((x) => x.studentId === s.studentId && x.status === "Active");
  const isNew = !p;
  if (isNew) {
    p = { planId: nextId("improvementPlans", "planId"), studentId: s.studentId, advisorId: myAdvisor().advisorId, status: "Active", createdAt: new Date().toISOString().slice(0, 10), outcome: null, note: null, closedAt: null };
    db.improvementPlans.push(p);
  }
  Object.assign(p, { goal: body.goal.trim(), startDate: body.startDate, reviewDate: body.reviewDate, justification: body.justification.trim(), items });
  notify({ userRole: "student", studentId: s.studentId, type: "ImprovementPlan", title: isNew ? "خطة تحسين جديدة" : "تحديث خطة التحسين", body: isNew ? "أضاف مرشدك الأكاديمي خطة تحسين لهذا الفصل." : "عدّل مرشدك الأكاديمي خطة التحسين." });
  save();
  return wait(improvementOf(s));
}

export function closeImprovementPlanMock(id, { outcome, note }) {
  const s = assignedStudent(id);
  if (!s) return notAssigned();
  const p = db.improvementPlans.find((x) => x.studentId === s.studentId && x.status === "Active");
  if (!p) return fail("لا توجد خطة نشطة");
  Object.assign(p, { status: "Closed", outcome, note: note ?? "", closedAt: new Date().toISOString().slice(0, 10) });
  notify({ userRole: "student", studentId: s.studentId, type: "ImprovementPlan", title: "إغلاق خطة التحسين", body: outcome === "completed" ? "أغلق مرشدك خطة التحسين بعد اكتمالها." : "ألغى مرشدك خطة التحسين." });
  save();
  return wait(improvementOf(s));
}

export function updateClosedPlanMock(id, planId, { goal, startDate, reviewDate, outcome, note }) {
  const s = assignedStudent(id);
  if (!s) return notAssigned();
  const p = db.improvementPlans.find((x) => x.planId === planId && x.studentId === s.studentId && x.status === "Closed");
  if (!p) return fail("الخطة غير موجودة");
  if (!goal?.trim() || !startDate || !reviewDate) return fail("أكمل الحقول المطلوبة");
  if (reviewDate <= startDate) return fail("تاريخ المراجعة لازم يكون بعد تاريخ البدء");
  Object.assign(p, { goal: goal.trim(), startDate, reviewDate, outcome, note: note ?? "" });
  save();
  return wait(improvementOf(s));
}
