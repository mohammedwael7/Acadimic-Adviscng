import { useEffect, useRef, useState } from "react";
import { Link } from "react-router-dom";
import { CalendarDays, ChevronLeft, ChevronsLeft, ChevronsRight, Check, Clock } from "lucide-react";
import { Badge } from "../../../shared/components/Shared";
import { val } from "../../../shared/utils/format";
import {
  getRegistration, addCourse, removeCourse, addFullPlan, submitRegistration,
} from "./registrationService";
import "../../../shared/styles/Dashboard.css";
import "./Registration.css";



/* شكل البيانات المتوقعة (أسماء افتراضية):
{
  term: "الفصل الدراسي الأول 2026 / 2027",
  level: "الثالث",
  isOpen: true,
  status: { label: "مسودة", type: "muted" },        // أو "لم تبدأ التسجيل بعد"
  period: "7–18 سبتمبر 2026", minHours: 12, maxHours: 18,
  selectedHours: 15,
  steps: { select: "current", submit: "todo", approve: "todo" },
  selected: [{ id, name, code, hours, prerequisite }],
  checks: ["المتطلبات السابقة...", "..."],          // نص التحقق من الباك
  suggested: [{ id, name, code, hours, prerequisite, canAdd }],
  catalog: { items: [...], page, pages }
}
*/

const STEPS = [
  { key: "select", title: "اختيار المقررات" },
  { key: "submit", title: "إرسال الطلب" },
  { key: "approve", title: "اعتماد التسجيل" },
];

function StepDot({ state }) {
  if (state === "done") return <span className="reg-dot reg-dot-done"><Check size={14} /></span>;
  if (state === "current") return <span className="reg-dot reg-dot-current"><Clock size={14} /></span>;
  return <span className="reg-dot reg-dot-todo"><span className="reg-dot-inner" /></span>;
}

