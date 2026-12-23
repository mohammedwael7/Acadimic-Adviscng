import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { Actions, Button, Card, Details, ErrorAlert, Field, Page } from "../../../shared/ui";
import { useStudent } from "../StudentContext";
import { useAction } from "../../../shared/hooks/useAction";
import { requestMeeting } from "../../../shared/services/followUp";

/** The student sends a topic only. The advisor sets the time and the place, or refuses with a reason. */
function MeetingRequest() {
  const navigate = useNavigate();
  const { data: profile } = useStudent();
  const [form, setForm] = useState({ topic: "", studentNote: "" });
  const [topicError, setTopicError] = useState();
  const { run, busy, error } = useAction();

  const submit = async (e) => {
    e.preventDefault();
    if (!form.topic.trim()) return setTopicError("اكتب موضوع الاجتماع");
    const meeting = await run(() => requestMeeting(form));
    if (meeting) navigate(`/advising/${meeting.meetingId}`, { state: { isNew: true }, replace: true });
  };

  return (
    <Page title="طلب اجتماع إرشادي" subtitle="اكتب موضوع الاجتماع، والمرشد يحدد الموعد والمكان أو يرفض الطلب">
      <form onSubmit={submit} noValidate>
        <Card title="بيانات الاجتماع">
          <Details rows={[["المرشد", profile?.advisorName]]} />
          <ErrorAlert error={error} />
          <Field
            label="موضوع الاجتماع · إلزامي"
            value={form.topic}
            error={topicError}
            placeholder="مثال: مراجعة خطة التسجيل"
            onChange={(e) => {
              setForm({ ...form, topic: e.target.value });
              setTopicError();
            }}
          />
          <Field
            label="ملاحظات للمرشد · اختياري"
            as="textarea"
            value={form.studentNote}
            onChange={(e) => setForm({ ...form, studentNote: e.target.value })}
          />
          <p className="muted">
            بعد مراجعة الطلب، يحدد المرشد الموعد والمكان أو يرفض الطلب مع ذكر السبب، ويصلك إشعار بالنتيجة.
          </p>
          <Actions>
            <Button to="/advising">إلغاء</Button>
            <Button type="submit" variant="accent" arrow busy={busy}>
              إرسال طلب الاجتماع
            </Button>
          </Actions>
        </Card>
      </form>
    </Page>
  );
}

export default MeetingRequest;
