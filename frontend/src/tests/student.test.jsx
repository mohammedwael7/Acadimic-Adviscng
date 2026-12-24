import { screen, waitFor, within } from "@testing-library/react";
import { describe, expect, test, vi } from "vitest";
import { api } from "../shared/api/client";
import { transcript } from "../mock/catalog";
import { db } from "../mock/db";
import * as session from "../shared/api/session";
import { DEMO, address, card, heading, openAs } from "../test/app";

const press = (user, name, where = screen) => user.click(where.getByRole("button", { name }));
const rows = (region) => within(region).getAllByRole("row").slice(1);
const tile = (label) => screen.getByText(label, { selector: "dt" }).parentElement;
const menu = () =>
  within(screen.getByRole("navigation", { name: "القائمة الرئيسية" }))
    .getAllByRole("link")
    .map((a) => a.textContent);

/** Saves a draft with the first `n` suggested courses. */
async function draft(n) {
  const { data: request } = await api.post("/registration-requests", { periodId: 1 });
  const { data: set } = await api.get("/students/me/recommendations/system");
  const courseIds = set.items.slice(0, n).map((c) => c.courseId);
  return (
    await api.put(`/registration-requests/${request.requestId}/items`, {
      courseIds,
      rowVersion: request.rowVersion,
    })
  ).data;
}
async function register() {
  const { requestId, rowVersion } = await draft(6);
  await api.post(`/registration-requests/${requestId}/confirm`, { rowVersion });
}

/** A student whose first results are not published yet. */
function withoutResults() {
  Object.assign(db.students[2], {
    transcript: transcript([]),
    cgpa: null,
    earned: { UNIV: 0, COLL: 0, MAJOR: 0 },
    failed: [],
  });
}

describe("sidebar", () => {
  test("follows the revised design: no graduation, notifications or sign-out", async () => {
    await openAs(DEMO.student, "/dashboard");
    await screen.findByText(DEMO.student.nationalId);
    expect(menu()).toEqual([
      "الرئيسية",
      "الملف الأكاديمي",
      "الخطة الدراسية",
      "المقررات الدراسية",
      "المقررات الموصى بها",
      "تسجيل المقررات",
      "التسجيل الصيفي",
      "السجل الأكاديمي",
      "المرشد الأكاديمي",
      "المخاطر وخطة التحسين",
      "الإعدادات",
    ]);
  });

  test("shows the streaming choices only before the student has a program", async () => {
    await openAs(DEMO.levelOne, "/dashboard");
    await waitFor(() => expect(menu()[3]).toBe("رغبات التشعيب"));
  });

  test.each([
    ["/graduation-progress", "/academic-profile"],
    ["/notifications", "/settings?section=notifications"],
  ])("the old address %s moves to %s", async (from, to) => {
    await openAs(DEMO.student, from);
    await waitFor(() => expect(address()).toBe(to));
  });
});

