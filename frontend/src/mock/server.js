import { AxiosError } from "axios";
import { COURSES, PLAN, course, courseById } from "./catalog";
import { NOW, db } from "./db";
import { eligibleCourses, planOf, progressOf, validate, withCourse } from "./academics";

/**
 * Stands in for the backend, at the network level: it answers the documented /api/v1 paths, with the documented
 * errors. Fields that the document does not define are listed in frontend/README.md.
 */

class Refused extends Error {
  constructor(status, title, more = {}) {
    super(title);
    this.status = status;
    this.body = { title, status, traceId: "mock", ...more };
  }
}
const notFound = () => new Refused(404, "البيانات المطلوبة غير موجودة");
const missing = (field, message) =>
  new Refused(400, "البيانات المدخلة غير صحيحة", { errors: [{ field, message }] });
const ruleBroken = (title, errors) => new Refused(422, title, { errors });
const fail = (ruleCode, message) => ({ ruleCode, severity: "Fail", courseCode: null, message });

const find = (list, key, id) => {
  const row = list.find((r) => r[key] === Number(id));
  if (!row) throw notFound();
  return row;
};
const list = (items, page = 1, pageSize = 20) => ({
  items: items.slice((page - 1) * pageSize, page * pageSize),
  page,
  pageSize,
  totalCount: items.length,
});
const nextVersion = () => String((db.version += 1));
function checkVersion(row, sent) {
  if (row.rowVersion !== sent)
    throw new Refused(409, "تغيرت البيانات في مكان آخر. أعد التحميل ثم حاول مرة أخرى");
  row.rowVersion = nextVersion();
}
function notify(userId, category, title, body, more = {}) {
  const box = (db.notifications[userId] ??= []);
  box.unshift({
    notificationId: Number(nextVersion()) + 1000,
    category,
    title,
    body,
    createdAt: NOW,
    isRead: false,
    ...more,
  });
}
const ADVISOR = 101;
const RESET_CODE = "73104";

/* ---------- who is asking ---------- */

const signedIn = ({ userId, fullName, role, mustChangePassword }) => ({
  userId,
  fullName,
  role,
  mustChangePassword,
});
const start = (user) => ({
  accessToken: `mock-access.${user.userId}.${nextVersion()}`,
  expiresInSeconds: 900,
  refreshToken: `mock-refresh.${user.userId}.${nextVersion()}`,
  user: signedIn(user),
});
const userOf = (token) => db.users.find((u) => String(u.userId) === token?.split(".")[1]);
const unauthorized = () => new Refused(401, "انتهت الجلسة. سجل الدخول مرة أخرى", { code: "SESSION_ENDED" });

/** Like IStudentScope: `me`, or a student of this advisor. Anything else is 404. */
function studentFor(user, id) {
  if (user.role === "Student") {
    if (id !== "me" && Number(id) !== user.studentId) throw notFound();
    return find(db.students, "studentId", user.studentId);
  }
  return find(db.students, "studentId", id);
}

/* ---------- shapes ---------- */

const brief = (s) => ({
  studentId: s.studentId,
  studentNumber: s.studentNumber,
  fullName: s.fullName,
  programName: s.program,
  level: s.level,
  cgpa: s.cgpa,
  isAtRisk: s.isAtRisk,
});
const requestView = (s, r) => ({
  ...r,
  items: r.courseIds.map((id) => withCourse(s, id)),
  ...pickCredits(validate(s, r.courseIds)),
  validation: validate(s, r.courseIds),
});
const pickCredits = ({ totalCredits }) => ({ totalCredits });
const periodView = (s) => ({
  ...s.period,
  ...limits(s),
  request: s.request && { requestId: s.request.requestId, status: s.request.status },
});
const limits = (s) => {
  const { minCredits, maxCredits } = validate(s, []);
  return { minCredits, maxCredits };
};
const meetingView = (m) => {
  const s = find(db.students, "studentId", m.studentId);
  return {
    ...m,
    studentName: s.fullName,
    studentNumber: s.studentNumber,
    programName: s.program,
    advisorName: db.advisor.fullName,
  };
};
const suggestedSet = (s) => {
  const items = s.suggested.map((r, i) => ({
    ...withCourse(s, course(r.code).courseId),
    kind: r.kind,
    reason: r.reason,
    priority: i + 1,
  }));
  return {
    recommendationSetId: items.length ? 88 : null,
    semester: s.period.semester,
    items,
    totalCredits: items.reduce((sum, c) => sum + c.credits, 0),
  };
};
const enrollments = (s) => {
  const items = (s.enrolled ?? []).map((id) => ({ ...withCourse(s, id), status: "Registered" }));
  return {
    semester: s.period.semester,
    items,
    totalCredits: items.reduce((sum, c) => sum + c.credits, 0),
    confirmedAt: s.request?.confirmedAt ?? null,
    history: s.history,
  };
};
const streamingView = (s) => {
  if (!s.streaming) throw notFound();
  const { choiceIds, outcome, ...rest } = s.streaming;
  const choices = choiceIds.map((id, i) => ({
    rank: i + 1,
    ...rest.programs.find((p) => p.programId === id),
    outcome: outcome ? (outcome.programId === id ? "Assigned" : "NotAssigned") : "Pending",
  }));
  return { ...rest, divisionName: s.division, cgpa: s.cgpa, choices };
};

