import { useState } from "react";
import { useAction } from "../hooks/useAction";
import { cancelMeeting } from "../services/followUp";
import { dateText } from "../utils/format";
import { Button, ErrorAlert, Field, Modal } from "../ui";

/** Cancelling and refusing are one step in the API, and both need a reason. */
function CancelMeetingDialog({ meeting, title, text, label, confirmText, onClose, onDone, onStale }) {
  const [reason, setReason] = useState("");
  const [reasonError, setReasonError] = useState();
  const { run, busy, error } = useAction();

  const submit = async () => {
    if (!reason.trim()) return setReasonError("اكتب السبب");
    const changed = await run(async () => {
      try {
        return await cancelMeeting(meeting, reason.trim());
      } catch (e) {
        if (e.status === 409) onStale();
        throw e;
      }
    });
    if (!changed) return;
    onDone(changed);
    onClose();
  };

  return (
    <Modal
      title={title}
      text={text}
      onClose={onClose}
      onSubmit={submit}
      actions={
        <>
          <Button type="submit" variant="dark" busy={busy}>
            {confirmText}
          </Button>
          <Button onClick={onClose}>إلغاء</Button>
        </>
      }
    >
      <p className="note-box">
        <strong>{meeting.studentName}</strong>
        <small>
          {meeting.status === "Requested"
            ? `طلب بتاريخ ${dateText(meeting.requestedAt)}`
            : `لقاء بتاريخ ${dateText(meeting.scheduledAt)}`}
        </small>
      </p>
      <ErrorAlert error={error} />
      <Field
        label={label}
        as="textarea"
        rows={2}
        placeholder={meeting.status === "Requested" ? "اكتب سبب الرفض" : "اكتب سبب الإلغاء"}
        value={reason}
        error={reasonError}
        onChange={(e) => {
          setReason(e.target.value);
          setReasonError();
        }}
      />
    </Modal>
  );
}

export default CancelMeetingDialog;