describe("home", () => {
  test("starts the registration when there is no draft", async () => {
    await openAs(DEMO.student, "/dashboard");
    expect(await screen.findByText("ابدأ تسجيل المقررات")).toBeVisible();
    expect(screen.getByText("68 من 146 ساعة معتمدة")).toBeVisible();
    expect(tile("المعدل التراكمي")).toHaveTextContent("2.87");
    expect(tile("المتبقي للتخرج")).toHaveTextContent("78");
    expect(screen.getByText("2.96 / 5.00")).toBeVisible();
  });

  test("of a new student says what is not published, and makes no number up", async () => {
    await openAs(DEMO.levelOne, "/dashboard", withoutResults);
    await screen.findByText("0 من 146 ساعة معتمدة");
    expect(tile("المعدل التراكمي")).toHaveTextContent("—");
    expect(tile("الحالة الأكاديمية")).toHaveTextContent("لم تُعلن بعد");
    expect(screen.queryByText("ملخص السجل الأكاديمي")).not.toBeInTheDocument();
  });

  test("works while no semester is open or running", async () => {
    const real = api.defaults.adapter;
    vi.spyOn(api.defaults, "adapter").mockImplementation(async (config) => {
      const answer = await real(config);
      if (config.url.endsWith("/dashboard")) answer.data.registration = null;
      return answer;
    });
    await openAs(DEMO.student, "/dashboard");
    expect(await screen.findByText("68 من 146 ساعة معتمدة")).toBeVisible();
    expect(screen.queryByText("التسجيل مفتوح")).not.toBeInTheDocument();
  });

  test("continues an open draft and lists its courses", async () => {
    await openAs(DEMO.student, "/dashboard", () => draft(6));
    expect(await screen.findByText("أكمل تسجيل مقررات الفصل الجديد")).toBeVisible();
    expect(screen.getByText("مسودة التسجيل · 18 من 19 ساعة مسموحة")).toBeVisible();
    expect(rows(await card("المقررات المختارة للفصل الحالي"))).toHaveLength(6);
  });

  test("counts a confirmed registration as in progress", async () => {
    await openAs(DEMO.student, "/dashboard", register);
    await card("نظرة على الخطة الدراسية");
    expect(tile("مسجلة هذا الفصل")).toHaveTextContent("18");
    expect(screen.queryByText("مطلوب منك الآن")).not.toBeInTheDocument();
  });
});

describe("academic profile", () => {
  test("holds the progress towards graduation", async () => {
    await openAs(DEMO.student, "/academic-profile");
    const progress = await card("التقدم نحو التخرج");
    expect(progress).toHaveTextContent("68 من 146 ساعة معتمدة · 47%");
    expect(within(progress).getByRole("progressbar", { name: "متطلبات التخصص" })).toHaveAttribute(
      "aria-valuenow",
      "28",
    );
    // The backend has no record of the training, so the page says so.
    expect(await card("تفصيل متطلبات التخرج")).toHaveTextContent("غير مسجل على النظام بعد");
  });

  test("opens before the first results are published", async () => {
    await openAs(DEMO.levelOne, "/academic-profile", withoutResults);
    expect(await card("البيانات الأكاديمية")).toHaveTextContent("لم تُعلن بعد");
  });

  test("changes only the contact details", async () => {
    const user = await openAs(DEMO.student, "/academic-profile");
    const mine = await card("البيانات الشخصية");
    await press(user, "تعديل بيانات التواصل", within(mine));
    expect(within(mine).getAllByRole("textbox")).toHaveLength(2);
    await user.type(within(mine).getByLabelText("البريد البديل"), "not-an-email");
    await press(user, "حفظ", within(mine));
    expect(within(mine).getByText("أدخل بريدًا إلكترونيًا صحيحًا")).toBeVisible();
    await user.clear(within(mine).getByLabelText("البريد البديل"));
    await user.clear(within(mine).getByLabelText("رقم التواصل"));
    await user.type(within(mine).getByLabelText("رقم التواصل"), "01234567890");
    await press(user, "حفظ", within(mine));
    expect(await within(mine).findByText("01234567890")).toBeVisible();
  });
});

