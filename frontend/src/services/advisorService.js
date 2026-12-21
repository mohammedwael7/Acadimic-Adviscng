import studentsData from "../data/advisorStudents.json";

// دلوقتي: JSON محلي. لما الباك إند يجهز بدّلي المحتوى بالـ fetch اللي في الكومنت.
export const getAdvisorStudents = async () => {
  return studentsData.students;

  // const res = await fetch("/api/v1/advisor/students", {
  //   headers: { Authorization: `Bearer ${localStorage.getItem("token")}` },
  // });
  // const data = await res.json();
  // return data.students;
};

export const getAdvisorStudentById = async (id) => {
  const students = await getAdvisorStudents();
  return students.find((s) => String(s.studentId) === String(id)) ?? null;

  // const res = await fetch(`/api/v1/advisor/students/${id}`);
  // return res.json();
};

const DAY = 24 * 60 * 60 * 1000;

// لوحة التحكم بتتحسب من نفس قايمة الطلاب (مفيش ملف داتا منفصل)
export const getAdvisorDashboard = async () => {
  const { meta, students } = studentsData;

  // تاريخ "النهارده" للداتا التجريبية. مع الباك الحقيقي استخدمي: new Date().getTime()
  const now = new Date(meta.asOf).getTime();

  const submittedLast7Days = students.filter((s) => {
    const at = s.registration?.submittedAt;
    if (!at) return false;
    const diff = now - new Date(at).getTime();
    return diff >= 0 && diff <= 7 * DAY;
  });

  const meetings = students
    .filter((s) => s.nextMeeting && new Date(s.nextMeeting.at).getTime() >= now)
    .map((s) => ({
      id: s.studentId,
      studentId: s.studentId,
      studentName: s.fullNameAr,
      at: s.nextMeeting.at,
      status: s.nextMeeting.status,
    }))
    .sort((a, b) => new Date(a.at) - new Date(b.at));

  const upcomingMeetings = meetings.filter(
    (m) => new Date(m.at).getTime() <= now + 7 * DAY
  );

  const alertOf = (s, tone, title, note) => ({
    id: `${title}-${s.studentId}`,
    tone,
    title,
    studentId: s.studentId,
    studentName: s.fullNameAr,
    note,
  });

  const atRisk = students.filter((s) => s.academicStanding === "WARNING");

  const danger = atRisk.map((s) => alertOf(s, "danger", "تعثر أكاديمي", "متابعة مطلوبة"));
  const plan = students
    .filter((s) => s.academicStanding !== "WARNING" && s.strugglingCourses?.length)
    .map((s) => alertOf(s, "info", "خطة تحسين قيد المراجعة", "تحديث المتابعة"));
  const registration = students
    .filter((s) => s.registration?.status === "submitted")
    .map((s) => alertOf(s, "info", "طلب تسجيل للمتابعة", "مراجعة الطلب مع الطالب"));

  // نوعي التنبيهات الزرقا بالتبادل علشان الاتنين يظهروا
  const info = [];
  for (let i = 0; i < Math.max(plan.length, registration.length); i++) {
    if (plan[i]) info.push(plan[i]);
    if (registration[i]) info.push(registration[i]);
  }

  // تنبيه أحمر وبعده أزرق بالتبادل
  const alerts = [];
  for (let i = 0; i < Math.max(danger.length, info.length); i++) {
    if (danger[i]) alerts.push(danger[i]);
    if (info[i]) alerts.push(info[i]);
  }

  const atRiskStudents = atRisk.map((s) => ({
    studentId: s.studentId,
    name: s.fullNameAr,
    studentNumber: s.studentNumber,
    program: s.program.nameAr,
    level: s.academicLevel,
    gpa: s.cumulativeGpa,
    standing: s.academicStanding,
  }));

  // آخر نشاط في التسجيل: الأحدث أولًا
  const recentRegistrations = students
    .filter((s) => s.registration?.history?.length)
    .map((s) => {
      const h = s.registration.history;
      const updatedAt = h.reduce((a, b) => (new Date(b.at) > new Date(a) ? b.at : a), h[0].at);
      const wasUpdated = h.some((x) => x.type === "add");
      return {
        studentId: s.studentId,
        name: s.fullNameAr,
        studentNumber: s.studentNumber,
        program: s.program.nameAr,
        level: s.academicLevel,
        updatedAt,
        state: wasUpdated ? "updated" : s.registration.status,
      };
    })
    .filter((r) => new Date(r.updatedAt).getTime() <= now)
    .sort((a, b) => new Date(b.updatedAt) - new Date(a.updatedAt))
    .slice(0, 5);

  return {
    advisorName: meta.advisorName,
    term: meta.term,
    stats: {
      assignedStudents: students.length,
      newRegistrations: submittedLast7Days.length,
      atRisk: atRisk.length,
      upcomingMeetings: upcomingMeetings.length,
    },
    meetings,
    alerts,
    atRiskStudents,
    recentRegistrations,
  };

  // لما الباك إند يجهز:
  // const res = await fetch("/api/v1/advisor/dashboard");
  // return res.json();
};