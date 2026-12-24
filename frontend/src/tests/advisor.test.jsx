import { screen, waitFor, within } from "@testing-library/react";
import { describe, expect, test } from "vitest";
import { db } from "../mock/db";
import { DEMO, address, card, heading, openAs } from "../test/app";

const press = (user, name, where = screen) => user.click(where.getByRole("button", { name }));
const rows = (region) => within(region).getAllByRole("row").slice(1);
const open = (path) => openAs(DEMO.advisor, path);
const dialog = (name) => screen.findByRole("dialog", { name });
const meeting = (id) => db.meetings.find((m) => m.meetingId === id);
const student = (id) => db.students.find((s) => s.studentId === id);

async function fillPlace(user, box) {
  await user.type(within(box).getByLabelText("التاريخ *"), "2026-09-18");
  await user.type(within(box).getByLabelText("الوقت *"), "11:15");
  await user.type(within(box).getByLabelText("المكان *"), "مكتب المرشد");
}

describe("dashboard", () => {
  test("sums up the students, meetings and alerts", async () => {
    await open("/advisor/dashboard");
    expect(await screen.findByRole("heading", { name: "أهلًا، د. أسامة شتا" })).toBeVisible();
    expect(screen.getByText("إجمالي الطلاب المسندين").parentElement).toHaveTextContent("9");
    expect(await card("اللقاءات القادمة")).toHaveTextContent("مريم حاتم العشري");
    expect(rows(await card("طلاب يحتاجون إلى متابعة"))).toHaveLength(2);
    expect(rows(await card("آخر نشاط لتسجيل المواد"))[1]).toHaveTextContent("مؤكد");
  });

  test("opens the subject of an alert", async () => {
    const user = await open("/advisor/dashboard");
    const alerts = await card("تنبيهات ذات أولوية");
    await user.click(within(alerts).getByRole("link", { name: /معدل تراكمي أقل من 1.00.*مريم/ }));
    expect(address()).toBe("/advisor/students/2?tab=improvement");
  });

  test("tells the student to see the faculty council, once", async () => {
    const user = await open("/advisor/dashboard");
    const alerts = await card("تنبيهات ذات أولوية");
    await user.click(within(alerts).getByRole("link", { name: /حالة تشعيب/ }));
    const box = await dialog("توجيه الطالب بخصوص التشعيب");
    expect(box).toHaveTextContent("عمر طارق سالم");
    expect(box).toHaveTextContent("لا توجد سعة في أي رغبة مسجلة");
    expect(box).toHaveTextContent("يرجى مراجعة مجلس الكلية أو شئون الطلبة بخصوص التشعيب.");
    await press(user, "إرسال الإشعار", within(box));
    await waitFor(() => expect(screen.queryByRole("dialog")).not.toBeInTheDocument());
    expect(db.notifications[3]).toHaveLength(1);
    await waitFor(() => expect(within(alerts).queryByText(/حالة تشعيب/)).not.toBeInTheDocument());
  });
});