describe("study plan, transcript and courses", () => {
  test("the plan shows eight terms and marks the failed course", async () => {
    await openAs(DEMO.student, "/study-plan");
    const second = await card("المستوى الثاني · الفصل الأول · 18 ساعة");
    expect(within(second).getByRole("row", { name: /ر243/ })).toHaveTextContent("راسب");
    expect(screen.getAllByRole("table")).toHaveLength(8);
  });

  test("the plan shows a running retake, and how many electives to choose", async () => {
    await openAs(DEMO.student, "/study-plan", register);
    const second = await card("المستوى الثاني · الفصل الأول · 18 ساعة");
    expect(within(second).getByRole("row", { name: /ر243/ })).toHaveTextContent("قيد الدراسة");
    const third = await card("المستوى الثالث · الفصل الأول · 18 ساعة");
    expect(within(third).getAllByRole("row", { name: /اختياري/ })).toHaveLength(2);
    expect(third).toHaveTextContent("مقرر اختياري: اختر مقررًا واحدًا (3 ساعات)");
  });

  test("the transcript counts out of 5 and knows no withdrawal", async () => {
    await openAs(DEMO.student, "/transcript");
    expect(await card("ملخص السجل المعتمد")).toHaveTextContent("2.87");
    const last = await card("العام الأكاديمي: 2025 / 2026 · الفصل الثاني");
    expect(last).toHaveTextContent("معدل الفصل2.96");
    expect(last).toHaveTextContent("الساعات المجتازة15 من 15");
    expect(screen.getByRole("row", { name: /النظرية الإحصائية/ })).toHaveTextContent("راسب");
    expect(document.body).not.toHaveTextContent(/منسحب|انسحاب|4\.0/);
  });

  test("the transcript keeps the running semester without results", async () => {
    await openAs(DEMO.student, "/transcript", register);
    const running = await card("العام الأكاديمي: 2026 / 2027 · الفصل الأول");
    expect(running).toHaveTextContent("النتائج لم تُنشر بعد");
    expect(within(running).getByRole("row", { name: /ر361/ })).toHaveTextContent("قيد الدراسة");
    expect(running).not.toHaveTextContent("راسب");
  });

  test("courses open their details, and a blocked one says why", async () => {
    const user = await openAs(DEMO.student, "/courses");
    expect(await screen.findByText("لم تختر أي مقررات بعد")).toBeVisible();
    expect(screen.getByRole("row", { name: /ر242/ })).toHaveTextContent(
      "المتطلب السابق النظرية الإحصائية ر243 لم يُجتز بعد",
    );
    await user.click(screen.getByRole("link", { name: "تصميم وتحليل خوارزميات" }));
    await heading("تفاصيل المقرر");
    expect(await screen.findByText("برمجة شيئية (ر262)")).toBeVisible();
    expect(screen.getByText("متاح للتسجيل")).toBeVisible();
    // Nothing is made up for what the server does not know.
    expect(screen.queryByText("منسق المقرر")).not.toBeInTheDocument();
  });

  test("the header search finds any course", async () => {
    const user = await openAs(DEMO.student, "/dashboard");
    await user.type(await screen.findByRole("searchbox"), "ذكاء{Enter}");
    expect(await screen.findByText("ذكاء اصطناعي متقدم")).toBeVisible();
    expect(screen.queryByText("برمجة ويب")).not.toBeInTheDocument();
  });
});

describe("recommended courses", () => {
  test("adds the whole suggested plan to the registration", async () => {
    const user = await openAs(DEMO.student, "/recommended-courses");
    await card("الخطة المقترحة");
    expect(tile("الحد الأدنى للعبء")).toHaveTextContent("14");
    expect(tile("الحد الأقصى للعبء")).toHaveTextContent("19");
    await press(user, "إضافة الخطة المقترحة كاملة");
    expect(await screen.findByRole("button", { name: "تمت إضافة الخطة كاملة" })).toBeDisabled();
    expect(tile("المضاف لمسودة التسجيل")).toHaveTextContent("18");
    expect(db.students[0].enrolled).toBeNull(); // still a draft
  });

  test("adds one course", async () => {
    const user = await openAs(DEMO.student, "/recommended-courses");
    const row = await screen.findByRole("row", { name: /ر361/ });
    await press(user, "أضف للتسجيل", within(row));
    expect(await within(row).findByText("مضاف للمسودة")).toBeVisible();
    expect(tile("المضاف لمسودة التسجيل")).toHaveTextContent("3");
  });

  test("shows the improvement plan only when the advisor wrote one", async () => {
    await openAs(DEMO.student, "/recommended-courses");
    expect(await card("خطة التحسين من المرشد")).toHaveTextContent("إعادة مقرر: النظرية الإحصائية ر243");
  });

  test("has no improvement plan card otherwise", async () => {
    await openAs(DEMO.lowGpa, "/recommended-courses");
    await card("الخطة المقترحة");
    expect(screen.queryByText("خطة التحسين من المرشد")).not.toBeInTheDocument();
  });
});

