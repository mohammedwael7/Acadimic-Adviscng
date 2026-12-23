const FALLBACK = {
  0: "تعذر الاتصال بالخادم. تأكد من الاتصال بالإنترنت ثم حاول مرة أخرى",
  400: "البيانات المدخلة غير صحيحة",
  401: "انتهت الجلسة. سجل الدخول مرة أخرى",
  403: "غير مصرح لك بهذا الإجراء",
  404: "البيانات المطلوبة غير موجودة",
  409: "تغيرت البيانات في مكان آخر. أعد التحميل ثم حاول مرة أخرى",
  422: "لا يمكن تنفيذ الطلب حسب قواعد اللائحة",
  429: "محاولات كثيرة. انتظر دقيقة ثم حاول مرة أخرى",
};
const ARABIC = /[\u0600-\u06FF]/;

/** Every failed call rejects with this, so pages never read an axios error. */
export class ApiError extends Error {
  constructor(status, problem) {
    const trace = problem.traceId ? ` (رقم المتابعة: ${problem.traceId})` : "";
    // The framework writes some titles in English, and those are not for the user.
    super(
      ARABIC.test(problem.title ?? "") ? problem.title : (FALLBACK[status] ?? `حدث خطأ غير متوقع${trace}`),
    );
    this.name = "ApiError";
    this.status = status;
    this.code = problem.code;
    this.traceId = problem.traceId;
    const errors = Array.isArray(problem.errors) ? problem.errors : [];
    /** 400: { fieldName: message } */
    this.fields = Object.fromEntries(errors.filter((e) => e.field).map((e) => [e.field, e.message]));
    /** 422: [{ ruleCode, severity, message }] */
    this.rules = errors.filter((e) => e.ruleCode);
  }
}

export function toApiError(error) {
  if (error instanceof ApiError) return error;
  const body = error.response?.data;
  return new ApiError(error.response?.status ?? 0, body && typeof body === "object" ? body : {});
}
