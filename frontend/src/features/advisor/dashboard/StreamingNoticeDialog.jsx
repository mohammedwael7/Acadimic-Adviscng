import { useAction } from "../../../shared/hooks/useAction";
import { useApi } from "../../../shared/hooks/useApi";
import { getStreamingCases, notifyStreamingCase } from "../../student/streaming/streamingService";
import { STREAMING_REASON } from "../../../shared/utils/labels";
import { Button, Details, ErrorAlert, Loaded, Modal } from "../../../shared/ui";

/** The system could not place the student, so the advisor sends them to the faculty council or student affairs. */
function StreamingNoticeDialog({ studentId, onClose, onSent }) {
  const query = useApi(getStreamingCases, studentId);
  const { run, busy, error } = useAction();
  const found = query.data?.find((c) => c.studentId === Number(studentId));
  const canSend = found && !found.notifiedAt;

  const send = async () => {
    const sent = await run(async () => {
      await notifyStreamingCase(studentId);
      return true;
    });
    if (!sent) return;
    onSent();
    onClose();
  };

  return (
    <Modal
      title="توجيه الطالب بخصوص التشعيب"
      onClose={onClose}
      onSubmit={canSend ? send : undefined}
      actions={
        <>
          {canSend && (
            <Button type="submit" variant="accent" busy={busy}>
              إرسال الإشعار
            </Button>
          )}
          <Button onClick={onClose}>إلغاء</Button>
        </>
      }
    >
      <ErrorAlert error={error} />
      <Loaded query={query}>
        {() =>
          !found ? (
            <p>لا توجد حالة تشعيب مفتوحة لهذا الطالب.</p>
          ) : (
            <>
              <Details
                rows={[
                  ["الطالب", found.fullName],
                  ["السبب", STREAMING_REASON[found.reason]],
                ]}
              />
              {canSend ? (
                <p className="note-box">
                  <small>نص الإشعار</small>
                  <strong>يرجى مراجعة مجلس الكلية أو شئون الطلبة بخصوص التشعيب.</strong>
                </p>
              ) : (
                <p>تم إرسال الإشعار إلى الطالب.</p>
              )}
            </>
          )
        }
      </Loaded>
    </Modal>
  );
}

export default StreamingNoticeDialog;