describe("students", () => {
  test("lists the students", async () => {
    await open("/advisor/students");
    const list = await card("الطلاب المسندون");
    await waitFor(() => expect(rows(list)).toHaveLength(9));
  });

  // Together with the "get the code" page, a national id opens the student's account. The university number is shown.
  test.each([
    ["/advisor/dashboard", "أهلًا، د. أسامة شتا"],
    ["/advisor/students", "الطلاب المسندون"],
    ["/advisor/students/1", "الملخص الأكاديمي"],
    ["/advisor/meetings", "جدول اللقاءات الإرشادية"],
    ["/advisor/meetings/5", "ملاحظات هذا اللقاء"],
    ["/advisor/dashboard?streaming=3", "توجيه الطالب بخصوص التشعيب"],
  ])("%s never shows a national id", async (path, title) => {
    await open(path);
    await screen.findByRole("heading", { name: title });
    await waitFor(() => expect(screen.queryByText("جاري التحميل…")).not.toBeInTheDocument());
    expect(document.body.textContent).not.toMatch(/\d{14}/);
  });

  test("shows the university number and finds a student by it", async () => {
    const user = await open("/advisor/students");
    const list = await card("الطلاب المسندون");
    expect(await within(list).findByText("ZAG-2025-00421")).toBeVisible();
    await user.type(screen.getByLabelText("ابحث بالاسم أو الرقم الجامعي"), "00502{Enter}");
    await waitFor(() => expect(rows(list)).toHaveLength(1));
    expect(rows(list)[0]).toHaveTextContent("ZAG-2025-00502");
  });

  test("filters by words, level and status", async () => {
    const user = await open("/advisor/students?search=سلمى");
    const list = await card("الطلاب المسندون");
    await waitFor(() => expect(rows(list)).toHaveLength(1));
    await user.clear(screen.getByLabelText("ابحث بالاسم أو الرقم الجامعي"));
    await user.type(screen.getByLabelText("ابحث بالاسم أو الرقم الجامعي"), "{Enter}");
    await user.selectOptions(screen.getByLabelText("المستوى"), "الثالث");
    await waitFor(() => expect(rows(list)).toHaveLength(3));
    await user.selectOptions(screen.getByLabelText("الحالة الأكاديمية"), "معرّض للتعثر");
    await waitFor(() => expect(rows(list)).toHaveLength(1));
    await user.selectOptions(screen.getByLabelText("البرنامج"), "كيمياء");
    expect(await screen.findByText("لا يوجد طلاب بهذه المواصفات")).toBeVisible();
  });

  test("the search of the header opens the list", async () => {
    const user = await open("/advisor/dashboard");
    await user.type(await screen.findByLabelText("ابحث عن طالب"), "ندى{Enter}");
    const list = await card("الطلاب المسندون");
    await waitFor(() => expect(rows(list)).toHaveLength(1));
  });
});

describe("student file", () => {
  test("shows the overview, the transcript and the plan", async () => {
    const user = await open("/advisor/students/1");
    expect(await screen.findByRole("heading", { name: "ملف الطالب", level: 1 })).toBeVisible();
    expect(await screen.findByText(/ZAG-2025-00421 · /)).toBeVisible();
    expect(await card("الملخص الأكاديمي")).toHaveTextContent("68 من 146");
    expect(await card("مقررات لم يتم اجتيازها")).toHaveTextContent("النظرية الإحصائية");
    await user.click(screen.getByRole("tab", { name: "السجل الأكاديمي" }));
    expect(await card("ملخص السجل المعتمد")).toHaveTextContent("2.87");
    expect(address()).toBe("/advisor/students/1?tab=transcript");
    await user.click(screen.getByRole("tab", { name: "الخطة الدراسية" }));
    expect(await card("خطة برنامج علوم حاسب · 146 ساعة")).toBeVisible();
  });

  test("shows the registration without any approval step", async () => {
    const user = await open("/advisor/students/1?tab=registration");
    expect(await screen.findByText("لم يسجل الطالب مقررات هذا الفصل بعد")).toBeVisible();
    await waitFor(() =>
      expect(screen.getByText(/المراجعة الإرشادية للاطلاع، وليست خطوة اعتماد إلزامية/)).toBeVisible(),
    );
    expect(screen.queryByRole("button", { name: /اعتماد|موافقة|رفض/ })).not.toBeInTheDocument();
    await user.click(screen.getByRole("tab", { name: "نظرة عامة" }));
    expect(address()).toBe("/advisor/students/1");
  });

  test("shows the registered courses and the change log", async () => {
    await openAs(DEMO.advisor, "/advisor/students/1?tab=registration", () => {
      const s = student(1);
      const courseIds = s.available.map(() => 1).slice(0, 1);
      Object.assign(s, {
        enrolled: courseIds,
        request: {
          requestId: 9,
          status: "Confirmed",
          courseIds,
          confirmedAt: "2026-09-15T08:20:00Z",
          rowVersion: "1",
        },
        history: [{ at: "2026-09-15T08:20:00Z", event: "تم تأكيد التسجيل" }],
      });
    });
    expect(rows(await card("المقررات المسجلة"))).toHaveLength(1);
    expect(await card("سجل التغييرات")).toHaveTextContent("تم تأكيد التسجيل");
  });

  test("a student without a risk or a warning needs no plan", async () => {
    await open("/advisor/students/7?tab=improvement");
    expect(await screen.findByText("لا يحتاج الطالب إلى خطة تحسين حاليًا")).toBeVisible();
    expect(screen.queryByRole("button", { name: "إنشاء خطة تحسين" })).not.toBeInTheDocument();
  });

  test("answers an unknown student with a plain message", async () => {
    await open("/advisor/students/999");
    expect(await screen.findByText("البيانات المطلوبة غير موجودة")).toBeVisible();
  });
});

