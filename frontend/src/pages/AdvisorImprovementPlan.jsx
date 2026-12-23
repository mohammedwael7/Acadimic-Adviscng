import { useEffect, useState } from "react";
import { useNavigate, useOutletContext } from "react-router-dom";
import { AlertTriangle, CalendarDays, ChevronLeft, PencilLine, Target, Users } from "lucide-react";
import { Badge } from "../components/common/Shared";
import { val } from "../utils/format";
import {
  getImprovementPlan,
  saveImprovementPlan,
  closeImprovementPlan,
} from "../services/advisorService";
import "../components/common/LogoutModal.css";
import "../components/advisor/MeetingDialogs.css";
import "./Dashboard.css";
import "./AdvisorStudent.css";
import "./AdvisorImprovementPlan.css";

/* تاب خطة التحسين في ملف الطالب (تصميم 07a–07d)

  07a: مفيش خطة → حالة فاضية + زرار "إنشاء خطة تحسين"
  07b: إنشاء / تعديل الخطة (بنود مقترحة من النظام + فورم الخطة)
  07c: الخطة النشطة
  07d: نافذة إغلاق الخطة

الإنذار والمخاطر والبنود المقترحة وحد العبء جاية جاهزة من الباك (الفرونت مبيحسبش حاجة).
شكل البيانات في data/advisorStudentsDemo.js (DEMO_IMPROVEMENT)
*/

const ICONS = { retake: PencilLine, load: Target, summer: CalendarDays, meeting: Users };

const dateFmt = new Intl.DateTimeFormat("ar-EG-u-nu-latn", { day: "numeric", month: "long", year: "numeric" });
const fmtDate = (iso) => (iso ? dateFmt.format(new Date(`${iso}T00:00:00`)) : "");

/* ---------- أجزاء مشتركة ---------- */
function PlanItem({ item, children }) {
  const Icon = ICONS[item.kind] ?? PencilLine;
  return (
    <li className="ip-item">
      <span className="ip-item-icon"><Icon size={20} /></span>
      <div className="ip-item-text">
        <strong>{item.title}</strong>
        <small>{item.reason}</small>
      </div>
      <span className="ip-item-term">{item.term}</span>
      <div className="ip-item-action">{children}</div>
    </li>
  );
}

function WarningBanner({ warning }) {
  return (
    <section className="ip-warning" role="alert">
      <h3><AlertTriangle size={20} /> {warning.title}</h3>
      <p>{warning.text}</p>
    </section>
  );
}

function RisksCard({ risks }) {
  return (
    <section className="card">
      <h3 className="dash-head-solo">المخاطر المرصودة</h3>
      <p className="stu-lead">يرصدها النظام تلقائيًا من النتائج المنشورة والخطة الدراسية.</p>
      <div className="ip-risks">
        {risks.map((r) => (
          <article className="ip-risk" key={r.id}>
            <div className="ip-risk-head">
              <h4 className={`ip-risk-${r.severity?.type ?? "warning"}`}>
                <AlertTriangle size={20} /> {r.title}
              </h4>
              <div className="ip-risk-badges">
                {r.severity && <Badge type={r.severity.type}>{r.severity.label}</Badge>}
                {r.state && <Badge type={r.state.type}>{r.state.label}</Badge>}
              </div>
            </div>
            <p>{r.text}</p>
            <dl className="ip-rows">
              <div><dt>القياس</dt><dd>{r.measure}</dd></div>
              <div><dt>الخطوة المقترحة</dt><dd>{r.step}</dd></div>
            </dl>
          </article>
        ))}
      </div>
    </section>
  );
}