/* ---------- rows of the change log ---------- */
const log = (s, event) => s.history.unshift({ at: NOW, event });

function draftOf(user, id) {
  const s = db.students.find((x) => x.request?.requestId === Number(id));
  if (!s || (user.role === "Student" && s.studentId !== user.studentId)) throw notFound();
  if (s.request.status !== "Draft") throw new Refused(409, "هذا الطلب لم يعد مسودة");
  return s;
}

const newPlan = (body) => {
  for (const field of ["goals", "rationale", "startDate", "targetDate"])
    if (!body[field]) throw missing(field, "هذا الحقل مطلوب");
  if (body.targetDate <= body.startDate)
    throw missing("targetDate", "تاريخ المراجعة يجب أن يكون بعد تاريخ البدء");
  if (!body.items?.length) throw missing("items", "أضف بندًا واحدًا على الأقل");
};

/* ---------- routes ---------- */

const PUBLIC = "public";
const STAFF = "staff";
const ANY = "any";

const routes = [
  [
    "POST",
    "/auth/student/login",
    PUBLIC,
    ({ body }) => {
      const user = db.users.find(
        (u) =>
          u.login.nationalId === body.nationalId &&
          u.login.studentCode &&
          u.login.studentCode === body.studentCode,
      );
      if (!user) throw new Refused(401, "بيانات الدخول غير صحيحة", { code: "LOGIN_FAILED" });
      return start(user);
    },
  ],
  [
    "POST",
    "/auth/student/code",
    PUBLIC,
    ({ body }) => {
      const s = db.students.find((x) => x.nationalId === body.nationalId && x.studentCode);
      if (!s) throw new Refused(404, "لا يوجد طالب بهذا الرقم القومي");
      return {
        name: s.fullName,
        nationalId: s.nationalId,
        studentCode: s.studentCode,
        faculty: "كلية العلوم",
        level: s.level,
        department: s.program ?? s.division,
        gender: null,
        nationality: null,
      };
    },
  ],
  [
    "POST",
    "/auth/staff/login",
    PUBLIC,
    ({ body }) => {
      const user = db.users.find(
        (u) =>
          u.login.email && u.login.email === body.email?.toLowerCase() && u.login.password === body.password,
      );
      if (!user) throw new Refused(401, "بيانات الدخول غير صحيحة", { code: "LOGIN_FAILED" });
      return start(user);
    },
  ],
  // The same answer for an unknown email, so nobody can find out who has an account.
  ["POST", "/auth/password-reset/request-code", PUBLIC, () => null],
  [
    "POST",
    "/auth/password-reset/verify-code",
    PUBLIC,
    ({ body }) => {
      if (body.code !== RESET_CODE) throw missing("code", "الكود غير صحيح");
      return null;
    },
  ],
  [
    "POST",
    "/auth/password-reset/reset",
    PUBLIC,
    ({ body }) => {
      if (body.code !== RESET_CODE) throw missing("code", "الكود غير صحيح");
      const user = db.users.find((u) => u.login.email && u.login.email === body.email);
      if (user) user.login.password = body.newPassword;
      return null;
    },
  ],
  [
    "POST",
    "/auth/refresh",
    PUBLIC,
    ({ body }) => {
      const user = userOf(body.refreshToken);
      if (!user) throw unauthorized();
      return start(user);
    },
  ],
  ["POST", "/auth/logout", ANY, () => null],
  ["GET", "/auth/me", ANY, ({ user }) => signedIn(user)],
  [
    "POST",
    "/auth/change-password",
    STAFF,
    ({ user, body }) => {
      if (body.currentPassword !== user.login.password)
        throw missing("currentPassword", "كلمة المرور الحالية غير صحيحة");
      if ((body.newPassword ?? "").length < 8)
        throw missing("newPassword", "كلمة المرور يجب ألا تقل عن 8 أحرف");
      user.login.password = body.newPassword;
      user.mustChangePassword = false;
      return start(user);
    },
  ],

  /* students */
  [
    "GET",
    "/students/:id/profile",
    ANY,
    ({ student: s, user }) => ({
      // Like the backend: null for the advisor, because with the code it opens the student's account.
      studentId: s.studentId,
      studentNumber: s.studentNumber,
      fullName: s.fullName,
      nationalId: user.role === "Student" ? s.nationalId : null,
      universityEmail: s.universityEmail,
      alternateEmail: s.alternateEmail,
      phoneNumber: s.phoneNumber,
      faculty: s.faculty,
      department: s.department,
      division: s.division,
      program: s.program,
      level: s.level,
      semester: s.period.semester,
      advisorName: db.advisor.fullName,
      standing: s.warnings.some((w) => w.status === "Active") ? "Warning" : "Good",
      isAtRisk: s.isAtRisk,
      cgpa: s.cgpa,
      earnedCredits: progressOf(s).totalEarned,
      totalCredits: progressOf(s).totalRequired,
    }),
  ],
  [
    "PUT",
    "/students/me/contact",
    ANY,
    ({ user, body }) => {
      const s = studentFor(user, "me");
      s.phoneNumber = body.phoneNumber || null;
      s.alternateEmail = body.alternateEmail || null;
      return null;
    },
  ],
  ["GET", "/students/:id/progress", ANY, ({ student }) => progressOf(student)],
  ["GET", "/students/:id/transcript", ANY, ({ student }) => student.transcript],
  ["GET", "/students/:id/study-plan", ANY, ({ student }) => planOf(student)],
  ["GET", "/students/:id/advisor", ANY, () => db.advisor],
  ["GET", "/students/:id/enrollments", ANY, ({ student }) => enrollments(student)],
  ["GET", "/students/:id/eligible-courses", ANY, ({ student }) => list(eligibleCourses(student), 1, 100)],
  ["GET", "/students/:id/recommendations/system", ANY, ({ student }) => suggestedSet(student)],
  [
    "GET",
    "/students/:id/dashboard",
    ANY,
    ({ student: s }) => ({
      fullName: s.fullName,
      level: s.level,
      programName: s.program,
      divisionName: s.division,
      cgpa: s.cgpa,
      standing: s.warnings.some((w) => w.status === "Active") ? "Warning" : "Good",
      progress: progressOf(s),
      plan: planOf(s).totals,
      registration: { ...periodView(s), selected: s.request ? requestView(s, s.request).items : [] },
      suggested: suggestedSet(s).items,
      nextMeeting:
        db.meetings
          .filter((m) => m.studentId === s.studentId && m.status === "Scheduled")
          .map(meetingView)[0] ?? null,
      lastSemester: s.transcript.terms.at(-1) ?? null,
      gpaCredits: s.transcript.summary.gpaCredits,
    }),
  ],

  /* catalogue */
  [
    "GET",
    "/courses",
    ANY,
    ({ query }) => {
      const text = (query.search ?? "").trim();
      return list(
        COURSES.filter((c) => c.name.includes(text) || c.code.includes(text)),
        Number(query.page ?? 1),
        Number(query.pageSize ?? 20),
      );
    },
  ],
  [
    "GET",
    "/courses/:id",
    ANY,
    ({ params, user }) => {
      const c = courseById(params.id);
      if (!c) throw notFound();
      const s = user.role === "Student" ? studentFor(user, "me") : null;
      const place = PLAN.find((t) => t.codes.some((code) => code.replace("*", "") === c.code));
      const passed = new Set(
        s?.transcript.terms
          .flatMap((t) => t.courses)
          .filter((x) => x.isPassed)
          .map((x) => x.code),
      );
      const open = s && eligibleCourses(s).find((x) => x.courseId === c.courseId);
      return {
        ...c,
        level: place?.level ?? null,
        term: place?.term ?? null,
        prerequisites: c.prerequisites.map((code) => ({ ...course(code), isPassed: passed.has(code) })),
        descriptionAr:
          c.code === "ر361"
            ? "استراتيجيات تصميم الخوارزميات وتحليل التعقيد، والبرمجة الديناميكية والخوارزميات الجشعة."
            : null,
        isAvailable: open ? open.isEligible : false,
        blockReason: open?.blockReason ?? null,
      };
    },
  ],

  /* registration */
  [
    "GET",
    "/registration-periods/current",
    ANY,
    ({ user, query }) => {
      const s = studentFor(user, user.role === "Student" ? "me" : query.studentId);
      return periodView(s);
    },
  ],
  [
    "POST",
    "/registration-requests",
    ANY,
    ({ user, body }) => {
      const s = studentFor(user, "me");
      if (body.periodId !== s.period.periodId || s.period.state !== "Open") {
        throw ruleBroken("لا يمكن بدء التسجيل", [fail("PERIOD_OPEN", "فترة التسجيل غير مفتوحة الآن")]);
      }
      if (s.request?.status !== "Draft") {
        // After a confirmation this is an add and drop request, which starts from the registered courses.
        s.request = {
          requestId: Number(nextVersion()) + 100,
          status: "Draft",
          courseIds: [...(s.enrolled ?? [])],
          confirmedAt: s.request?.confirmedAt ?? null,
          rowVersion: nextVersion(),
        };
        log(s, "بدأ الطالب تسجيل المقررات");
      }
      return requestView(s, s.request);
    },
  ],
  [
    "GET",
    "/registration-requests/:id",
    ANY,
    ({ user, params }) => {
      const s = db.students.find((x) => x.request?.requestId === Number(params.id));
      if (!s || (user.role === "Student" && s.studentId !== user.studentId)) throw notFound();
      return requestView(s, s.request);
    },
  ],
  [
    "PUT",
    "/registration-requests/:id/items",
    ANY,
    ({ user, params, body }) => {
      const s = draftOf(user, params.id);
      const blocked = body.courseIds.map((id) => withCourse(s, id)).find((c) => !c.isEligible);
      if (blocked) {
        throw ruleBroken(`لا يمكن تسجيل مقرر ${blocked.name} ${blocked.code}`, [
          fail("PREREQ", `${blocked.blockReason}. لم تتغير المقررات أو الساعات المختارة.`),
        ]);
      }
      checkVersion(s.request, body.rowVersion);
      s.request.courseIds = [...new Set(body.courseIds)];
      return requestView(s, s.request);
    },
  ],
  [
    "POST",
    "/registration-requests/:id/items/from-recommendation",
    ANY,
    ({ user, params, body }) => {
      const s = draftOf(user, params.id);
      checkVersion(s.request, body.rowVersion);
      const added = [];
      const skipped = [];
      for (const c of suggestedSet(s).items) {
        const next = [...s.request.courseIds, c.courseId];
        if (s.request.courseIds.includes(c.courseId))
          skipped.push({ courseCode: c.code, reason: "موجود في المسودة" });
        else if (validate(s, next).totalCredits > limits(s).maxCredits)
          skipped.push({ courseCode: c.code, reason: "يتجاوز الحد الأقصى للساعات" });
        else {
          s.request.courseIds = next;
          added.push(c.code);
        }
      }
      log(s, "أضاف الطالب الخطة المقترحة كاملة إلى التسجيل");
      return { ...requestView(s, s.request), added, skipped };
    },
  ],
  [
    "POST",
    "/registration-requests/:id/validate",
    ANY,
    ({ user, params }) => {
      const s = draftOf(user, params.id);
      return validate(s, s.request.courseIds);
    },
  ],
  [
    "POST",
    "/registration-requests/:id/confirm",
    ANY,
    ({ user, params, body }) => {
      const s = draftOf(user, params.id);
      const check = validate(s, s.request.courseIds);
      if (!check.canConfirm)
        throw ruleBroken(
          "لا يمكن تأكيد التسجيل",
          check.results.filter((r) => r.severity === "Fail"),
        );
      checkVersion(s.request, body.rowVersion);
      s.request.status = "Confirmed";
      s.request.confirmedAt = NOW;
      s.enrolled = [...s.request.courseIds];
      log(s, "تم تأكيد التسجيل");
      notify(
        s.studentId,
        "Registration",
        "تم تأكيد التسجيل",
        `تم تسجيل ${s.enrolled.length} مقررات بإجمالي ${check.totalCredits} ساعة.`,
      );
      return requestView(s, s.request);
    },
  ],
  [
    "POST",
    "/registration-requests/:id/cancel",
    ANY,
    ({ user, params }) => {
      const s = draftOf(user, params.id);
      // Cancelling an edit leaves the confirmed registration as it was.
      s.request = s.enrolled ? { ...s.request, status: "Confirmed", courseIds: [...s.enrolled] } : null;
      return null;
    },
  ],

  /* streaming */
  ["GET", "/streaming/me", ANY, ({ user }) => streamingView(studentFor(user, "me"))],
  [
    "PUT",
    "/streaming/me/choices",
    ANY,
    ({ user, body }) => {
      const s = studentFor(user, "me");
      if (!s.streaming) throw notFound();
      const ids = body.programIds ?? [];
      const known = new Set(s.streaming.programs.map((p) => p.programId));
      if (s.streaming.state !== "Open")
        throw ruleBroken("تم قفل الرغبات", [fail("STREAMING_CLOSED", "لا يمكن تعديل الرغبات الآن")]);
      // The team's rule: every possible choice is ranked, up to the most the period allows.
      const required = Math.min(known.size, s.streaming.maxChoices);
      if (ids.length !== required)
        throw ruleBroken("قائمة الرغبات ناقصة", [
          fail("STREAMING_INCOMPLETE", `يجب ترتيب كل الرغبات المتاحة (${required}) قبل الإرسال`),
        ]);
      if (
        ids.length > s.streaming.maxChoices ||
        new Set(ids).size !== ids.length ||
        ids.some((id) => !known.has(id))
      ) {
        throw ruleBroken("قائمة الرغبات غير صالحة", [
          fail("STREAMING_CHOICES", "راجع عدد الرغبات وعدم تكرارها وأنها من برامج الشعبة"),
        ]);
      }
      s.streaming.choiceIds = ids;
      return streamingView(s);
    },
  ],
  [
    "GET",
    "/advisor/streaming-cases",
    STAFF,
    () =>
      list(
        db.streamingCases.map((c) => ({
          ...c,
          fullName: find(db.students, "studentId", c.studentId).fullName,
        })),
      ),
  ],
  [
    "POST",
    "/advisor/streaming-cases/:id/notify",
    STAFF,
    ({ params }) => {
      const one = find(db.streamingCases, "studentId", params.id);
      if (!one.notifiedAt) {
        one.notifiedAt = NOW;
        notify(
          one.studentId,
          "Streaming",
          "توجيه بخصوص التشعيب",
          "يرجى مراجعة مجلس الكلية أو شئون الطلبة بخصوص التشعيب.",
        );
      }
      return null;
    },
  ],

  /* follow-up */
  ["GET", "/risks", ANY, ({ user, query }) => list(studentFor(user, query.studentId).risks)],
  ["GET", "/warnings", ANY, ({ user, query }) => list(studentFor(user, query.studentId).warnings)],
  [
    "GET",
    "/improvement-plans",
    ANY,
    ({ user, query }) => {
      const s = studentFor(user, query.studentId);
      return { ...list(s.plans), ...(user.role !== "Student" && { suggestions: s.suggestions ?? [] }) };
    },
  ],
  [
    "POST",
    "/improvement-plans",
    STAFF,
    ({ user, body }) => {
      const s = studentFor(user, body.studentId);
      if (!body.riskId && !body.warningId) {
        throw ruleBroken("لا يمكن إنشاء الخطة", [
          fail("PLAN_NEEDS_CASE", "خطة التحسين تحتاج إلى خطر أو إنذار مسجل"),
        ]);
      }
      newPlan(body);
      const plan = {
        planId: Number(nextVersion()) + 10,
        status: "Active",
        advisorName: db.advisor.fullName,
        studentId: s.studentId,
        goals: body.goals,
        rationale: body.rationale,
        startDate: body.startDate,
        targetDate: body.targetDate,
        items: body.items,
        rowVersion: nextVersion(),
      };
      s.plans.unshift(plan);
      notify(
        s.studentId,
        "ImprovementPlan",
        "خطة تحسين من المرشد الأكاديمي",
        `وضع ${db.advisor.fullName} خطة تحسين لك. راجع الأهداف والبنود المطلوبة.`,
      );
      return plan;
    },
  ],
  [
    "PUT",
    "/improvement-plans/:id",
    STAFF,
    ({ params, body }) => {
      const plan = find(
        db.students.flatMap((s) => s.plans),
        "planId",
        params.id,
      );
      newPlan(body);
      checkVersion(plan, body.rowVersion);
      const { goals, rationale, startDate, targetDate, items } = body;
      return Object.assign(plan, { goals, rationale, startDate, targetDate, items });
    },
  ],
  [
    "POST",
    "/improvement-plans/:id/close",
    STAFF,
    ({ params, body }) => {
      const plan = find(
        db.students.flatMap((s) => s.plans),
        "planId",
        params.id,
      );
      checkVersion(plan, body.rowVersion);
      return Object.assign(plan, { status: body.status, outcomeNote: body.outcomeNote ?? null });
    },
  ],
  [
    "PUT",
    "/improvement-plans/:id/outcome",
    STAFF,
    ({ params, body }) => {
      const plan = find(
        db.students.flatMap((s) => s.plans),
        "planId",
        params.id,
      );
      if (plan.status === "Active") {
        throw ruleBroken("لا يمكن تعديل نتيجة الخطة", [
          fail("PLAN_NOT_CLOSED", "تُعدَّل النتيجة بعد إغلاق الخطة فقط"),
        ]);
      }
      checkVersion(plan, body.rowVersion);
      return Object.assign(plan, {
        status: body.status,
        outcomeNote: body.outcomeNote ?? null,
      });
    },
  ],
  [
    "GET",
    "/meetings",
    ANY,
    ({ user }) =>
      list(
        db.meetings.filter((m) => user.role !== "Student" || m.studentId === user.studentId).map(meetingView),
        1,
        100,
      ),
  ],
  [
    "GET",
    "/meetings/:id",
    ANY,
    ({ user, params }) => {
      const m = find(db.meetings, "meetingId", params.id);
      if (user.role === "Student" && m.studentId !== user.studentId) throw notFound();
      return meetingView(m);
    },
  ],
  [
    "POST",
    "/meetings",
    ANY,
    ({ user, body }) => {
      if (!body.topic?.trim()) throw missing("topic", "اكتب موضوع الاجتماع");
      const mine = user.role === "Student";
      const s = studentFor(user, mine ? "me" : body.studentId);
      const m = {
        meetingId: Number(nextVersion()) + 100,
        studentId: s.studentId,
        status: mine ? "Requested" : "Scheduled",
        topic: body.topic.trim(),
        studentNote: body.studentNote || null,
        requestedAt: NOW,
        mode: "InPerson",
        scheduledAt: null,
        location: null,
        cancelReason: null,
        advisorNote: null,
        rowVersion: nextVersion(),
      };
      if (!mine) Object.assign(m, place(body));
      db.meetings.unshift(m);
      if (mine)
        notify(ADVISOR, "Meeting", "طلب لقاء جديد", `طلب لقاء من ${s.fullName} بعنوان: ${m.topic}.`, {
          meetingId: m.meetingId,
        });
      else
        notify(
          s.studentId,
          "Meeting",
          "موعد لقاء إرشادي",
          `حدد ${db.advisor.fullName} لقاءً معك بعنوان: ${m.topic}.`,
        );
      return meetingView(m);
    },
  ],
  [
    "PUT",
    "/meetings/:id/schedule",
    STAFF,
    ({ params, body }) => {
      const m = find(db.meetings, "meetingId", params.id);
      const when = place(body);
      checkVersion(m, body.rowVersion);
      Object.assign(m, when, { status: "Scheduled" });
      notify(m.studentId, "Meeting", "تم تحديد موعد اللقاء", `${m.topic} · ${m.location}`);
      return meetingView(m);
    },
  ],
  [
    "PUT",
    "/meetings/:id/complete",
    STAFF,
    ({ params, body }) => {
      const m = find(db.meetings, "meetingId", params.id);
      checkVersion(m, body.rowVersion);
      m.status = "Completed";
      return meetingView(m);
    },
  ],
  [
    "PUT",
    "/meetings/:id/no-show",
    STAFF,
    ({ params, body }) => {
      const m = find(db.meetings, "meetingId", params.id);
      checkVersion(m, body.rowVersion);
      m.status = "NoShow";
      return meetingView(m);
    },
  ],
  [
    "POST",
    "/meetings/:id/cancel",
    ANY,
    ({ user, params, body }) => {
      const m = find(db.meetings, "meetingId", params.id);
      if (user.role === "Student" && m.studentId !== user.studentId) throw notFound();
      if (!body.reason?.trim()) throw missing("reason", "اكتب السبب");
      checkVersion(m, body.rowVersion);
      Object.assign(m, { status: "Cancelled", cancelReason: body.reason.trim() });
      if (user.role !== "Student")
        notify(m.studentId, "Meeting", "تم إلغاء اللقاء", `${m.topic} · السبب: ${m.cancelReason}`);
      return meetingView(m);
    },
  ],
  [
    "GET",
    "/notes",
    ANY,
    ({ user, query }) =>
      list(
        db.notes.filter(
          (n) =>
            n.studentId === studentFor(user, query.studentId).studentId &&
            (user.role !== "Student" || n.isShared),
        ),
      ),
  ],
  [
    "POST",
    "/notes",
    STAFF,
    ({ user, body }) => {
      if (!body.text?.trim()) throw missing("text", "اكتب الملاحظة");
      const note = {
        noteId: Number(nextVersion()),
        meetingId: body.meetingId ?? null,
        studentId: studentFor(user, body.studentId).studentId,
        text: body.text.trim(),
        createdAt: NOW,
        isShared: false,
      };
      db.notes.unshift(note);
      return note;
    },
  ],

  /* advisor */
  [
    "GET",
    "/advisor/dashboard",
    STAFF,
    () => {
      const waiting = db.streamingCases.filter((c) => !c.notifiedAt);
      const alert = (type, title, text, more) => ({ type, title, text, ...more });
      const noPlan = db.students.filter(
        (s) => s.warnings.length && !s.plans.some((p) => p.status === "Active"),
      );
      const requested = db.meetings.filter((m) => m.status === "Requested").map(meetingView);
      const upcoming = db.meetings.filter((m) => m.status === "Scheduled").map(meetingView);
      return {
        semester: { semesterId: 5, term: "First", academicYear: "2026/2027" },
        stats: {
          students: db.students.length,
          newRegistrations: 3,
          atRisk: db.students.filter((s) => s.isAtRisk).length,
          upcomingMeetings: upcoming.length,
        },
        upcomingMeetings: upcoming,
        alerts: [
          ...noPlan.map((s) =>
            alert("Warning", "معدل تراكمي أقل من 1.00", `${s.fullName} · إنذار أول وبدون خطة تحسين`, {
              studentId: s.studentId,
            }),
          ),
          ...waiting.map((c) =>
            alert(
              "Streaming",
              "حالة تشعيب تحتاج إلى توجيه",
              `${find(db.students, "studentId", c.studentId).fullName} · لم تتوفر سعة في رغباته المسجلة`,
              { studentId: c.studentId },
            ),
          ),
          ...requested.map((m) =>
            alert("Meeting", "طلب لقاء جديد", `${m.studentName} · بانتظار تحديد الموعد أو الرفض`, {
              meetingId: m.meetingId,
            }),
          ),
        ],
        followUp: db.students.filter((s) => s.isAtRisk).map(brief),
        recentRegistrations: [
          {
            ...brief(db.students[0]),
            updatedAt: "2026-09-15T08:20:00Z",
            status: db.students[0].request?.status ?? "NotStarted",
          },
          { ...brief(db.students[6]), updatedAt: "2026-09-15T07:00:00Z", status: "Confirmed" },
          { ...brief(db.students[5]), updatedAt: "2026-09-14T09:00:00Z", status: "Draft" },
        ],
      };
    },
  ],
  [
    "GET",
    "/advisor/students",
    STAFF,
    ({ query }) => {
      const text = (query.search ?? "").trim();
      const rows = db.students.filter(
        (s) =>
          (s.fullName.includes(text) || s.studentNumber.includes(text)) &&
          (!query.level || s.level === Number(query.level)) &&
          (!query.program || s.program === query.program) &&
          (!query.isAtRisk || String(s.isAtRisk) === query.isAtRisk),
      );
      return {
        ...list(rows.map(brief), Number(query.page ?? 1), Number(query.pageSize ?? 20)),
        programs: [...new Set(db.students.map((s) => s.program).filter(Boolean))],
      };
    },
  ],
  ["GET", "/advisor/profile", STAFF, () => db.advisor],
  [
    "PUT",
    "/advisor/profile",
    STAFF,
    ({ body }) => {
      db.advisor.phoneNumber = body.phoneNumber || null;
      return db.advisor;
    },
  ],

  /* notifications */
  [
    "GET",
    "/notifications",
    ANY,
    ({ user, query }) => {
      const all = db.notifications[user.userId] ?? [];
      return {
        ...list(
          query.isRead === undefined ? all : all.filter((n) => String(n.isRead) === query.isRead),
          1,
          50,
        ),
        unreadCount: all.filter((n) => !n.isRead).length,
      };
    },
  ],
  [
    "POST",
    "/notifications/mark-all-read",
    ANY,
    ({ user }) => {
      (db.notifications[user.userId] ?? []).forEach((n) => (n.isRead = true));
      return null;
    },
  ],
  [
    "POST",
    "/notifications/:id/mark-read",
    ANY,
    ({ user, params }) => {
      find(db.notifications[user.userId] ?? [], "notificationId", params.id).isRead = true;
      return null;
    },
  ],
  [
    "GET",
    "/notifications/preferences",
    ANY,
    ({ user }) => (db.preferences[user.userId] ??= { emailEnabled: true }),
  ],
  [
    "PUT",
    "/notifications/preferences",
    ANY,
    ({ user, body }) => (db.preferences[user.userId] = { emailEnabled: Boolean(body.emailEnabled) }),
  ],
].map(([method, path, access, handle]) => ({
  method,
  access,
  handle,
  forStudent: path.startsWith("/students/:id"),
  pattern: new RegExp(`^${path.replace(/:(\w+)/g, "(?<$1>[^/]+)")}$`),
}));