describe("improvement plan", () => {
  async function write(user) {
    await user.click(await screen.findByRole("button", { name: "إنشاء خطة تحسين" }));
    const suggested = await card("بنود مقترحة من النظام");
    await user.click(within(suggested).getAllByRole("button", { name: "أضف للخطة" })[0]);
    return card("خطة تحسين جديدة");
  }

  test("is written from the suggestions and sent to the student", async () => {
    const user = await open("/advisor/students/2?tab=improvement");
    expect(await screen.findByText("إنذار أكاديمي أول")).toBeVisible();
    const form = await write(user);
    await press(user, "حفظ وإرسال للطالب", within(form));
    expect(within(form).getAllByText("هذا الحقل مطلوب")).toHaveLength(4);
    expect(student(2).plans).toHaveLength(0);

    await user.type(within(form).getByLabelText("الهدف *"), "رفع المعدل إلى 1.00");
    await user.type(within(form).getByLabelText("تاريخ البدء *"), "2026-09-19");
    await user.type(within(form).getByLabelText("تاريخ المراجعة *"), "2027-01-14");
    await user.type(within(form).getByLabelText("مبرر المرشد *"), "مقرر يتوقف عليه غيره");
    await press(user, "حفظ وإرسال للطالب", within(form));
    expect(await card("خطة التحسين")).toHaveTextContent("إعادة مقرر: النظرية الإحصائية ر243");
    expect(db.notifications[2][0].category).toBe("ImprovementPlan");
  });

  test("takes an item the advisor writes", async () => {
    const user = await open("/advisor/students/2?tab=improvement");
    const form = await write(user);
    await press(user, "إضافة بند", within(form));
    const box = await dialog("إضافة بند إلى الخطة");
    await user.selectOptions(within(box).getByLabelText("نوع البند"), "لقاء مع المرشد (اختياري)");
    await user.type(within(box).getByLabelText("السبب *"), "مناقشة النتائج");
    await press(user, "إضافة", within(box));
    expect(form).toHaveTextContent("لقاء مع المرشد (اختياري)");
    expect(within(form).getAllByRole("button", { name: "حذف البند" })).toHaveLength(2);
  });

  test("is edited and closed", async () => {
    const user = await openAs(DEMO.advisor, "/advisor/students/1?tab=improvement");
    await user.click(await screen.findByRole("button", { name: "تعديل الخطة" }));
    const form = await card("تعديل خطة التحسين");
    await user.clear(within(form).getByLabelText("الهدف *"));
    await user.type(within(form).getByLabelText("الهدف *"), "هدف جديد");
    await press(user, "حفظ التعديلات", within(form));
    expect(await card("خطة التحسين")).toHaveTextContent("هدف جديد");

    await press(user, "إغلاق الخطة");
    const box = await dialog("إغلاق خطة التحسين");
    await user.type(within(box).getByLabelText("ملاحظة النتيجة"), "اجتاز المقرر");
    await press(user, "اكتملت الخطة", within(box));
    await waitFor(() =>
      expect(student(1).plans[0]).toMatchObject({ status: "Completed", outcomeNote: "اجتاز المقرر" }),
    );
    expect(await card("الخطط السابقة")).toHaveTextContent("هدف جديد");
  });

  test("a closed plan keeps its place in the history and its result can be corrected", async () => {
    const user = await openAs(DEMO.advisor, "/advisor/students/1?tab=improvement");
    await user.click(await screen.findByRole("button", { name: "إغلاق الخطة" }));
    await press(user, "اكتملت الخطة", within(await dialog("إغلاق خطة التحسين")));
    const history = await card("الخطط السابقة");
    await user.click(within(history).getByRole("button", { name: "تعديل" }));
    const box = await dialog("تعديل خطة سابقة");
    await user.selectOptions(within(box).getByLabelText("نتيجة الخطة"), "أُلغيت");
    await user.type(within(box).getByLabelText("ملاحظة النتيجة"), "انتقل الطالب إلى مرشد آخر");
    await press(user, "حفظ التعديل", within(box));
    await waitFor(() =>
      expect(student(1).plans[0]).toMatchObject({
        status: "Cancelled",
        outcomeNote: "انتقل الطالب إلى مرشد آخر",
      }),
    );
    expect(await card("الخطط السابقة")).toHaveTextContent("ملغاة");
  });
});

