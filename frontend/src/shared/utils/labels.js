import { creditsText } from "./format";

/** The API sends English enum names. This file is the only place that turns them into Arabic. */
const label = (text, type = "muted") => ({ text, type });

export const STANDING = {
  Good: label("منتظم", "success"),
  Warning: label("إنذار أكاديمي", "warning"),
  Probation: label("مراقبة أكاديمية", "error"),
};
/** The standing is published together with the average, so a new student has none yet. */
export const standingBadge = (standing) => STANDING[standing] ?? label("لم تُعلن بعد");
export const riskBadge = (isAtRisk) =>
  isAtRisk ? label("معرّض للتعثر", "error") : label("منتظم", "success");

export const PLAN_STATUS = {
  Passed: label("مجتازة", "success"),
  InProgress: label("قيد الدراسة", "info"),
  Remaining: label("متبقية"),
  Failed: label("راسب", "error"),
};

export const COURSE_KIND = {
  Mandatory: label("إجباري", "brand"),
  Elective: label("اختياري", "info"),
  Retake: label("إعادة", "warning"),
  Prerequisite: label("متطلب سابق", "brand"),
  Summer: label("صيفي", "info"),
  Improvement: label("خطة التحسين", "info"),
};

export const REQUEST_STATUS = {
  NotStarted: label("لم يبدأ"),
  Draft: label("مسودة"),
  Confirmed: label("مؤكد", "success"),
  Cancelled: label("ملغي"),
};

export const MEETING_STATUS = {
  Requested: label("بانتظار الرد", "warning"),
  Scheduled: label("مجدول", "success"),
  Completed: label("مكتمل"),
  Cancelled: label("ملغي", "error"),
  NoShow: label("لم يحضر", "warning"),
};
export const MEETING_MODE = { InPerson: "حضوري", Online: "عن بُعد" };

export const RISK_TYPE = {
  LowCgpa: "انخفاض المعدل التراكمي",
  WarningStatus: "إنذار أكاديمي نشط",
  RepeatedFailure: "تكرار الرسوب في مقرر",
  MissingPrereq: "متطلب سابق ناقص",
  BehindPlan: "تأخر عن الخطة الدراسية",
  LowMidterm: "انخفاض درجات منتصف الفصل",
  HighAbsence: "ارتفاع نسبة الغياب",
  DismissalRisk: "خطر الفصل من الكلية",
};
export const RISK_SEVERITY = {
  High: label("شدة عالية", "error"),
  Medium: label("شدة متوسطة", "warning"),
  Low: label("شدة منخفضة"),
};
export const RISK_STATUS = {
  New: label("جديد", "info"),
  Ongoing: label("مستمر", "warning"),
  Escalated: label("متصاعد", "error"),
  Resolved: label("تم الحل", "success"),
};
export const WARNING_STATUS = {
  Active: label("نشط", "warning"),
  Resolved: label("منتهي", "success"),
  Cancelled: label("ملغي"),
};
export const warningNumber = (n) => ({ 1: "الأول", 2: "الثاني" })[n] ?? String(n);

export const PLAN_STATE = {
  Active: label("نشطة", "success"),
  Completed: label("مكتملة"),
  Cancelled: label("ملغاة"),
};

export const STREAMING_REASON = {
  ChoicesExhausted: "لا توجد سعة في أي رغبة مسجلة",
  Tie: "تساوٍ في الرغبة والمعدل التراكمي",
};

/** The name of one item of an improvement plan. */
export function planItemTitle({ actionType, courseName, courseCode, targetCredits, title }) {
  const course = `${courseName} ${courseCode}`;
  switch (actionType) {
    case "RepeatCourse":
      return `إعادة مقرر: ${course}`;
    case "PrioritizePrereq":
      return `تقديم متطلب: ${course}`;
    case "SummerCourse":
      return `مقرر صيفي: ${course}`;
    case "AdjustLoad":
      return targetCredits ? `تعديل العبء إلى ${creditsText(targetCredits)}` : `تعديل العبء: ${course}`;
    case "OptionalMeeting":
      return "لقاء مع المرشد (اختياري)";
    default:
      return title ?? "بند آخر";
  }
}
