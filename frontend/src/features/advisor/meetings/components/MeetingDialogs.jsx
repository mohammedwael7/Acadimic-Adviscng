import { useState } from "react";
import "../../../../shared/components/LogoutModal.css"; // أنماط الخلفية والصندوق
import "./MeetingDialogs.css";

function Modal({ title, onClose, children }) {
  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-box md-box" onClick={(e) => e.stopPropagation()}>
        <h3>{title}</h3>
        {children}
      </div>
    </div>
  );
}

function Actions({ confirmLabel, onConfirm, onCancel, busy, disabled }) {
  return (
    <div className="md-actions">
      <button type="button" className="app-btn app-btn-dark" onClick={onConfirm} disabled={busy || disabled}>
        {busy ? "..." : confirmLabel}
      </button>
      <button type="button" className="app-btn app-btn-outline" onClick={onCancel} disabled={busy}>
        إلغاء
      </button>
    </div>
  );
}

function InfoBox({ meeting, withType }) {
  return (
    <div className="md-info">
      <strong>
        {meeting.student}
        {meeting.studentCode ? ` · ${meeting.studentCode}` : ""}
      </strong>
      <small>
        {[meeting.date, meeting.time, withType ? meeting.type : null].filter(Boolean).join(" · ")}
      </small>
    </div>
  );
}

/* ---------- قبول / رفض ---------- */
const CONFIRM_TEXT = {
  accept: {
    title: "تأكيد قبول الموعد",
    desc: "سيُضاف اللقاء إلى المواعيد القادمة ويصل تأكيد إلى الطالب.",
    btn: "تأكيد القبول",
  },
  reject: {
    // نص الرفض مش في التصميم (اسألي الديزاينر)
    title: "تأكيد رفض الموعد",
    desc: "سيتم إلغاء طلب اللقاء وإشعار الطالب.",
    btn: "تأكيد الرفض",
  },
};

export function ConfirmDialog({ mode, meeting, onConfirm, onClose, busy }) {
  const t = CONFIRM_TEXT[mode];
  return (
    <Modal title={t.title} onClose={onClose}>
      <p className="md-desc">{t.desc}</p>
      <InfoBox meeting={meeting} withType />
      <Actions confirmLabel={t.btn} onConfirm={onConfirm} onCancel={onClose} busy={busy} />
    </Modal>
  );
}

/* ---------- اقتراح موعد بديل (تقويم) ---------- */
const WEEK = ["س", "ح", "ن", "ث", "ر", "خ", "ج"]; // السبت أول يوم
const pad = (n) => String(n).padStart(2, "0");

export function ProposeDialog({ meeting, onConfirm, onClose, busy }) {
  const [picked, setPicked] = useState("");

  const today = new Date();
  today.setHours(0, 0, 0, 0);
  const meetingDate = meeting.isoDate ? new Date(`${meeting.isoDate}T00:00:00`) : today;
  const base = meetingDate > today ? meetingDate : today;
  const year = base.getFullYear();
  const month = base.getMonth();

  const offset = (new Date(year, month, 1).getDay() + 1) % 7; // السبت = 0
  const days = new Date(year, month + 1, 0).getDate();
  const cells = [...Array(offset).fill(null), ...Array.from({ length: days }, (_, i) => i + 1)];
  const title = new Date(year, month, 1).toLocaleDateString("ar-EG", { month: "long", year: "numeric" });

  return (
    <Modal title="اقتراح موعد بديل" onClose={onClose}>
      <div className="md-cal">
        <div className="md-cal-title">{title}</div>
        <div className="md-cal-grid">
          {WEEK.map((d) => (
            <span key={d}>{d}</span>
          ))}
          {cells.map((d, i) => {
            if (!d) return <i key={`e${i}`} />;
            const value = `${year}-${pad(month + 1)}-${pad(d)}`;
            const past = new Date(year, month, d) < today;
            return (
              <button
                key={value}
                type="button"
                disabled={past}
                className={picked === value ? "sel" : ""}
                onClick={() => setPicked(value)}
              >
                {d.toLocaleString("ar-EG")}
              </button>
            );
          })}
        </div>
      </div>
      <Actions
        confirmLabel="تأكيد"
        onConfirm={() => onConfirm(picked)}
        onCancel={onClose}
        busy={busy}
        disabled={!picked}
      />
    </Modal>
  );
}

/* ---------- إضافة ملاحظة ---------- */
export function NoteDialog({ meeting, onSave, onClose, busy }) {
  const [text, setText] = useState("");
  const [error, setError] = useState("");

  const save = () => {
    if (!text.trim()) return setError("اكتب نص الملاحظة");
    onSave(text);
  };

  return (
    <Modal title="إضافة ملاحظة للقاء" onClose={onClose}>
      <p className="md-desc">هذه ملاحظة داخلية مرتبطة بهذا الطالب وهذا اللقاء.</p>
      <InfoBox meeting={meeting} />
      <div className="md-field">
        <label htmlFor="md-note">الملاحظة · مطلوبة</label>
        <textarea
          id="md-note"
          rows={3}
          placeholder="اكتب ملاحظة اللقاء"
          value={text}
          onChange={(e) => {
            setText(e.target.value);
            setError("");
          }}
        />
      </div>
      {error && <div className="alert-error">{error}</div>}
      <Actions confirmLabel="حفظ الملاحظة" onConfirm={save} onCancel={onClose} busy={busy} />
    </Modal>
  );
}

/* ---------- جدولة لقاء إرشادي ---------- */
export function ScheduleDialog({ student, onSave, onClose, busy, error }) {
  const [form, setForm] = useState({ student: student ?? "", date: "", time: "", type: "حضوري", topic: "" });
  const [localError, setLocalError] = useState("");

  const set = (k) => (e) => {
    setForm({ ...form, [k]: e.target.value });
    setLocalError("");
  };

  const save = () => {
    if (!form.student.trim() || !form.date || !form.time || !form.type)
      return setLocalError("أكمل الحقول المطلوبة (*)");
    onSave(form);
  };

  const sub = [student, "اللقاءات اختيارية"].filter(Boolean).join(" · ");

  return (
    <Modal title="جدولة لقاء إرشادي" onClose={onClose}>
      <p className="md-desc">{sub}</p>

      {/* حقل الطالب بيظهر بس لو النافذة اتفتحت من غير طالب محدد (إضافة مني) */}
      {!student && (
        <div className="md-field">
          <label htmlFor="md-student">الطالب *</label>
          <input id="md-student" value={form.student} onChange={set("student")} />
        </div>
      )}
      <div className="md-field">
        <label htmlFor="md-date">التاريخ *</label>
        <input id="md-date" type="date" value={form.date} onChange={set("date")} />
      </div>
      <div className="md-field">
        <label htmlFor="md-time">الوقت *</label>
        <input id="md-time" type="time" value={form.time} onChange={set("time")} />
      </div>
      <div className="md-field">
        <label htmlFor="md-type">نوع اللقاء *</label>
        <select id="md-type" value={form.type} onChange={set("type")}>
          <option value="حضوري">حضوري</option>
          <option value="عن بعد">عن بعد</option>
        </select>
      </div>
      <div className="md-field">
        <label htmlFor="md-topic">موضوع اللقاء</label>
        <input id="md-topic" value={form.topic} onChange={set("topic")} />
      </div>

      {(localError || error) && <div className="alert-error">{localError || error}</div>}
      <Actions confirmLabel="جدولة اللقاء" onConfirm={save} onCancel={onClose} busy={busy} />
    </Modal>
  );
}