describe("meetings", () => {
  test("are split by state and searched", async () => {
    const user = await open("/advisor/meetings");
    const list = await card("جدول اللقاءات الإرشادية");
    await waitFor(() => expect(rows(list)).toHaveLength(3));
    await user.click(screen.getByRole("tab", { name: "طلبات معلقة (2)" }));
    expect(rows(list)).toHaveLength(2);
    await user.type(screen.getByLabelText("ابحث باسم الطالب أو الرقم الجامعي"), "كريم");
    expect(rows(list)).toHaveLength(1);
  });

  test("the advisor sets the time and place of a request", async () => {
    const user = await open("/advisor/meetings/5");
    await user.click(await screen.findByRole("button", { name: "تحديد الموعد والمكان" }));
    const box = await dialog("تحديد الموعد والمكان");
    await press(user, "تأكيد الموعد", within(box));
    expect(within(box).getAllByText("هذا الحقل مطلوب")).toHaveLength(3);
    await fillPlace(user, box);
    await press(user, "تأكيد الموعد", within(box));
    // Cairo is three hours ahead of UTC in September.
    await waitFor(() =>
      expect(meeting(5)).toMatchObject({
        status: "Scheduled",
        scheduledAt: "2026-09-18T08:15:00.000Z",
        location: "مكتب المرشد",
      }),
    );
    expect(await screen.findByRole("button", { name: "إعادة الجدولة" })).toBeVisible();
  });

  test("a scheduled meeting shows its student, number and time", async () => {
    await open("/advisor/meetings/1");
    expect(await screen.findByRole("heading", { name: "تفاصيل لقاء مجدول", level: 1 })).toBeVisible();
    expect(screen.getByText("ZAG-2025-00421")).toBeVisible();
    expect(screen.getByText("تاريخ اللقاء")).toBeVisible();
  });

  test("a refusal needs a reason", async () => {
    const user = await open("/advisor/meetings/5");
    await user.click(await screen.findByRole("button", { name: "رفض الطلب" }));
    const box = await dialog("رفض طلب اللقاء");
    expect(box).toHaveTextContent("سلمى عماد فوزي");
    expect(box).toHaveTextContent("طلب بتاريخ");
    await press(user, "تأكيد الرفض", within(box));
    expect(within(box).getByText("اكتب السبب")).toBeVisible();
    await user.type(within(box).getByRole("textbox"), "خارج الاختصاص");
    await press(user, "تأكيد الرفض", within(box));
    await waitFor(() =>
      expect(meeting(5)).toMatchObject({ status: "Cancelled", cancelReason: "خارج الاختصاص" }),
    );
  });

  test("a scheduled meeting is held, or the student does not come", async () => {
    const user = await open("/advisor/meetings/4");
    expect(await screen.findByRole("button", { name: "لم يحضر الطالب" })).toBeVisible();
    await press(user, "تم عقد اللقاء");
    await waitFor(() => expect(meeting(4).status).toBe("Completed"));
    await waitFor(() =>
      expect(screen.queryByRole("button", { name: "إلغاء اللقاء" })).not.toBeInTheDocument(),
    );
  });

  test("keeps a private note with the meeting", async () => {
    const user = await open("/advisor/meetings/4");
    await user.click(await screen.findByRole("button", { name: "إضافة ملاحظة" }));
    const box = await dialog("إضافة ملاحظة للقاء");
    expect(box).toHaveTextContent("ملاحظة داخلية");
    await user.type(within(box).getByLabelText("الملاحظة · مطلوبة"), "ناقشنا الخطة");
    await press(user, "حفظ الملاحظة", within(box));
    await waitFor(async () => expect(await card("ملاحظات هذا اللقاء")).toHaveTextContent("ناقشنا الخطة"));
  });

  test("the advisor arranges a meeting with a student", async () => {
    const user = await open("/advisor/meetings");
    await user.click(await screen.findByRole("button", { name: "إضافة موعد" }));
    const box = await dialog("إضافة موعد");
    await within(box).findByRole("option", { name: /هنا سامح كامل/ });
    await user.selectOptions(within(box).getByLabelText("الطالب *"), "5");
    await user.type(within(box).getByLabelText("موضوع اللقاء *"), "متابعة");
    await fillPlace(user, box);
    await press(user, "تأكيد الموعد", within(box));
    await waitFor(() =>
      expect(db.meetings[0]).toMatchObject({ studentId: 5, status: "Scheduled", topic: "متابعة" }),
    );
    await waitFor(async () => expect(rows(await card("جدول اللقاءات الإرشادية"))).toHaveLength(4));
  });
});

