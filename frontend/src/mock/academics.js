import { course, courseById } from "./catalog";

/**
 * Just enough of the rules for the demo screens to react. The real rules live in the backend only, and no page may
 * calculate them.
 */

// Article 9
const REQUIRED = { UNIV: 8, COLL: 30, MAJOR: 108 };
const NAME = { UNIV: "متطلبات الجامعة", COLL: "متطلبات الكلية", MAJOR: "متطلبات التخصص" };

const results = (s) => s.transcript.terms.flatMap((t) => t.courses);
const passedCodes = (s) =>
  new Set(
    results(s)
      .filter((c) => c.isPassed)
      .map((c) => c.code),
  );
const sum = (courses) => courses.reduce((all, c) => all + c.credits, 0);

/** In the shape of the backend. It cannot check the training yet, so it never says that a student may graduate. */
export function progressOf(s) {
  const categories = Object.entries(REQUIRED).map(([code, required]) => ({
    code,
    nameAr: NAME[code],
    required,
    earned: s.earned[code],
  }));
  const totalEarned = categories.reduce((all, c) => all + c.earned, 0);
  return {
    totalRequired: 146,
    totalEarned,
    percent: Number(((totalEarned / 146) * 100).toFixed(2)),
    categories,
    trainingCompleted: null,
    eligibleToGraduate: false,
  };
}

/** A course as this student sees it: the reason it is in the lists, or the reason it is blocked. */
export function withCourse(s, id) {
  const c = courseById(id);
  const passed = passedCodes(s);
  // Only Ahmed has full results in the demo, so for the others the failed list decides.
  const blockedBy = c.prerequisites.find((code) =>
    passed.size ? !passed.has(code) : s.failed.includes(code),
  );
  const known = s.suggested.find((r) => r.code === c.code);
  return {
    ...c,
    kind: known?.kind ?? (s.failed.includes(c.code) ? "Retake" : "Elective"),
    reason: known?.reason ?? (s.failed.includes(c.code) ? "لم يتم اجتيازه في الفصل الثاني" : null),
    isEligible: !blockedBy,
    blockReason: blockedBy ? `المتطلب السابق ${course(blockedBy).name} ${blockedBy} لم يُجتز بعد` : null,
  };
}

export const eligibleCourses = (s) =>
  [...new Set([...s.suggested.map((r) => r.code), ...s.available])].map((code) =>
    withCourse(s, course(code).courseId),
  );

export function validate(s, courseIds) {
  const totalCredits = sum(courseIds.map(courseById));
  const summer = s.period.type === "Summer";
  const maxCredits = summer ? 6 : s.cgpa < 1 ? 14 : 19;
  const minCredits = summer ? 0 : 14;
  const results = [];
  const add = (ruleCode, severity, message) =>
    results.push({ ruleCode, severity, courseCode: null, message });

  if (summer) add("SUMMER_ELIGIBLE", "Pass", "الأهلية للفصل الصيفي مستوفاة.");
  add("PREREQ", "Pass", "المتطلبات السابقة للمقررات المختارة مستوفاة.");
  add("DUPLICATE", "Pass", "لا يوجد مقرر مكرر.");
  if (totalCredits > maxCredits)
    add("CREDIT_MAX", "Fail", `الساعات المختارة ${totalCredits}، والحد الأقصى ${maxCredits} ساعة.`);
  else if (totalCredits < minCredits)
    add("CREDIT_MIN", "Fail", `الساعات المختارة ${totalCredits}، والحد الأدنى ${minCredits} ساعة.`);
  else
    add(
      "CREDIT_MAX",
      "Pass",
      summer
        ? `الساعات في حدود ${maxCredits} ساعات معتمدة (مادة 6).`
        : `العبء الدراسي ضمن الحد المسموح (${minCredits}–${maxCredits} ساعة).`,
    );

  return {
    canConfirm: courseIds.length > 0 && !results.some((r) => r.severity === "Fail"),
    totalCredits,
    minCredits,
    maxCredits,
    results,
  };
}
