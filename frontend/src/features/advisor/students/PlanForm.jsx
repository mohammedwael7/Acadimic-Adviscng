import { useState } from "react";
import { useAction } from "../../../shared/hooks/useAction";
import { useApi } from "../../../shared/hooks/useApi";
import { createPlan, updatePlan } from "../../../shared/services/followUp";
import { getEligibleCourses } from "../../../shared/services/students";
import { semesterName } from "../../../shared/utils/format";
import { PlanItems } from "../../../shared/academic/followUp";
import { Actions, Badge, Button, Card, ErrorAlert, Field, Modal } from "../../../shared/ui";

const REQUIRED = "هذا الحقل مطلوب";
const TYPES = [
  ["RepeatCourse", "إعادة مقرر"],
  ["PrioritizePrereq", "تقديم متطلب سابق"],
  ["SummerCourse", "مقرر صيفي"],
  ["AdjustLoad", "تعديل العبء"],
  ["OptionalMeeting", "لقاء مع المرشد (اختياري)"],
];
const NEEDS_COURSE = ["RepeatCourse", "PrioritizePrereq", "SummerCourse"];

const without = (object, key) => Object.fromEntries(Object.entries(object).filter(([k]) => k !== key));

function ItemDialog({ studentId, semesters, onAdd, onClose }) {
  const courses = useApi(() => getEligibleCourses(studentId), studentId);
  const [form, setForm] = useState({
    actionType: "RepeatCourse",
    courseId: "",
    targetCredits: "",
    semesterId: String(semesters[0].semesterId),
    reasonText: "",
  });
  const [errors, setErrors] = useState({});
  const needsCourse = NEEDS_COURSE.includes(form.actionType);
  const isLoad = form.actionType === "AdjustLoad";

  const control = (key) => ({
    value: form[key],
    error: errors[key],
    onChange: (e) => {
      setForm({ ...form, [key]: e.target.value });
      setErrors(without(errors, key));
    },
  });

  const submit = () => {
    const needed = ["reasonText", ...(needsCourse ? ["courseId"] : []), ...(isLoad ? ["targetCredits"] : [])];
    const empty = needed.filter((key) => !form[key].trim());
    if (empty.length) return setErrors(Object.fromEntries(empty.map((key) => [key, REQUIRED])));
    const course = needsCourse ? courses.data.find((c) => c.courseId === Number(form.courseId)) : null;
    onAdd({
      actionType: form.actionType,
      courseId: course?.courseId ?? null,
      courseCode: course?.code ?? null,
      courseName: course?.name ?? null,
      targetCredits: isLoad ? Number(form.targetCredits) : null,
      reasonText: form.reasonText.trim(),
      targetSemester: semesters.find((s) => s.semesterId === Number(form.semesterId)),
    });
    onClose();
  };

  return (
    <Modal
      title="إضافة بند إلى الخطة"
      onClose={onClose}
      onSubmit={submit}
      actions={
        <>
          <Button type="submit" variant="accent">
            إضافة
          </Button>
          <Button onClick={onClose}>إلغاء</Button>
        </>
      }
    >
      <Field label="نوع البند" as="select" {...control("actionType")}>
        {TYPES.map(([key, text]) => (
          <option key={key} value={key}>
            {text}
          </option>
        ))}
      </Field>
      {needsCourse && (
        <Field
          label="المقرر *"
          as="select"
          {...control("courseId")}
          error={errors.courseId ?? courses.error?.message}
        >
          <option value="">اختر المقرر</option>
          {courses.data?.map((c) => (
            <option key={c.courseId} value={c.courseId}>{`${c.name} ${c.code}`}</option>
          ))}
        </Field>
      )}
      {isLoad && <Field label="عدد الساعات *" type="number" min="1" {...control("targetCredits")} />}
      <Field label="الفصل الدراسي" as="select" {...control("semesterId")}>
        {semesters.map((s) => (
          <option key={s.semesterId} value={s.semesterId}>
            {semesterName(s)}
          </option>
        ))}
      </Field>
      <Field label="السبب *" {...control("reasonText")} />
    </Modal>
  );
}