describe("notifications and settings", () => {
  test("the sidebar has no notifications item, and the old address opens them in the settings", async () => {
    await open("/advisor/notifications");
    expect(await screen.findByRole("tab", { name: /مركز الإشعارات/ })).toHaveAttribute("aria-selected", "true");
    expect(address()).toBe("/advisor/settings?section=notifications");
    const menu = screen.getByRole("navigation", { name: "القائمة الرئيسية" });
    expect(within(menu).queryByRole("link", { name: "الإشعارات" })).not.toBeInTheDocument();
    expect(within(menu).getAllByRole("link").map((l) => l.textContent)).toEqual([
      "الرئيسية",
      "الطلاب",
      "اللقاءات",
      "الإعدادات",
    ]);
  });

  test("a notification opens its subject and becomes read", async () => {
    const user = await open("/advisor/settings?section=notifications");
    await user.click(await screen.findByRole("tab", { name: "غير المقروءة" }));
    const item = (await screen.findByText("طلب لقاء جديد")).closest("li");
    await press(user, "عرض التفاصيل", within(item));
    await waitFor(() => expect(address()).toBe("/advisor/meetings/5"));
    expect(db.notifications[101][1].isRead).toBe(true);
  });

  test("a streaming notification opens its dialog on the same page", async () => {
    const user = await open("/advisor/settings?section=notifications");
    const item = (await screen.findByText(/حالة تشعيب/)).closest("li");
    await press(user, "عرض التفاصيل", within(item));
    const box = await dialog("توجيه الطالب بخصوص التشعيب");
    expect(await within(box).findByText("عمر طارق سالم")).toBeVisible();
    await press(user, "إلغاء", within(box));
    expect(address()).toBe("/advisor/settings?section=notifications");
  });

  test("keeps the display preferences", async () => {
    const user = await open("/advisor/settings?section=preferences");
    await user.click(await screen.findByRole("radio", { name: "داكن" }));
    expect(document.documentElement.dataset.theme).toBe("dark");
    await press(user, "حفظ التفضيلات");
    expect(await screen.findByText("تم حفظ إعدادات العرض")).toBeVisible();
    expect(JSON.parse(localStorage.getItem("aams-display")).theme).toBe("dark");
    await user.click(screen.getByRole("radio", { name: "فاتح" }));
    await press(user, "حفظ التفضيلات");
    expect(document.documentElement.dataset.theme).toBe("light");
  });

  test("marks everything as read", async () => {
    const user = await open("/advisor/settings?section=notifications");
    await user.click(await screen.findByRole("button", { name: "تحديد الكل كمقروء" }));
    expect(await screen.findByText("0 غير مقروءة")).toBeVisible();
  });

  test("edits only the phone number", async () => {
    const user = await open("/advisor/settings");
    const mine = await card("الحساب الشخصي");
    const phone = await within(mine).findByLabelText("رقم التواصل");
    expect(within(mine).getAllByRole("textbox")).toEqual([phone]);
    await user.type(phone, "01012345678");
    await press(user, "حفظ التغييرات", within(mine));
    expect(await within(mine).findByText("تم حفظ التغييرات")).toBeVisible();
    expect(db.advisor.phoneNumber).toBe("01012345678");
  });

  test("changes the password", async () => {
    const user = await open("/advisor/settings?section=security");
    await user.type(await screen.findByLabelText("كلمة المرور الحالية"), DEMO.advisor.password);
    await user.type(screen.getByLabelText("كلمة المرور الجديدة"), "NewPassword1!");
    await user.type(screen.getByLabelText("تأكيد كلمة المرور الجديدة"), "NewPassword1!");
    await press(user, "حفظ كلمة المرور");
    expect(await screen.findByText("تم تغيير كلمة المرور")).toBeVisible();
  });

  test("signs out from the settings", async () => {
    const user = await open("/advisor/settings");
    await heading("الإعدادات");
    await press(user, "تسجيل الخروج");
    await press(user, "تأكيد تسجيل الخروج", within(await dialog("تسجيل الخروج")));
    await waitFor(() => expect(address()).toBe("/advisor/login"));
  });
});