function WarningsLog({ warnings, note }) {
  return (
    <section className="card">
      <h3 className="dash-head-solo">سجل الإنذارات</h3>
      <div className="table-wrap m-hide-sm">
        <table className="courses-table ip-warn-table">
          <thead>
            <tr>
              <th>الفصل الدراسي</th>
              <th>الإنذار</th>
              <th>المعدل وقت الإنذار</th>
              <th>الحالة</th>
            </tr>
          </thead>
          <tbody>
            {warnings.map((w) => (
              <tr key={w.id}>
                <td>{w.term}</td>
                <td>{w.level}</td>
                <td>{w.gpa}</td>
                <td>{w.status && <Badge type={w.status.type}>{w.status.label}</Badge>}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <ul className="ip-warn-cards">
        {warnings.map((w) => (
          <li key={w.id}>
            <div>
              <strong>{w.term}</strong>
              {w.status && <Badge type={w.status.type}>{w.status.label}</Badge>}
            </div>
            <small>الإنذار: {w.level}  ·  المعدل وقت الإنذار: {w.gpa}</small>
          </li>
        ))}
      </ul>
      {note && <p className="note">{note}</p>}
    </section>
  );
}

/* ---------- 07b · إنشاء / تعديل الخطة ---------- */
const EMPTY_FORM = { goal: "", startDate: "", reviewDate: "", justification: "" };

function PlanForm({ data, onSaved }) {
  const { id } = useOutletContext();
  const plan = data.plan;
  const suggestions = data.suggestions ?? [];

  const [form, setForm] = useState(() =>
    plan
      ? { goal: plan.goal, startDate: plan.startDate, reviewDate: plan.reviewDate, justification: plan.justification }
      : { ...EMPTY_FORM, ...data.draft },
  );
  const [items, setItems] = useState(() => {
    if (plan) return plan.items ?? [];
    const defaults = suggestions.filter((s) => (data.defaultItems ?? []).includes(s.id));
    return data.meetingItem ? [...defaults, data.meetingItem] : defaults;
  });
  const [errors, setErrors] = useState({});
  const [busy, setBusy] = useState(false);
  const [serverError, setServerError] = useState("");

  const inPlan = (itemId) => items.some((i) => i.id === itemId);
  const set = (k) => (e) => setForm((f) => ({ ...f, [k]: e.target.value }));

  function validate() {
    const e = {};
    if (!form.goal.trim()) e.goal = "اكتب هدف الخطة";
    if (!form.startDate) e.startDate = "اختر تاريخ البدء";
    if (!form.reviewDate) e.reviewDate = "اختر تاريخ المراجعة";
    else if (form.startDate && form.reviewDate <= form.startDate) e.reviewDate = "تاريخ المراجعة لازم يكون بعد تاريخ البدء";
    if (!form.justification.trim()) e.justification = "اكتب مبرر المرشد";
    if (items.length === 0) e.items = "أضف بندًا واحدًا على الأقل للخطة";
    setErrors(e);
    return Object.keys(e).length === 0;
  }

  async function submit(e) {
    e.preventDefault();
    if (!validate()) return;
    setBusy(true);
    setServerError("");
    try {
      onSaved(await saveImprovementPlan(id, { ...form, items }));
    } catch (err) {
      setServerError(err.response?.data?.message || "تعذر حفظ الخطة");
    } finally {
      setBusy(false);
    }
  }

  return (
    <>
      {suggestions.length > 0 && (
        <section className="card">
          <h3 className="dash-head-solo">بنود مقترحة من النظام</h3>
          <ul className="ip-items">
            {suggestions.map((s) => (
              <PlanItem item={s} key={s.id}>
                {inPlan(s.id) ? (
                  <Badge type="success">مضاف للخطة</Badge>
                ) : (
                  <button type="button" className="ip-btn-sm" onClick={() => setItems((l) => [...l, s])}>
                    أضف للخطة
                  </button>
                )}
              </PlanItem>
            ))}
          </ul>
        </section>
      )}

      <form className="card ip-form" onSubmit={submit} noValidate>
        <h3 className="dash-head-solo">{plan ? "تعديل خطة التحسين" : "خطة تحسين جديدة"}</h3>

        <label className="ip-field">
          <span>الهدف *</span>
          <input value={form.goal} onChange={set("goal")} className={errors.goal ? "has-error" : ""} />
          {errors.goal && <small className="field-error">{errors.goal}</small>}
        </label>

        <div className="ip-field-row">
          <label className="ip-field">
            <span>تاريخ البدء *</span>
            <input type="date" value={form.startDate} onChange={set("startDate")} className={errors.startDate ? "has-error" : ""} />
            {errors.startDate && <small className="field-error">{errors.startDate}</small>}
          </label>
          <label className="ip-field">
            <span>تاريخ المراجعة *</span>
            <input type="date" value={form.reviewDate} onChange={set("reviewDate")} className={errors.reviewDate ? "has-error" : ""} />
            {errors.reviewDate && <small className="field-error">{errors.reviewDate}</small>}
          </label>
        </div>

        <label className="ip-field">
          <span>مبرر المرشد *</span>
          <input value={form.justification} onChange={set("justification")} className={errors.justification ? "has-error" : ""} />
          {errors.justification && <small className="field-error">{errors.justification}</small>}
        </label>

        <ul className="ip-items">
          {items.map((it) => (
            <PlanItem item={it} key={it.id}>
              <button type="button" className="ip-btn-sm" onClick={() => setItems((l) => l.filter((x) => x.id !== it.id))}>
                حذف البند
              </button>
            </PlanItem>
          ))}
        </ul>
        {errors.items && <small className="field-error">{errors.items}</small>}

        {data.loadNote && <p className="note">{data.loadNote}</p>}
        {serverError && <p className="alert-error">{serverError}</p>}

        <div className="ip-actions">
          {/* نافذة إضافة بند يدوي مش موجودة في التصميم لسه */}
          <button type="button" className="app-btn app-btn-outline" disabled title="بانتظار تصميم إضافة بند">
            إضافة بند <ChevronLeft size={16} />
          </button>
          <button type="submit" className="app-btn app-btn-accent" disabled={busy}>
            {busy ? "..." : "حفظ وإرسال للطالب"} <ChevronLeft size={16} />
          </button>
        </div>
      </form>
    </>
  );
}

/* ---------- 07d · نافذة إغلاق الخطة ---------- */
function ClosePlanDialog({ student, plan, onClose, onClosed }) {
  const { id } = useOutletContext();
  const [note, setNote] = useState("");
  const [busy, setBusy] = useState("");
  const [error, setError] = useState("");

  async function close(outcome) {
    setBusy(outcome);
    setError("");
    try {
      onClosed(await closeImprovementPlan(id, { outcome, note: note.trim() }));
    } catch (err) {
      setError(err.response?.data?.message || "تعذر إغلاق الخطة");
      setBusy("");
    }
  }

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-box md-box" role="dialog" aria-modal="true" onClick={(e) => e.stopPropagation()}>
        <h3>إغلاق خطة التحسين</h3>
        <p className="md-desc">اختر النتيجة، وتُحفظ الملاحظة مع الخطة.</p>
        <div className="md-info">
          <strong>{val(student?.name)}</strong>
          <small>خطة نشطة منذ {fmtDate(plan.startDate)}</small>
        </div>
        <label className="ip-field">
          <span>ملاحظة النتيجة</span>
          <input value={note} onChange={(e) => setNote(e.target.value)} placeholder="اكتب ملاحظة عن نتيجة الخطة" />
        </label>
        {error && <p className="alert-error">{error}</p>}
        <div className="md-actions">
          <button type="button" className="app-btn app-btn-dark" onClick={() => close("completed")} disabled={!!busy}>
            {busy === "completed" ? "..." : "اكتملت الخطة"}
          </button>
          <button type="button" className="app-btn app-btn-outline" onClick={() => close("cancelled")} disabled={!!busy}>
            {busy === "cancelled" ? "..." : "إلغاء الخطة"}
          </button>
        </div>
      </div>
    </div>
  );
}

/* ---------- التاب ---------- */
function AdvisorImprovementPlan() {
  const { id, student } = useOutletContext();
  const navigate = useNavigate();
  const [state, setState] = useState({ id: null, data: undefined });
  const [editing, setEditing] = useState(false);
  const [closing, setClosing] = useState(false);

  useEffect(() => {
    let alive = true;
    getImprovementPlan(id)
      .then((d) => alive && setState({ id, data: d }))
      .catch(() => alive && setState({ id, data: null }));
    return () => {
      alive = false;
    };
  }, [id]);

  const data = state.id === id ? state.data : undefined;
  if (data === undefined) return null;
  if (data === null) {
    return (
      <div className="empty-box">
        <strong>تعذر تحميل خطة التحسين</strong>
      </div>
    );
  }

  const plan = data.plan;
  const update = (d) => {
    setState({ id, data: d });
    setEditing(false);
    setClosing(false);
  };

  // 07b
  if (editing) {
    return (
      <>
        {data.warning && !plan && <WarningBanner warning={data.warning} />}
        <PlanForm data={data} onSaved={update} />
      </>
    );
  }

  return (
    <>
      {data.warning && !plan && <WarningBanner warning={data.warning} />}

      {plan ? (
        // 07c
        <section className="card">
          <h3 className="dash-head-solo">خطة التحسين</h3>
          <div className="ip-status">{plan.status && <Badge type={plan.status.type}>{plan.status.label}</Badge>}</div>
          <dl className="ip-rows ip-rows-plan">
            <div><dt>الهدف</dt><dd>{plan.goal}</dd></div>
            <div><dt>الفترة</dt><dd>{fmtDate(plan.startDate)} – {fmtDate(plan.reviewDate)}</dd></div>
            <div><dt>مبرر المرشد</dt><dd>{plan.justification}</dd></div>
          </dl>
          <ul className="ip-items">
            {(plan.items ?? []).map((it) => (
              <PlanItem item={it} key={it.id} />
            ))}
          </ul>
          <div className="ip-actions">
            {/* ترتيب الـ DOM من اليمين: الزرار الأساسي آخر واحد عشان يبقى على الشمال زي التصميم */}
            <button type="button" className="app-btn app-btn-outline" onClick={() => setClosing(true)}>
              إغلاق الخطة <ChevronLeft size={16} />
            </button>
            <button type="button" className="app-btn app-btn-outline" onClick={() => navigate("/advisor/meetings")}>
              جدولة لقاء <ChevronLeft size={16} />
            </button>
            <button type="button" className="app-btn app-btn-accent" onClick={() => setEditing(true)}>
              تعديل الخطة <ChevronLeft size={16} />
            </button>
          </div>
        </section>
      ) : (
        // 07a
        <section className="card">
          <h3 className="dash-head-solo">خطة التحسين</h3>
          <div className="empty-box ip-empty">
            <span className="empty-icon"><Users size={22} /></span>
            <strong>لا توجد خطة تحسين لهذا الطالب</strong>
            <p>تُضاف الخطة إذا رأيت أن الطالب يحتاج إليها. لا تظهر للطالب إلا بعد حفظها.</p>
          </div>
          <div className="ip-actions">
            <button type="button" className="app-btn app-btn-accent" onClick={() => setEditing(true)}>
              إنشاء خطة تحسين <ChevronLeft size={16} />
            </button>
          </div>
        </section>
      )}

      {data.risks?.length > 0 && <RisksCard risks={data.risks} />}
      {data.warnings?.length > 0 && <WarningsLog warnings={data.warnings} note={data.warningsNote} />}

      {closing && plan && (
        <ClosePlanDialog student={student} plan={plan} onClose={() => setClosing(false)} onClosed={update} />
      )}
    </>
  );
}

export default AdvisorImprovementPlan;
