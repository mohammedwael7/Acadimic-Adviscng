import { useState } from "react";
import { User } from "lucide-react";
import { Link, useParams } from "react-router-dom";
import MeetingDialog from "./MeetingDialog";
import CancelMeetingDialog from "../../../shared/components/CancelMeetingDialog";
import {
  Actions,
  Button,
  Card,
  Details,
  Empty,
  ErrorAlert,
  Field,
  Loaded,
  Modal,
  Page,
} from "../../../shared/ui";
import { useAction } from "../../../shared/hooks/useAction";
import { useApi } from "../../../shared/hooks/useApi";
import { addNote, completeMeeting, getMeeting, getNotes, markNoShow } from "../../../shared/services/followUp";
import { dateText, dateTimeText } from "../../../shared/utils/format";
import { MEETING_MODE, MEETING_STATUS } from "../../../shared/utils/labels";

function NoteDialog({ meeting, onClose, onDone }) {
  const [text, setText] = useState("");
  const [textError, setTextError] = useState();
  const { run, busy, error } = useAction();
  const save = async () => {
    if (!text.trim()) return setTextError("اكتب الملاحظة");
    if (
      await run(() =>
        addNote({ studentId: meeting.studentId, meetingId: meeting.meetingId, text: text.trim() }),
      )
    )
      onDone();
  };
  return (
    <Modal
      title="إضافة ملاحظة للقاء"
      text="هذه ملاحظة داخلية مرتبطة بهذا الطالب وهذا اللقاء."
      onClose={onClose}
      onSubmit={save}
      actions={
        <>
          <Button type="submit" variant="accent" busy={busy}>
            حفظ الملاحظة
          </Button>
          <Button onClick={onClose}>إلغاء</Button>
        </>
      }
    >
      <p className="note-box">
        <strong>{meeting.studentName}</strong>
        <small>{meeting.topic}</small>
      </p>
      <ErrorAlert error={error} />
      <Field
        label="الملاحظة · مطلوبة"
        as="textarea"
        placeholder="أضف ملاحظة اللقاء"
        value={text}
        error={textError}
        onChange={(e) => {
          setText(e.target.value);
          setTextError();
        }}
      />
    </Modal>
  );
}

const NoteList = ({ notes }) => (
  <ul className="rows">
    {notes.map((n) => (
      <li key={n.noteId}>
        <div className="grow">
          <strong>{n.text}</strong>
          <small>{dateText(n.createdAt)}</small>
        </div>
      </li>
    ))}
  </ul>
);

function Notes({ meeting, onAdd, query }) {
  return (
    <Loaded query={query}>
      {(all) => {
        const here = all.filter((n) => n.meetingId === meeting.meetingId);
        const others = all.filter((n) => n.meetingId !== meeting.meetingId);
        return (
          <>
            <Card
              title="ملاحظات هذا اللقاء"
              actions={
                <Button small onClick={onAdd}>
                  إضافة ملاحظة
                </Button>
              }
            >
              {here.length ? (
                <NoteList notes={here} />
              ) : (
                <Empty title="لا توجد ملاحظات لهذا اللقاء" text="تظهر ملاحظات المرشد هنا بعد حفظها." />
              )}
            </Card>
            <Card title="ملاحظات اللقاءات السابقة للطالب">
              {others.length ? (
                <NoteList notes={others} />
              ) : (
                <p className="muted">لا توجد ملاحظات أقدم ضمن سجل هذا الطالب.</p>
              )}
            </Card>
          </>
        );
      }}
    </Loaded>
  );
}

function Meeting({ meeting: m, query }) {
  const [dialog, setDialog] = useState(null); // place, cancel or note
  const notes = useApi(() => getNotes(m.studentId), m.studentId);
  const { run, busy, error } = useAction();
  const isRequest = m.status === "Requested";
  const isScheduled = m.status === "Scheduled";
  const close = () => setDialog(null);

  const finish = (change) =>
    run(async () => {
      try {
        query.setData(await change(m));
      } catch (e) {
        if (e.status === 409) query.reload();
        throw e;
      }
    });

  return (
    <>
      <Card title={m.studentName} badge={MEETING_STATUS[m.status]}>
        <div className="person">
          <span className="tile-icon">
            <User size={24} />
          </span>
          <p className="muted">
            {m.programName && `${m.programName} · `}
            <Link className="text-link" to={`/advisor/students/${m.studentId}`}>
              عرض الملف
            </Link>
          </p>
        </div>
        <Details
          rows={[
            ["الموضوع", m.topic],
            ["ملاحظة الطالب", m.studentNote],
            ["تاريخ الطلب", dateText(m.requestedAt)],
            ["الموعد", m.scheduledAt ? dateTimeText(m.scheduledAt) : isRequest && "يحدده المرشد"],
            ["المكان", m.location ? `${m.location} · ${MEETING_MODE[m.mode]}` : isRequest && "يحدده المرشد"],
            ["سبب الإلغاء", m.cancelReason],
          ].filter(([, v]) => v)}
        />
        <ErrorAlert error={error} />
        {isRequest && (
          <Actions>
            <Button onClick={() => setDialog("cancel")}>رفض</Button>
            <Button variant="accent" onClick={() => setDialog("place")}>
              تحديد الموعد والمكان
            </Button>
          </Actions>
        )}
        {isScheduled && (
          <Actions>
            <Button busy={busy} onClick={() => setDialog("cancel")}>
              إلغاء اللقاء
            </Button>
            <Button busy={busy} onClick={() => finish(markNoShow)}>
              لم يحضر الطالب
            </Button>
            <Button busy={busy} onClick={() => setDialog("place")}>
              إعادة الجدولة
            </Button>
            <Button variant="accent" busy={busy} onClick={() => finish(completeMeeting)}>
              تم عقد اللقاء
            </Button>
          </Actions>
        )}
      </Card>
      <Notes meeting={m} query={notes} onAdd={() => setDialog("note")} />
      {dialog === "place" && (
        <MeetingDialog meeting={m} onClose={close} onDone={query.setData} onStale={query.reload} />
      )}
      {dialog === "cancel" && (
        <CancelMeetingDialog
          meeting={m}
          onClose={close}
          onDone={query.setData}
          onStale={query.reload}
          {...(isRequest
            ? {
                title: "رفض طلب اللقاء",
                text: "يُسجَّل الطلب «ملغي» ويصل السبب إلى الطالب في إشعار.",
                label: "سبب الرفض · إلزامي",
                confirmText: "تأكيد الرفض",
              }
            : {
                title: "إلغاء اللقاء",
                text: "يصل السبب إلى الطالب في إشعار.",
                label: "سبب الإلغاء · إلزامي",
                confirmText: "تأكيد الإلغاء",
              })}
        />
      )}
      {dialog === "note" && (
        <NoteDialog
          meeting={m}
          onClose={close}
          onDone={() => {
            close();
            notes.reload();
          }}
        />
      )}
    </>
  );
}

function MeetingDetails() {
  const { id } = useParams();
  const query = useApi(() => getMeeting(id), id);
  return (
    <Page
      title="تفاصيل اللقاء"
      subtitle={
        <Link className="text-link" to="/advisor/meetings">
          اللقاءات والملاحظات
        </Link>
      }
    >
      <Loaded query={query}>{(m) => <Meeting meeting={m} query={query} />}</Loaded>
    </Page>
  );
}

export default MeetingDetails;