function place({ scheduledAt, location }) {
  if (!scheduledAt) throw missing("scheduledAt", "حدد التاريخ والوقت");
  if (!location?.trim()) throw missing("location", "حدد المكان");
  return { scheduledAt, location: location.trim() };
}

function respond(config) {
  const url = new URL(config.url, "http://mock");
  const query = { ...Object.fromEntries(url.searchParams), ...clean(config.params) };
  const method = config.method.toUpperCase();
  for (const route of routes) {
    const match = route.method === method && route.pattern.exec(url.pathname);
    if (!match) continue;
    const user = userOf(String(config.headers.Authorization ?? "").replace("Bearer ", ""));
    if (route.access !== PUBLIC) {
      if (!user) throw unauthorized();
      if (user.mustChangePassword && !url.pathname.startsWith("/auth/")) {
        throw new Refused(403, "غيّر كلمة المرور المؤقتة أولًا", { code: "PASSWORD_CHANGE_REQUIRED" });
      }
      if (route.access === STAFF && user.role === "Student")
        throw new Refused(403, "غير مصرح لك بهذا الإجراء");
    }
    const params = match.groups ?? {};
    const student = route.forStudent ? studentFor(user, params.id) : null;
    return route.handle({ params, query, user, student, body: config.data ? JSON.parse(config.data) : {} });
  }
  throw notFound();
}

const clean = (params = {}) =>
  Object.fromEntries(
    Object.entries(params ?? {})
      .filter(([, v]) => v !== undefined && v !== null && v !== "")
      .map(([k, v]) => [k, String(v)]),
  );

/** The axios adapter. */
export async function answer(config) {
  // A real answer never comes in the same tick, and pages must cope with that.
  await new Promise((resolve) => setTimeout(resolve, import.meta.env.MODE === "test" ? 0 : 200));
  try {
    const data = respond(config);
    return { status: data === null ? 204 : 200, data: structuredClone(data), headers: {}, config };
  } catch (error) {
    if (!(error instanceof Refused)) throw error;
    throw new AxiosError(error.message, String(error.status), config, null, {
      status: error.status,
      data: error.body,
      headers: {},
      config,
    });
  }
}
