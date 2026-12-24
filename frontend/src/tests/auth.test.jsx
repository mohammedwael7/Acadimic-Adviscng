import { screen, waitFor } from "@testing-library/react";
import { beforeEach, expect, test } from "vitest";
import { reset } from "../mock/db";
import * as session from "../shared/api/session";
import { DEMO, address, heading, open, openAs } from "../test/app";

beforeEach(reset);

const press = (user, name) => user.click(screen.getByRole("button", { name }));

test("a student signs in with the national id and the student code", async () => {
  const user = open("/");
  await user.type(screen.getByLabelText("الرقم القومي"), DEMO.student.nationalId);
  await user.type(screen.getByLabelText("كود الطالب"), DEMO.student.studentCode);
  await press(user, "تسجيل الدخول");
  await heading("الرئيسية");
  expect(address()).toBe("/dashboard");
});

test("the student form checks the 14 digits before it asks the server", async () => {
  const user = open("/");
  await user.type(screen.getByLabelText("الرقم القومي"), "123abc");
  await press(user, "تسجيل الدخول");
  expect(screen.getByLabelText("الرقم القومي")).toHaveValue("123");
  expect(screen.getByText("الرقم القومي يجب أن يتكون من 14 رقمًا")).toBeVisible();
  expect(screen.getByText("من فضلك أدخل كود الطالب")).toBeVisible();
});

test("staff sign in with the university email and a password", async () => {
  const user = open("/advisor/login");
  await user.type(screen.getByLabelText("البريد الالكتروني الجامعي"), DEMO.advisor.email);
  await user.type(screen.getByLabelText("كلمة المرور"), "wrong");
  await press(user, "تسجيل الدخول");
  expect(await screen.findByText("بيانات الدخول غير صحيحة")).toBeVisible();

  await user.clear(screen.getByLabelText("كلمة المرور"));
  await user.type(screen.getByLabelText("كلمة المرور"), DEMO.advisor.password);
  await press(user, "تسجيل الدخول");
  await heading("لوحة التحكم");
});

test("a temporary password must be changed before anything else", async () => {
  const user = await openAs(DEMO.newAdvisor, "/advisor/students");
  await heading("تغيير كلمة المرور");
  await user.type(screen.getByLabelText("كلمة المرور الحالية"), DEMO.newAdvisor.password);
  await user.type(screen.getByLabelText("كلمة المرور الجديدة"), "Better-123");
  await user.type(screen.getByLabelText("تأكيد كلمة المرور الجديدة"), "Other-1234");
  await press(user, "حفظ كلمة المرور");
  expect(screen.getByText("كلمتا المرور غير متطابقتين")).toBeVisible();

  await user.clear(screen.getByLabelText("تأكيد كلمة المرور الجديدة"));
  await user.type(screen.getByLabelText("تأكيد كلمة المرور الجديدة"), "Better-123");
  await press(user, "حفظ كلمة المرور");
  await heading("لوحة التحكم");
});

test("a private page asks for sign-in, then comes back to it", async () => {
  const user = open("/transcript");
  expect(address()).toBe("/");
  await user.type(screen.getByLabelText("الرقم القومي"), DEMO.student.nationalId);
  await user.type(screen.getByLabelText("كود الطالب"), DEMO.student.studentCode);
  await press(user, "تسجيل الدخول");
  await heading("السجل الأكاديمي");
});

test("each role stays in its own pages", async () => {
  await openAs(DEMO.student, "/advisor/students");
  await heading("الرئيسية");
  expect(address()).toBe("/dashboard");
});

test("a role without screens yet is told so, and is not let in", async () => {
  session.save({
    accessToken: "a",
    refreshToken: "r",
    user: { userId: 9, fullName: "منسق", role: "ProgramCoordinator" },
  });
  open("/dashboard");
  await heading("هذه البوابة غير متاحة بعد");
});

test("the session ends in this tab when another tab signs out", async () => {
  await openAs(DEMO.student, "/dashboard");
  await heading("الرئيسية");
  localStorage.removeItem(session.KEY);
  window.dispatchEvent(new StorageEvent("storage", { key: session.KEY }));
  await waitFor(() => expect(address()).toBe("/"));
});

test("shows a student code from the national id", async () => {
  const user = open("/get-code");
  await user.type(screen.getByLabelText("ابحث بالرقم القومي"), DEMO.student.nationalId);
  await press(user, "بحث");
  expect(await screen.findByText(DEMO.student.studentCode)).toBeVisible();
  expect(screen.getByText("الثالث")).toBeVisible();
});

test("a page that does not exist says so", async () => {
  await openAs(DEMO.student, "/no-such-page");
  await heading("الصفحة غير موجودة");
});

test("a wrong reset code is named, not called wrong data", async () => {
  const user = open("/forgot-password");
  await user.type(screen.getByLabelText("البريد الالكتروني الجامعي"), DEMO.advisor.email);
  await press(user, "ارسال كود التأكيد");
  for (const i of [1, 2, 3, 4, 5]) await user.type(await screen.findByLabelText(`الرقم ${i}`), "0");
  await press(user, "تأكيد");
  expect(await screen.findByText("الكود غير صحيح")).toBeVisible();
});

test("staff reset a forgotten password with the emailed code", async () => {
  const user = open("/forgot-password");
  await user.type(screen.getByLabelText("البريد الالكتروني الجامعي"), DEMO.advisor.email);
  await press(user, "ارسال كود التأكيد");
  for (const [i, digit] of [..."73104"].entries())
    await user.type(await screen.findByLabelText(`الرقم ${i + 1}`), digit);
  await press(user, "تأكيد");
  await user.type(await screen.findByLabelText("كلمة المرور الجديدة"), "Brand-new-1");
  await user.type(screen.getByLabelText("تأكيد كلمة المرور"), "Brand-new-1");
  await press(user, "حفظ");
  await screen.findByText("تسجيل دخول المرشد");
  expect(address()).toBe("/advisor/login");
});
