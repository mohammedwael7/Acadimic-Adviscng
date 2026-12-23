import { expect, test } from "vitest";
import { toApiError } from "./errors";

const failed = (status, data = {}) => ({ response: { status, data } });

test("reads the Arabic title, the code and the trace id of a ProblemDetails", () => {
  const error = toApiError(
    failed(401, { title: "بيانات الدخول غير صحيحة", code: "LOGIN_FAILED", traceId: "t-1" }),
  );
  expect(error).toMatchObject({
    status: 401,
    message: "بيانات الدخول غير صحيحة",
    code: "LOGIN_FAILED",
    traceId: "t-1",
  });
});

test("splits field errors from rule results", () => {
  const bad = toApiError(failed(400, { errors: [{ field: "nationalId", message: "مطلوب" }] }));
  expect(bad.fields).toEqual({ nationalId: "مطلوب" });
  expect(bad.rules).toEqual([]);

  const rule = { ruleCode: "CREDIT_MAX", severity: "Fail", message: "العبء 20 ساعة" };
  const refused = toApiError(failed(422, { title: "لا يمكن تأكيد التسجيل", errors: [rule] }));
  expect(refused.rules).toEqual([rule]);
});

test("never shows an English server title", () => {
  expect(toApiError(failed(403, { title: "Forbidden" })).message).toBe("غير مصرح لك بهذا الإجراء");
  expect(toApiError(failed(429)).message).toContain("محاولات كثيرة");
  expect(toApiError(failed(500, { title: "Oops", traceId: "abc" })).message).toContain("abc");
});

test("explains a server that cannot be reached", () => {
  const error = toApiError(new Error("Network Error"));
  expect(error.status).toBe(0);
  expect(error.message).toContain("تعذر الاتصال بالخادم");
});

test("keeps an ApiError as it is", () => {
  const error = toApiError(failed(404));
  expect(toApiError(error)).toBe(error);
});