function AddRows({ list, minRows, onAdd, busy }) {
  const count = Math.max(minRows, list.length);
  return (
    <div className="table-wrap">
      <table className="courses-table reg-table">
        <tbody>
          {Array.from({ length: count }).map((_, i) => {
            const c = list[i];
            return (
              <tr key={c?.id ?? i} className={c && c.canAdd === false ? "row-unmet" : ""}>
                <td>{c?.name ?? ""}</td>
                <td>{c?.code ?? ""}</td>
                <td>{c?.hours != null ? `${c.hours} ساعات` : ""}</td>
                <td>{c ? c.prerequisite || "---" : ""}</td>
                <td>
                  {c && (
                    <button
                      className="reg-add"
                      disabled={busy || c.canAdd === false}
                      onClick={() => onAdd(c.id)}
                    >
                      إضافة
                    </button>
                  )}
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}

function Registration() {
  const [data, setData] = useState(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState(null);


  const suggestedRef = useRef(null);

const scrollToCourses = () =>
  suggestedRef.current?.scrollIntoView({ behavior: "smooth", block: "start" });
  const load = (page = 1) =>
  getRegistration(page).then(setData).catch(() => setData(null));

  useEffect(() => {
    load();
  }, []);

  // ينفّذ أي إجراء ويعرض رسالة الخطأ لو الباك رفض
  const run = async (action) => {
    try {
      setBusy(true);
      setError(null);
      await action();
      await load();
    } catch (err) {
      setError(err.response?.data ?? { message: "تعذر تنفيذ الطلب" });
    } finally {
      setBusy(false);
    }
  };

  const selected = data?.selected ?? [];
  const suggested = data?.suggested ?? [];
  const catalog = data?.catalog?.items ?? [];
  const checks = data?.checks ?? [];
  const hasSelection = selected.length > 0;
  const canSubmit = hasSelection && !busy;

  return (
    <div className="dash">
      <div>
        <h1 className="dash-title">تسجيل المقررات</h1>
        <p className="dash-sub">
          {[data?.term, data?.level && `المستوى ${data.level}`].filter(Boolean).join(" · ")}
          {data && ` · ${data.isOpen ? "التسجيل مفتوح" : "التسجيل مغلق"}`}
        </p>
      </div>
      {/* حالة التسجيل */}
      <section className="card">
        <h3 className="dash-head-solo">حالة التسجيل · {val(data?.term)}</h3>

        {!hasSelection ? (
          <>
            <div className="reg-top-row">
              <Badge type="muted">لم تبدأ التسجيل بعد</Badge>
            </div>

            <div className="reg-stats">
              <div>
                <span>الساعات المعتمدة المختارة</span>
                <strong>{data?.selectedHours ?? 0}</strong>
              </div>
              <div>
                <span>عدد المقررات المختارة</span>
                <strong>{selected.length}</strong>
              </div>
            </div>

            <p className="note">
              فترة التسجيل: {val(data?.period)} · الحد الأقصى 18 ساعة · اختر مقررًا واحدًا على الأقل للإرسال
            </p>
          </>
        ) : (
          <>
            <div className="reg-top-row">
              {data?.status?.label && <Badge type={data.status.type}>{data.status.label}</Badge>}
            </div>

            <h2 className="big-line">
              {val(data?.selectedHours)} ساعة مختارة من حد أقصى {val(data?.maxHours)} ساعة
            </h2>

            <p className="note">
              فترة التسجيل: {val(data?.period)} · الحد الأدنى {val(data?.minHours)} ساعة · الحد الأقصى {val(data?.maxHours)} ساعة
            </p>

            <ul className="reg-steps">
              {STEPS.map(({ key, title }) => (
                <li key={key} className="reg-step-h">
                  <StepDot state={data?.steps?.[key] ?? "todo"} />
                  <div>
                    <strong>{title}</strong>
                    <small>
                      {{ done: "مكتمل", current: "قيد التنفيذ", todo: "لم يبدأ" }[data?.steps?.[key] ?? "todo"]}
                    </small>
                  </div>
                </li>
              ))}
            </ul>
          </>
        )}
      </section>

      {/* المقررات المختارة */}
      <section className="card">
        <h3 className="dash-head-solo">المقررات المختارة</h3>
        {hasSelection ? (
          <div className="table-wrap">
            <table className="courses-table reg-table">
              <thead>
                <tr>
                  <th>اسم المقرر</th><th>كود المقرر</th><th>الساعات</th><th>المتطلب</th><th></th>
                </tr>
              </thead>
              <tbody>
                {selected.map((c) => (
                  <tr key={c.id}>
                    <td>{c.name}</td>
                    <td>{c.code}</td>
                    <td>{c.hours} ساعات</td>
                    <td>{c.prerequisite || "---"}</td>
                    <td>
                      <button className="reg-remove" disabled={busy} onClick={() => run(() => removeCourse(c.id))}>
                        إزالة
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : (
          <div className="empty-box">
            <span className="empty-icon"><CalendarDays size={22} /></span>
            <strong>لم تختر أي مقررات بعد</strong>
            <p>
              استعرض مقررات المستوى {val(data?.level)} للفصل الأول وابدأ الاختيار.
            </p>
            <button className="app-btn app-btn-outline" onClick={scrollToCourses}>
                 استعرض المقررات <ChevronLeft size={14} />
            </button>
          </div>
        )}
      </section>

      {/* رسالة الخطأ من الباك */}
      {error && (
        <div className="reg-error">
          <strong>{error.message}</strong>
          {error.rule && <p>{error.rule}</p>}
        </div>
      )}

      {/* التحقق من التسجيل */}
      <section className={`reg-check ${hasSelection ? "ok" : ""}`}>
        <h4>التحقق من التسجيل</h4>
        {hasSelection ? (
          checks.map((t, i) => <p key={i}>✓ {t}</p>)
        ) : (
          <>
            <p>يمكنك إضافة المقررات وإزالتها قبل الإرسال.</p>
            <p>لا يمكن إضافة المقرر نفسه أكثر من مرة.</p>
            <p>راجع اختياراتك ثم أكّد إرسال طلب التسجيل.</p>
          </>
        )}
      </section>

      {/* المقررات المقترحة حسب الخطة */}
      <section className="card" ref={suggestedRef}>
           <h3 className="dash-head-solo">المقررات المقترحة حسب الخطة</h3>
        <AddRows list={suggested} minRows={6} busy={busy} onAdd={(id) => run(() => addCourse(id))} />
        <div className="card-btn-row">
          <button className="app-btn app-btn-accent" disabled={busy} onClick={() => run(addFullPlan)}>
            إضافة الخطة كاملة
          </button>
        </div>
      </section>

           {/* المقررات الدراسية */}
      <section className="card">
        <h3 className="dash-head-solo">المقررات الدراسية</h3>
        <AddRows list={catalog} minRows={5} busy={busy} onAdd={(id) => run(() => addCourse(id))} />

        {(data?.catalog?.pages ?? 0) > 0 && (
          <div className="reg-pages">
            <button
              className="reg-page-arrow"
              disabled={data.catalog.page <= 1}
              onClick={() => load(data.catalog.page - 1)}
              aria-label="السابق"
            >
              <ChevronsLeft size={16} />
            </button>

            {Array.from({ length: data.catalog.pages }).map((_, i) => (
              <button
                key={i}
                className={`reg-page ${data.catalog.page === i + 1 ? "active" : ""}`}
                onClick={() => load(i + 1)}
              >
                {i + 1}
              </button>
            ))}

            <button
              className="reg-page-arrow"
              disabled={data.catalog.page >= data.catalog.pages}
              onClick={() => load(data.catalog.page + 1)}
              aria-label="التالي"
            >
              <ChevronsRight size={16} />
            </button>
          </div>
        )}
      </section>

      {/* الأزرار السفلية */}
      <div className="reg-actions">
  <Link to="/study-plan" className="app-btn app-btn-outline">
    العودة إلى الخطة <ChevronLeft size={14} />
  </Link>
  <button
    className="app-btn app-btn-accent"
    disabled={!canSubmit}
    onClick={() => run(submitRegistration)}
  >
    إرسال طلب التسجيل
  </button>
</div>

      <p className="note">تبقى اختياراتك مسودة قابلة للتعديل حتى تؤكد إرسال طلب التسجيل.</p>
      <p className="dash-footer">جامعة الزقازيق · نظام الإرشاد الأكاديمي</p>
    </div>
  );
}

export default Registration;