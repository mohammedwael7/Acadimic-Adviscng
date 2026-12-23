import { useState } from "react";
import { useAction } from "../../../shared/hooks/useAction";
import { useApi } from "../../../shared/hooks/useApi";
import { getAdvisorStudents } from "../advisorService";
import { arrangeMeeting, scheduleMeeting } from "../../../shared/services/followUp";
import { cairoToIso, dayOf, timeOf } from "../../../shared/utils/format";
import { Button, ErrorAlert, Field, Modal } from "../../../shared/ui";

const REQUIRED = "هذا الحقل مطلوب";

function StudentChoice(props) {
  const { data, error } = useApi(() => getAdvisorStudents({ pageSize: 100 }));
  return (
    <Field label="الطالب *" as="select" {...props} error={props.error ?? error?.message}>
      <option value="">اختر الطالب</option>
      {data?.items.map((s) => (
        <option key={s.studentId} value={s.studentId}>
          {[s.fullName, s.programName].filter(Boolean).join(" · ")}
        </option>
      ))}
    </Field>
  );
}

/**
 * The advisor sets the time and the place. With `meeting` it answers a request or moves a meeting; without it, it
 * arranges a new one, for `student` or for a student chosen here.
 */
function MeetingDialog({ meeting, student, onClose, onDone, onStale }) {
  const isMove = meeting?.status === "Scheduled";
  const [form, setForm] = useState({
    studentId: student?.studentId ?? "",
    topic: "",
    day: dayOf(meeting?.scheduledAt),
    time: timeOf(meeting?.scheduledAt),
    location: meeting?.location ?? "",
  });
  const [errors, setErrors] = useState({});
  const { run, busy, error } = useAction();
  const title = !meeting ? "إضافة موعد" : isMove ? "إعادة جدولة اللقاء" : "تحديد الموعد والمكان";
  const name = meeting?.studentName ?? student?.fullName;

  const control = (key) => ({
    value: form[key],
    error: errors[key],
    onChange: (e) => {
      setForm({ ...form, [key]: e.target.value });
      setErrors({ ...errors, [key]: undefined });
    },
  });

  const submit = async () => {
    const needed = ["day", "time", "location", ...(meeting ? [] : ["studentId", "topic"])];
    const empty = needed.filter((key) => !String(form[key]).trim());
    if (empty.length) return setErrors(Object.fromEntries(empty.map((key) => [key, REQUIRED])));
    const place = { scheduledAt: cairoToIso(form.day, form.time), location: form.location.trim() };
    const saved = await run(async () => {
      try {
        return await (meeting
          ? scheduleMeeting(meeting, place)
          : arrangeMeeting({
              studentId: Number(form.studentId),
              topic: form.topic.trim(),
              mode: "InPerson",
              ...place,
            }));
      } catch (e) {
        if (e.status === 409) onStale?.();
        throw e;
      }
    });
    if (!saved) return;
    onDone?.(saved);
    onClose();
  };

  return (
    <Modal
      title={title}
      text={[name, "يصل الموعد إلى الطالب في إشعار."].filter(Boolean).join(" · ")}
      onClose={onClose}
      onSubmit={submit}
      actions={
        <>
          <Button type="submit" variant="accent" busy={busy}>
            تأكيد الموعد
          </Button>
          <Button onClick={onClose}>إلغاء</Button>
        </>
      }
    >
      <ErrorAlert error={error} />
      {!meeting && !student && <StudentChoice {...control("studentId")} />}
      {!meeting && <Field label="موضوع اللقاء *" {...control("topic")} />}
      <div className="form-grid">
        <Field label="التاريخ *" type="date" {...control("day")} />
        <Field label="الوقت *" type="time" {...control("time")} />
      </div>
      <Field label="المكان *" placeholder="مثال: مكتب المرشد" {...control("location")} />
      {meeting && (
        <p className="note-box">
          <small>موضوع اللقاء</small>
          <strong>{meeting.topic}</strong>
        </p>
      )}
    </Modal>
  );
}

export default MeetingDialog;