describe("registration", () => {
  test("goes from nothing to a confirmed registration", async () => {
    const user = await openAs(DEMO.student, "/course-registration");
    expect(await screen.findByText("لم تختر أي مقررات بعد")).toBeVisible();
    expect(screen.getByRole("button", { name: "تأكيد التسجيل" })).toBeDisabled();

    // The main course list replaces the suggested plan here.
    expect(screen.queryByText("الخطة المقترحة")).not.toBeInTheDocument();
    const list = await card("المقررات الدراسية");
    expect(rows(list)).toHaveLength(5);
    await press(user, "إضافة تصميم وتحليل خوارزميات", within(list));
    expect(await screen.findByText("3 ساعات مختارة من حد أقصى 19 ساعة")).toBeVisible();
    expect(screen.getByText("الساعات المختارة 3، والحد الأدنى 14 ساعة.")).toBeVisible();
    expect(screen.getByRole("button", { name: "تأكيد التسجيل" })).toBeDisabled();
    expect(within(list).getByRole("row", { name: /ر361/ })).toHaveTextContent("تمت الإضافة");

    for (const name of ["النظرية الإحصائية", "برمجة ويب", "نظم تشغيل", "جبر مجرد (1)"]) {
      await press(user, `إضافة ${name}`, within(list));
      await within(list).findByRole("row", { name: new RegExp(name.replace(/[()]/g, "\\$&")) });
    }
    await press(user, "الصفحة 2", within(list));
    await press(user, "إضافة شبكات حاسب (2)", within(list));
    expect(await screen.findByText("نتيجة التحقق: يمكن تأكيد التسجيل")).toBeVisible();
    await press(user, "تأكيد التسجيل");
    expect(await screen.findByText("تم تسجيل المقررات بنجاح")).toBeVisible();
    expect(rows(await card("المقررات المسجلة"))).toHaveLength(6);
  });

  test("removes a course from the draft", async () => {
    const user = await openAs(DEMO.student, "/course-registration", () => draft(2));
    const chosen = await card("المقررات المختارة");
    await press(user, "إزالة", within(within(chosen).getByRole("row", { name: /ر243/ })));
    await waitFor(() => expect(rows(chosen)).toHaveLength(1));
  });

  test("explains a missing prerequisite and does not offer the course", async () => {
    const user = await openAs(DEMO.student, "/course-registration");
    await press(user, "الصفحة 2", within(await card("المقررات الدراسية")));
    const row = await screen.findByRole("row", { name: /^نظرية الاحتمالات \(1\)/ });
    expect(row).toHaveTextContent("المتطلب السابق النظرية الإحصائية ر243 لم يُجتز بعد");
    expect(within(row).getByRole("button", { name: "غير متاح" })).toBeDisabled();
  });

  test("shows every rule the server refuses with", async () => {
    const user = await openAs(DEMO.student, "/course-registration", () => draft(6));
    await screen.findByText("نتيجة التحقق: يمكن تأكيد التسجيل");
    db.students[0].cgpa = 0.9; // the results changed after the page was opened
    await press(user, "تأكيد التسجيل");
    const alert = await screen.findByRole("alert");
    expect(alert).toHaveTextContent("لا يمكن تأكيد التسجيل");
    expect(alert).toHaveTextContent("الساعات المختارة 18، والحد الأقصى 14 ساعة.");
  });

  test("loads the new draft when it changed somewhere else", async () => {
    const user = await openAs(DEMO.student, "/course-registration", () => draft(2));
    await screen.findByText("6 ساعات مختارة من حد أقصى 19 ساعة");
    await draft(4); // another tab
    const list = await card("المقررات الدراسية");
    await press(user, "الصفحة 2", within(list));
    await press(user, "إضافة شبكات حاسب (2)", within(list));
    expect(await screen.findByRole("alert")).toHaveTextContent("تغيرت البيانات");
    expect(await screen.findByText("12 ساعة مختارة من حد أقصى 19 ساعة")).toBeVisible();
  });

  test("edits a confirmed registration, and cancelling keeps it", async () => {
    const user = await openAs(DEMO.student, "/course-registration", register);
    await user.click(await screen.findByRole("button", { name: "تعديل التسجيل" }));
    const chosen = await card("المقررات المختارة");
    await press(user, "إزالة", within(within(chosen).getByRole("row", { name: /ر311/ })));
    await waitFor(() => expect(rows(chosen)).toHaveLength(5));
    expect(db.students[0].enrolled).toHaveLength(6);
    await press(user, "إلغاء التعديلات");
    expect(rows(await card("المقررات المسجلة"))).toHaveLength(6);

    await user.click(screen.getByRole("button", { name: "تعديل التسجيل" }));
    const again = await card("المقررات المختارة");
    await press(user, "إزالة", within(within(again).getByRole("row", { name: /ر311/ })));
    await waitFor(() => expect(rows(again)).toHaveLength(5));
    await press(user, "تأكيد التعديلات");
    await waitFor(() => expect(db.students[0].enrolled).toHaveLength(5));
  });

  test("is read-only after the period ends", async () => {
    await openAs(DEMO.closed, "/course-registration");
    expect(await screen.findByText("انتهت فترة تسجيل المقررات")).toBeVisible();
    expect(screen.queryByText(/المقررات المقترحة/)).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /أضف|إضافة|تأكيد/ })).not.toBeInTheDocument();
  });
});

