import api from "./api";
import { USE_MOCK, registrationSnapshot } from "./mockApi";
import mockJson from "../data/backendData.json"; // غيّري المسار لمكان ملف الـ JSON عندك

const STATUS_MAP = {
  Registered: { label: "مسجل", type: "success" },
  Draft: { label: "مسودة", type: "warning" },
  Withdrawn: { label: "منسحب", type: "muted" },
};

const fmtDate = (iso) =>
  iso
    ? new Date(iso).toLocaleString("ar-EG", { dateStyle: "full", timeStyle: "short" })
    : "";

// بتاخد بيانات الـ portal (من الـ API أو من الـ mock) وترجّع شكل الـ Dashboard
function mapPortal(p) {
  const {
    dashboard,
    studyPlan,
    registration,
    academicSummary,
    enrollments,
    advising,
    warnings,
  } = p;

  const stat = (k) => dashboard.stats.find((s) => s.key === k)?.value;
  const cat = (code) => studyPlan.categories.find((c) => c.code === code);
  const catRow = (code) => ({
    done: cat(code)?.earnedCredits ?? 0,
    total: cat(code)?.requiredCredits ?? 0,
  });
  const countPlan = (st) => studyPlan.courses.filter((c) => c.status === st).length;
  const next = advising.meetings?.find((m) => m.status === "Scheduled");
  const history = academicSummary.semesterHistory ?? [];

  // حالة خطوات التسجيل (object بالـ key زي ما الـ JSX متوقع)
  const reqStatus = registration.currentRequest?.status; // Draft | Submitted | Approved
  const steps = {
    review: reqStatus ? "done" : "todo",
    select: reqStatus ? "done" : "todo",
    submit: reqStatus === "Submitted" || reqStatus === "Approved" ? "done" : "todo",
  };

  return {
    student: {
      firstName: dashboard.greeting.replace("مرحبًا يا ", ""),
      semester: dashboard.currentSemester.term,
      year: dashboard.currentSemester.academicYear,
    },
    registration: {
      open: registration.period.state === "Open",
      deadline: registration.period.closesAt.slice(0, 10),
      statusLabel: dashboard.registrationStatus.label,
      draftHours: dashboard.registrationStatus.registeredCredits,
      maxHours: registration.period.maxCredits,
      steps,
    },
    summary: {
      gpa: stat("cumulativeGpa"),
      earnedHours: stat("earnedCredits"),
      progressPercent: stat("planProgress"),
      academicStatus: {
        label: dashboard.academicStanding.nameAr,
        type: dashboard.academicStanding.tone,
      },
    },
    graduation: {
      earned: studyPlan.earnedCredits,
      total: studyPlan.totalRequiredCredits,
      requirements: {
        university: catRow("UNI"),
        college: catRow("COLLEGE"),
        major: catRow("CORE"),
        elective: catRow("ELECTIVE"),
      },
    },
    plan: {
      earned: countPlan("Passed"),
      inProgress: countPlan("InProgress"),
      remaining: countPlan("Available"),
      planned: countPlan("Planned"),
    },
    // مقررات الفصل الحالي (مع الباك الحقيقي: المقررات المسجلة)
    currentCourses: (enrollments.items ?? []).map((c) => ({
      id: c.enrollmentId,
      name: c.titleAr,
      code: c.courseCode,
      hours: c.creditHours,
      status: STATUS_MAP[c.status] ?? { label: c.status, type: "muted" },
    })),
    meeting: next
      ? { advisor: next.advisorName, date: fmtDate(next.scheduledAt), place: next.location }
      : null,
    advisorNote: advising.notes
      ?.filter((n) => n.isVisibleToStudent)
      .at(-1)?.noteText,
    transcript: {
      lastSemester: history.at(-2)?.label,
      semesterGpa: academicSummary.semesterGpa,
      semesterHours: academicSummary.termEarnedCredits,
      gpa: academicSummary.cumulativeGpa,
    },
    warnings: { count: warnings?.activeCount ?? 0 },
  };
}

// وضع الـ mock: نربط التسجيل والمقررات بحالة صفحة تسجيل المقررات الفعلية
function applyMockRegistration(result) {
  const snap = registrationSnapshot();
  return {
    ...result,
    registration: {
      ...result.registration,
      statusLabel: snap.submitted ? "مسجلة" : result.registration.statusLabel,
      draftHours: snap.hours,
      steps: snap.submitted
        ? { review: "done", select: "done", submit: "done" }
        : { review: "done", select: "current", submit: "todo" },
    },
    // تظهر المقررات بعد "إرسال طلب التسجيل" فقط
    currentCourses: snap.submitted
      ? snap.courses.map((c) => ({
          id: c.id,
          name: c.name,
          code: c.code,
          hours: c.hours,
          status: { label: "مسجلة", type: "success" },
        }))
      : [],
  };
}

export async function getDashboard() {
  if (USE_MOCK) {
    const p = mockJson.portal;
    return applyMockRegistration(
      mapPortal({
        dashboard: p.dashboard,
        studyPlan: p.studyPlan,
        registration: p.registration,
        academicSummary: p.academicSummary,
        enrollments: p.enrollments,
        advising: p.advising,
        warnings: p.warnings,
      })
    );
  }

  const [
    dashboard,
    studyPlan,
    registration,
    academicSummary,
    enrollments,
    advising,
    warnings,
  ] = await Promise.all([
    api.get("/portal/dashboard"),
    api.get("/portal/study-plan"),
    api.get("/portal/registration"),
    api.get("/portal/academic-summary"),
    api.get("/portal/enrollments"),
    api.get("/portal/advising/meetings"),
    api.get("/portal/warnings"),
  ]).then((r) => r.map((x) => x.data));

  return mapPortal({
    dashboard,
    studyPlan,
    registration,
    academicSummary,
    enrollments,
    advising,
    warnings,
  });
}