/** Writes a new plan for an open risk or warning, or edits `plan`. The student sees it only after it is saved. */
function PlanForm({ studentId, plan, cause, suggestions, semesters, onCancel, onSaved, onStale }) {
  const [form, setForm] = useState({
    goals: plan?.goals ?? "",
    startDate: plan?.startDate ?? "",
    targetDate: plan?.targetDate ?? "",
    rationale: plan?.rationale ?? "",
  });
  // Every row gets a key of its own: `from` is the suggestion it came from, if any.
  const [items, setItems] = useState(() =>
    (plan?.items ?? []).map((item) => ({ ...item, key: `saved-${item.itemId}` })),
  );
  const [count, setCount] = useState(0);
  const [errors, setErrors] = useState({});
  const [adding, setAdding] = useState(false);
  const { run, busy, error } = useAction();

  const add = (item, from) => {
    setItems([...items, { ...item, itemId: null, key: `new-${count}`, from }]);
    setCount(count + 1);
    setErrors(without(errors, "items"));
  };
  const control = (key) => ({
    value: form[key],
    error: errors[key],
    onChange: (e) => {
      setForm({ ...form, [key]: e.target.value });
      setErrors(without(errors, key));
    },
  });

  const save = async (e) => {
    e.preventDefault();
    const found = Object.fromEntries(
      Object.keys(form)
        .filter((key) => !form[key].trim())
        .map((key) => [key, REQUIRED]),
    );
    if (!found.targetDate && !found.startDate && form.targetDate <= form.startDate)
      found.targetDate = "تاريخ المراجعة يجب أن يكون بعد تاريخ البدء";
    if (!items.length) found.items = "أضف بندًا واحدًا على الأقل";
    setErrors(found);
    if (Object.keys(found).length) return;
    const body = { ...form, items: items.map((item) => without(without(item, "key"), "from")) };
    const saved = await run(async () => {
      try {
        return await (plan
          ? updatePlan(plan.planId, { ...body, rowVersion: plan.rowVersion })
          : createPlan({ studentId, ...cause, ...body }));
      } catch (failure) {
        if (failure.status === 409) onStale();
        throw failure;
      }
    });
    if (saved) onSaved(saved);
  };

  return (
    <>
      {suggestions.length > 0 && (
        <Card
          title="بنود مقترحة من النظام"
          note="اقتراحات لك فقط، ولا تظهر للطالب إلا إذا أضفتها وحفظت الخطة."
        >
          <PlanItems
            items={suggestions}
            action={(s) =>
              items.some((i) => i.from === s.itemId) ? (
                <Badge type="success" text="مضاف للخطة" />
              ) : (
                <Button small onClick={() => add(s, s.itemId)}>
                  أضف للخطة
                </Button>
              )
            }
          />
        </Card>
      )}
      <Card title={plan ? "تعديل خطة التحسين" : "خطة تحسين جديدة"}>
        <form className="stack" onSubmit={save} noValidate>
          <ErrorAlert error={error} />
          <Field label="الهدف *" {...control("goals")} />
          <div className="form-grid">
            <Field label="تاريخ البدء *" type="date" {...control("startDate")} />
            <Field label="تاريخ المراجعة *" type="date" {...control("targetDate")} />
          </div>
          <Field label="مبرر المرشد *" as="textarea" {...control("rationale")} />
          <PlanItems
            items={items.map((item) => ({ ...item, itemId: item.key }))}
            action={(item) => (
              <Button small onClick={() => setItems(items.filter((i) => i.key !== item.key))}>
                حذف البند
              </Button>
            )}
          />
          {errors.items && (
            <p className="form-error" role="alert">
              {errors.items}
            </p>
          )}
          <p className="muted">يصل الطالب إشعار بعد الحفظ.</p>
          <Actions>
            <Button busy={busy} onClick={onCancel}>
              إلغاء
            </Button>
            <Button arrow onClick={() => setAdding(true)}>
              إضافة بند
            </Button>
            <Button type="submit" variant="accent" arrow busy={busy}>
              {plan ? "حفظ التعديلات" : "حفظ وإرسال للطالب"}
            </Button>
          </Actions>
        </form>
      </Card>
      {adding && (
        <ItemDialog
          studentId={studentId}
          semesters={semesters}
          onAdd={add}
          onClose={() => setAdding(false)}
        />
      )}
    </>
  );
}

export default PlanForm;