describe("summer registration", () => {
  test("stops at six hours and confirms", async () => {
    const user = await openAs(DEMO.summer, "/summer-registration");
    await user.click(await screen.findByRole("button", { name: "إضافة الخطة كاملة" }));
    expect(await screen.findByText("6 ساعات مختارة من حد أقصى 6 ساعات")).toBeVisible();
    expect(within(screen.getByRole("row", { name: /ر266/ })).getByRole("button")).toBeDisabled();
    expect(screen.getByText(/تم الوصول إلى الحد الأقصى/)).toBeVisible();
    await press(user, "تأكيد التسجيل الصيفي");
    expect(await screen.findByText("تم تأكيد التسجيل الصيفي")).toBeVisible();
  });

  test("cancels the draft", async () => {
    const user = await openAs(DEMO.summer, "/summer-registration");
    await user.click(await screen.findByRole("button", { name: "إضافة الخطة كاملة" }));
    await user.click(await screen.findByRole("button", { name: "إلغاء المسودة" }));
    await waitFor(() =>
      expect(screen.queryByRole("button", { name: "إلغاء المسودة" })).not.toBeInTheDocument(),
    );
    expect(db.students[3].request).toBeNull();
  });

  test("shows the conditions when no summer period is open", async () => {
    await openAs(DEMO.student, "/summer-registration");
    expect(await screen.findByText("التسجيل الصيفي غير متاح حاليًا")).toBeVisible();
  });
});

