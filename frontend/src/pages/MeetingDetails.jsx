import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import { User, Search } from "lucide-react";
import MeetingBadge from "../components/advisor/MeetingBadge";
import { ConfirmDialog, ProposeDialog, NoteDialog } from "../components/advisor/MeetingDialogs";
import {
  getAdvisorMeeting, acceptMeeting, rejectMeeting, proposeMeeting, addMeetingNote,
} from "../services/advisorMeetingsService";
import "./Dashboard.css";
import "./AdvisorMeetings.css";

/* شكل البيانات المتوقعة من الباك (أسماء افتراضية):
{
  id, student, studentCode, program, isoDate, date, time, type,
  status: "scheduled" | "pending" | "completed" | "cancelled", statusLabel,
  notes: [{ id, text, date }],
  previousNotes: [{ id, date, type, text }]
}
*/

function MeetingDetails() {
  const { id } = useParams();
  const [m, setM] = useState(null);
  const [dialog, setDialog] = useState(null); // accept | reject | propose | note
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  const load = () =>
    getAdvisorMeeting(id)
      .then(setM)
      .catch(() => setM(null));

 useEffect(() => {
  load();
  // eslint-disable-next-line react-hooks/exhaustive-deps
}, [id]);

  const run = async (fn) => {
    try {
      setBusy(true);
      setError("");
      await fn();
      await load();
    } catch (err) {
      setError(err.response?.data?.message || "تعذر تنفيذ الطلب");
    } finally {
      setBusy(false);
      setDialog(null);
    }
  };

  const notes = m?.notes ?? [];
  const previous = m?.previousNotes ?? [];

  return (
    <div className="dash">
      <div>
        <h1 className="dash-title">تفاصيل اللقاء</h1>
        <p className="dash-sub">البيانات والملاحظات المرتبطة بالموعد والطالب</p>
      </div>

      {error && <div className="alert-error">{error}</div>}

      {/* بيانات اللقاء */}
      <section className="card">
        <div className="md-person">
          <div className="md-person-main">
            <span className="md-avatar"><User size={26} /></span>
            <div>
              <h2 className="md-name">{m?.student ?? ""}</h2>
              <span className="md-sub">{m?.studentCode ?? ""}</span>
              <span className="md-sub">{m?.program ?? ""}</span>
            </div>
          </div>
          {m && <MeetingBadge status={m.status} label={m.statusLabel} />}
        </div>

        <div className="md-facts">
          <div><small>تاريخ اللقاء</small><strong>{m?.date ?? ""}</strong></div>
          <div><small>الوقت</small><strong>{m?.time ?? ""}</strong></div>
          <div><small>نوع اللقاء</small><strong>{m?.type ?? ""}</strong></div>
        </div>

        {m?.status === "pending" && (
          <div className="md-actions-row">
            <button className="app-btn app-btn-dark" onClick={() => setDialog("accept")}>قبول</button>
            <button className="app-btn app-btn-outline" onClick={() => setDialog("reject")}>رفض</button>
            <button className="app-btn app-btn-outline" onClick={() => setDialog("propose")}>اقتراح وقت آخر</button>
          </div>
        )}
      </section>

      {/* ملاحظات هذا اللقاء */}
      <section className="card">
        <div className="dash-head">
          <h3>ملاحظات هذا اللقاء</h3>
          <button className="app-btn app-btn-outline am-note-btn" onClick={() => setDialog("note")} disabled={!m}>
            إضافة ملاحظة
          </button>
        </div>
        {notes.length === 0 ? (
          <div className="md-empty">
            <span className="empty-icon"><Search size={20} /></span>
            <strong>لا توجد ملاحظات لهذا اللقاء</strong>
            <small>تظهر ملاحظات المرشد هنا بعد حفظها.</small>
          </div>
        ) : (
          notes.map((n) => (
            <div className="md-note" key={n.id}>
              <p>{n.text}</p>
              <small>{n.date}</small>
            </div>
          ))
        )}
      </section>

      {/* ملاحظات اللقاءات السابقة */}
      <section className="card">
        <h3 className="dash-head-solo">ملاحظات اللقاءات السابقة للطالب</h3>
        {previous.length === 0 ? (
          <p className="note">لا توجد ملاحظات أقدم ضمن سجل هذا الطالب.</p>
        ) : (
          previous.map((n) => (
            <div className="md-note" key={n.id}>
              <strong>{n.date} · لقاء {n.type}</strong>
              <p>{n.text}</p>
            </div>
          ))
        )}
      </section>

      {/* النوافذ */}
      {(dialog === "accept" || dialog === "reject") && m && (
        <ConfirmDialog
          mode={dialog}
          meeting={m}
          busy={busy}
          onClose={() => setDialog(null)}
          onConfirm={() => run(() => (dialog === "accept" ? acceptMeeting(id) : rejectMeeting(id)))}
        />
      )}
      {dialog === "propose" && m && (
        <ProposeDialog
          meeting={m}
          busy={busy}
          onClose={() => setDialog(null)}
          onConfirm={(date) => run(() => proposeMeeting(id, date))}
        />
      )}
      {dialog === "note" && m && (
        <NoteDialog
          meeting={m}
          busy={busy}
          onClose={() => setDialog(null)}
          onSave={(text) => run(() => addMeetingNote(id, text))}
        />
      )}
    </div>
  );
}

export default MeetingDetails;