describe("streaming choices", () => {
  const names = async () =>
    within(await card("رغباتي بالترتيب"))
      .getAllByRole("listitem")
      .map((li) => li.querySelector("strong").textContent);

  test("reorders, adds, removes, undoes and saves", async () => {
    const user = await openAs(DEMO.levelOne, "/streaming");
    expect(await screen.findByText("شرط التشعيب مستوفى")).toBeVisible();
    const start = ["علوم حاسب", "رياضيات / علوم حاسب", "رياضيات", "فيزياء / علوم حاسب"];
    expect(await names()).toEqual(start);
    await press(user, "تقديم رياضيات");
    await press(user, "إزالة علوم حاسب");
    await press(user, "إضافة كيمياء");
    const changed = ["رياضيات", "رياضيات / علوم حاسب", "فيزياء / علوم حاسب", "كيمياء"];
    expect(await names()).toEqual(changed);
    await press(user, "تراجع عن التغييرات");
    expect(await names()).toEqual(start);

    await press(user, "تقديم رياضيات");
    // Four of ten are ranked: the list cannot be saved yet.
    expect(screen.getByText("باقي 6 رغبات لم تُرتَّب")).toBeVisible();
    expect(screen.getByRole("button", { name: "حفظ الرغبات" })).toBeDisabled();
    const others = await card(/البرامج المتاحة/);
    for (let i = 0; i < 6; i++) await user.click(within(others).getAllByRole("button")[0]);
    await press(user, "حفظ الرغبات");
    expect(await screen.findByText("تم حفظ الرغبات")).toBeVisible();
    expect(db.students[2].streaming.choiceIds.slice(0, 4)).toEqual([1, 3, 2, 4]);
    expect(db.students[2].streaming.choiceIds).toHaveLength(10);
  });

  test("accepts ten choices at most", async () => {
    const user = await openAs(DEMO.levelOne, "/streaming");
    const others = await card(/البرامج المتاحة/);
    for (let i = 0; i < 6; i++) await user.click(within(others).getAllByRole("button")[0]);
    expect(screen.getByText("10 من 10")).toBeVisible();
    expect(within(others).getByRole("button")).toBeDisabled();
  });

  test("shows what is left when the condition is not met", async () => {
    await openAs(DEMO.levelOne, "/streaming", () => {
      Object.assign(db.students[2].streaming, {
        state: "NotEligible",
        passedCourses: 6,
        passedCredits: 18,
        remainingCourses: [{ courseId: 9, code: "ر104", name: "ديناميكا (1)", credits: 3 }],
      });
    });
    expect(await screen.findByText("شرط التشعيب غير مستوفى حتى الآن")).toBeVisible();
    expect(screen.getByText("18 من 24 ساعة معتمدة")).toBeVisible();
    expect(screen.queryByRole("button", { name: "حفظ الرغبات" })).not.toBeInTheDocument();
  });

  test("shows the program the student got", async () => {
    await openAs(DEMO.levelOne, "/streaming", () => {
      Object.assign(db.students[2].streaming, { state: "Decided", outcome: { programId: 1 } });
    });
    expect(await screen.findByText("تم توزيعك على برنامج علوم حاسب")).toBeVisible();
  });

  test("sends a student without a place to the council or student affairs", async () => {
    await openAs(DEMO.levelOne, "/streaming", () => {
      Object.assign(db.students[2].streaming, { state: "Decided", outcome: { programId: null } });
    });
    expect(await screen.findByText("لم يتم توزيعك على برنامج")).toBeVisible();
    expect(screen.getByText(/راجع مجلس الكلية أو شئون الطلبة/)).toBeVisible();
  });
});

describe("academic advisor", () => {
  test("sends only a topic, and the advisor sets the time", async () => {
    const user = await openAs(DEMO.student, "/advising/request");
    await heading("طلب اجتماع إرشادي");
    expect(screen.queryByLabelText(/التاريخ|الوقت|طريقة/)).not.toBeInTheDocument();
    await press(user, "إرسال طلب الاجتماع");
    expect(screen.getByText("اكتب موضوع الاجتماع")).toBeVisible();
    await user.type(screen.getByLabelText("موضوع الاجتماع · إلزامي"), "اختيار مشروع");
    await press(user, "إرسال طلب الاجتماع");
    await heading("تم إرسال طلب الاجتماع");
    expect(await screen.findByText("يحددهما المرشد")).toBeVisible();
    expect(db.meetings[0]).toMatchObject({ topic: "اختيار مشروع", status: "Requested", scheduledAt: null });
  });

  test("shows the reason of a refused request", async () => {
    await openAs(DEMO.summer, "/advising/8");
    expect(await screen.findByText("تعارض مع موعد محاضرة")).toBeVisible();
    expect(screen.getByRole("link", { name: "طلب اجتماع جديد" })).toBeVisible();
  });

  test("lists coming and past meetings", async () => {
    await openAs(DEMO.student, "/advising");
    expect(await card("الاجتماعات القادمة")).toHaveTextContent("15 سبتمبر 2026");
    expect(await card("الاجتماعات السابقة")).toHaveTextContent("متابعة التقدم الدراسي");
  });

  test("says when there is no meeting", async () => {
    await openAs(DEMO.closed, "/advising");
    expect(await screen.findByText("لا توجد اجتماعات مجدولة")).toBeVisible();
  });
});

describe("risks and the improvement plan", () => {
  test("shows the warning, the risks and that no plan exists yet", async () => {
    await openAs(DEMO.lowGpa, "/risks");
    expect(await screen.findByText("إنذار أكاديمي أول")).toBeVisible();
    expect(tile("العبء المسموح")).toHaveTextContent("14 ساعة");
    expect(await card("المخاطر المرصودة")).toHaveTextContent("تكرار الرسوب في مقرر");
    expect(screen.getByText("لا توجد خطة تحسين حاليًا")).toBeVisible();
  });

  test("says when all is well", async () => {
    await openAs(DEMO.closed, "/risks");
    expect(await screen.findByText("لا توجد إنذارات أكاديمية نشطة")).toBeVisible();
  });
});

describe("settings", () => {
  test("hold the notifications, and the bell follows them", async () => {
    const user = await openAs(DEMO.student, "/dashboard");
    await user.click(await screen.findByRole("link", { name: "الإشعارات، 2 غير مقروءة" }));
    await heading("الإعدادات");
    expect(await screen.findAllByText("جديد")).toHaveLength(2);
    await press(user, "تحديد الكل كمقروء");
    await waitFor(() => expect(screen.queryByText("جديد")).not.toBeInTheDocument());
    expect(screen.getByRole("link", { name: "الإشعارات" })).toBeVisible();
  });

  test("opening a notification marks it as read and goes to its page", async () => {
    const user = await openAs(DEMO.student, "/settings?section=notifications");
    await user.click((await screen.findAllByRole("button", { name: /عرض التفاصيل/ }))[0]);
    await heading("تسجيل المقررات");
    expect(db.notifications[1][0].isRead).toBe(true);
  });

  test("switch the email off", async () => {
    const user = await openAs(DEMO.student, "/settings?section=notifications");
    await user.click(await screen.findByRole("tab", { name: "تفضيلات الإشعارات" }));
    await user.click(await screen.findByRole("checkbox", { name: "إرسال الإشعارات إلى البريد الجامعي" }));
    await waitFor(() => expect(db.preferences[1]).toEqual({ emailEnabled: false }));
  });

  test("never offer a student to change the code", async () => {
    const user = await openAs(DEMO.student, "/settings");
    await user.click(await screen.findByRole("button", { name: "الأمان وتسجيل الدخول" }));
    expect(screen.getByText(/لا يمكن تغيير الكود/)).toBeVisible();
    expect(document.querySelector("input[type=password]")).toBeNull();
  });

  test("sign out after a confirmation", async () => {
    const user = await openAs(DEMO.student, "/settings");
    await user.click(await screen.findByRole("button", { name: "تسجيل الخروج" }));
    const dialog = screen.getByRole("dialog", { name: "تسجيل الخروج" });
    expect(dialog).toHaveTextContent("ستبقى مسودة التسجيل محفوظة");
    await press(user, "تأكيد تسجيل الخروج", within(dialog));
    await waitFor(() => expect(address()).toBe("/"));
    expect(session.read()).toBeNull();
  });
});

test("a page tells the reason when it cannot load, and tries again", async () => {
  const user = await openAs(DEMO.levelOne, "/streaming", () => {
    db.students[2].hidden = db.students[2].streaming;
    db.students[2].streaming = null;
  });
  expect(await screen.findByText("تعذر عرض البيانات")).toBeVisible();
  db.students[2].streaming = db.students[2].hidden;
  await press(user, "إعادة المحاولة");
  expect(await screen.findByText("شرط التشعيب مستوفى")).toBeVisible();
});
