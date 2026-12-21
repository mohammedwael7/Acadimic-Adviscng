import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { CalendarDays, ChevronLeft, ChevronsLeft, ChevronsRight, Check, Clock, ShieldAlert } from "lucide-react";
import { Badge, val } from "../components/common/Shared";
import {
  getRegistration, addCourse, removeCourse, addFullPlan, submitRegistration, editRegistration,
} from "../services/registrationService";
import "./Dashboard.css";
import "./Registration.css";

/* شكل البيانات المتوقعة من الباك:
{
  term: "الفصل الدراسي الأول 2026 / 2027",
  semester: "الفصل الدراسي الأول",      // يظهر في صفحة التأكيد
  level: "الثالث",
  isOpen: true,
  submitted: false,                      // true بعد إرسال الطلب
  canEdit: true,                         // هل ما زال التعديل متاحًا بعد الإرسال
  editUntil: "22 سبتمبر 2026",           // آخر موعد للتعديل
  registeredAt: "15 سبتمبر 2026",        // تاريخ التسجيل
  status: { label: "مسودة", type: "muted" },
  period: "7–18 سبتمبر 2026", minHours: 12, maxHours: 18,
  selectedHours: 15,
  steps: { select: "current", submit: "todo", approve: "todo" },
  selected: [{ id, name, code, hours, prerequisite }],
  checks: ["..."],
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
  const [browsing, setBrowsing] = useState(false); // هل ضغط الطالب على "استعرض المقررات"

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

  const startBrowsing = () => {
    setBrowsing(true);
    window.scrollTo({ top: 0, behavior: "smooth" });
  };

  const selected = data?.selected ?? [];
  const suggested = data?.suggested ?? [];
  const catalog = data?.catalog?.items ?? [];
  const checks = data?.checks ?? [];
  const hasSelection = selected.length > 0;
  const canSubmit = hasSelection && !busy;

  // الشاشة الثانية (الجداول) تظهر لو عنده اختيارات أو ضغط "استعرض المقررات"
  const showCourses = hasSelection || browsing;

  /* ============ الصفحة الثانية: بعد إرسال الطلب ============ */
  const isSubmitted = data?.submitted === true;

  if (isSubmitted) {
    const canEdit = data?.canEdit !== false;

    return (
      <div className="dash">
        <div>
          <h1 className="dash-title">تسجيل المقررات</h1>
          <p className="dash-sub">
            {[data?.level && `المستوى ${data.level}`, data?.term].filter(Boolean).join(" · ")}
          </p>
        </div>

        {/* رسالة النجاح */}
        <section className="card">
          <div className="reg-top-row">
            <Badge type="success">تم التسجيل</Badge>
          </div>

          <div className="reg-success">
            <span className="reg-success-icon"><Check size={20} /></span>
            <div>
              <h2 className="big-line">تم تسجيل المقررات بنجاح</h2>
              <p className="note">
                تم إرسال تسجيلك للفصل الدراسي الأول بنجاح، يمكنك مراجعة المقررات المسجلة وتعديلها خلال فترة التعديل المتاحة.
              </p>
            </div>
          </div>

          <div className="reg-stats reg-stats-5">
            <div>
              <span>المستوى الدراسي</span>
              <strong>{data?.level ? `المستوى ${data.level}` : "---"}</strong>
            </div>
            <div>
              <span>الفصل الدراسي</span>
              <strong>{val(data?.semester)}</strong>
            </div>
            <div>
              <span>تاريخ التسجيل</span>
              <strong>{val(data?.registeredAt)}</strong>
            </div>
            <div>
              <span>عدد المقررات</span>
              <strong>{selected.length}</strong>
            </div>
            <div>
              <span>الساعات المسجلة</span>
              <strong>{val(data?.selectedHours)}</strong>
            </div>
          </div>

          {canEdit && (
            <div className="card-btn-row">
              <button
                className="app-btn app-btn-accent"
                disabled={busy}
                onClick={() => run(editRegistration)}
              >
                تعديل التسجيل <ChevronLeft size={14} />
              </button>
            </div>
          )}

          {canEdit && data?.editUntil && (
            <p className="reg-edit-note">فترة التعديل مفتوحة حتى {data.editUntil}</p>
          )}
          {!canEdit && (
            <p className="reg-edit-note reg-edit-note-closed">
              انتهت فترة التسجيل، ولا يمكن تعديل المقررات المسجلة.
            </p>
          )}

          {error && (
            <div className="reg-error">
              <strong>{error.message}</strong>
              {error.rule && <p>{error.rule}</p>}
            </div>
          )}
        </section>

        {/* المقررات المسجلة */}
        <section className="card">
          <h3 className="dash-head-solo">المقررات المسجلة</h3>
          <p className="note">
            تم تسجيل هذه المقررات للفصل الدراسي الأول. استخدم «تعديل التسجيل» لإجراء تغييرات.
          </p>
          <div className="table-wrap">
            <table className="courses-table reg-table">
              <thead>
                <tr>
                  <th>اسم المقرر</th>
                  <th>كود المقرر</th>
                  <th>الساعات</th>
                  <th>المتطلب</th>
                  <th>الحالة</th>
                </tr>
              </thead>
              <tbody>
                {selected.map((c) => (
                  <tr key={c.id}>
                    <td>{c.name}</td>
                    <td>{c.code}</td>
                    <td>{c.hours} ساعات</td>
                    <td>{c.prerequisite || "---"}</td>
                    <td><Badge type="success">مسجل</Badge></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>

        <p className="dash-footer">جامعة الزقازيق · نظام الإرشاد الأكاديمي</p>
      </div>
    );
  }

  /* ============ التسجيل مغلق (ولم يُرسل الطالب طلبًا) ============ */
  if (data && data.isOpen === false) {
    return (
      <div className="dash">
        <div>
          <h1 className="dash-title">تسجيل المقررات</h1>
          <p className="dash-sub">
            {[data?.level && `المستوى ${data.level}`, data?.term, "التسجيل مغلق"].filter(Boolean).join(" · ")}
          </p>
        </div>

        <section className="card">
          <div className="reg-top-row">
            <Badge type="muted">التسجيل مغلق</Badge>
          </div>

          <div className="reg-success">
            <span className="reg-success-icon reg-closed-icon"><ShieldAlert size={20} /></span>
            <div>
              <h2 className="big-line">انتهت فترة تسجيل المقررات</h2>
              <p className="note">
                عذرًا، انتهت فترة تسجيل المقررات للفصل الدراسي الأول، لا يمكنك تسجيل أو تعديل المقررات في الوقت الحالي.
              </p>
            </div>
          </div>

          <div className="reg-stats reg-stats-5">
            <div>
              <span>المستوى الدراسي</span>
              <strong>{data?.level ? `المستوى ${data.level}` : "---"}</strong>
            </div>
            <div>
              <span>الفصل الدراسي</span>
              <strong>{val(data?.semester)}</strong>
            </div>
            <div>
              <span>حالة التسجيل</span>
              <strong>{hasSelection ? "مسودة لم تُرسل" : "لم يتم التسجيل"}</strong>
            </div>
            <div>
              <span>بداية الفترة</span>
              <strong>{val(data?.periodStart)}</strong>
            </div>
            <div>
              <span>نهاية الفترة</span>
              <strong>{val(data?.periodEnd)}</strong>
            </div>
          </div>
        </section>

        <section className="reg-notice">
          <h4><ShieldAlert size={16} /> التسجيل غير متاح حاليًا</h4>
          <p>
            {hasSelection
              ? "انتهت المهلة المحددة قبل إرسال طلبك، لذلك لم يتم تسجيل المقررات التي اخترتها. للتسجيل، يرجى التواصل مع المرشد الأكاديمي أو إدارة شؤون الطلاب."
              : "انتهت المهلة المحددة لتسجيل المقررات. إذا كنت بحاجة إلى تسجيل المقررات، يرجى التواصل مع المرشد الأكاديمي أو إدارة شؤون الطلاب."}
          </p>
          <Link to="/advising" className="app-btn app-btn-accent">
            <ChevronLeft size={14} /> التواصل مع المرشد الأكاديمي
          </Link>
        </section>

        {hasSelection && (
          <section className="card">
            <h3 className="dash-head-solo">المقررات التي اخترتها (لم تُرسل)</h3>
            <p className="note">
              {selected.length} مقررات · {val(data?.selectedHours)} ساعة. هذه المقررات غير مسجلة لأن الطلب لم يُرسل قبل انتهاء الفترة.
            </p>
            <div className="table-wrap">
              <table className="courses-table reg-table">
                <thead>
                  <tr>
                    <th>اسم المقرر</th>
                    <th>كود المقرر</th>
                    <th>الساعات</th>
                    <th>المتطلب</th>
                    <th>الحالة</th>
                  </tr>
                </thead>
                <tbody>
                  {selected.map((c) => (
                    <tr key={c.id}>
                      <td>{c.name}</td>
                      <td>{c.code}</td>
                      <td>{c.hours} ساعات</td>
                      <td>{c.prerequisite || "---"}</td>
                      <td><Badge type="warning">غير مسجل</Badge></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>
        )}

        <section className="card">
          <h3 className="dash-head-solo">المقررات المقترحة للفصل الدراسي الأول</h3>
          <p className="note">توصيات للمستوى {val(data?.level)} للاطلاع فقط، هذه المقررات غير مسجلة.</p>
          <div className="table-wrap">
            <table className="courses-table reg-table">
              <thead>
                <tr>
                  <th>اسم المقرر</th>
                  <th>كود المقرر</th>
                  <th>الساعات</th>
                  <th>المتطلب</th>
                  <th>الحالة</th>
                </tr>
              </thead>
              <tbody>
                {suggested.map((c) => (
                  <tr key={c.id}>
                    <td>{c.name}</td>
                    <td>{c.code}</td>
                    <td>{c.hours} ساعات</td>
                    <td>{c.prerequisite || "---"}</td>
                    <td><Badge type="muted">متاح</Badge></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>

        <p className="dash-footer">جامعة الزقازيق · نظام الإرشاد الأكاديمي</p>
      </div>
    );
  }

  /* ============ الصفحة الأولى: اختيار المقررات ============ */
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

        <div className="reg-top-row">
          {hasSelection ? (
            data?.status?.label && <Badge type={data.status.type}>{data.status.label}</Badge>
          ) : (
            <Badge type="muted">لم تبدأ التسجيل بعد</Badge>
          )}
        </div>

        <h2 className="big-line">
          {val(data?.selectedHours ?? 0)} ساعة مختارة من حد أقصى {val(data?.maxHours ?? 18)} ساعة
        </h2>

        <p className="note">
          فترة التسجيل: {val(data?.period)} · الحد الأدنى {val(data?.minHours)} ساعة · الحد الأقصى {val(data?.maxHours)} ساعة
        </p>

        <ul className="reg-steps">
          {STEPS.map(({ key, title }) => {
            // لو لسه ما اختارش حاجة: أول خطوة "قيد التنفيذ" والباقي "لم يبدأ"
            const state = data?.steps?.[key] ?? (key === "select" ? "current" : "todo");
            return (
              <li key={key} className="reg-step-h">
                <StepDot state={state} />
                <div>
                  <strong>{title}</strong>
                  <small>{{ done: "مكتمل", current: "قيد التنفيذ", todo: "لم يبدأ" }[state]}</small>
                </div>
              </li>
            );
          })}
        </ul>
      </section>

      {/* المقررات المختارة (تُضاف فيها المقررات فور الضغط على "إضافة") */}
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
            {showCourses ? (
              <p>اختر من المقررات المقترحة أو الدراسية بالأسفل.</p>
            ) : (
              <>
                <p>استعرض مقررات المستوى {val(data?.level)} للفصل الأول وابدأ الاختيار.</p>
                <button className="app-btn app-btn-outline" onClick={startBrowsing}>
                  استعرض المقررات <ChevronLeft size={14} />
                </button>
              </>
            )}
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

      {/* الجداول: تظهر بعد "استعرض المقررات" */}
      {showCourses && (
        <>
          <section className="card">
            <h3 className="dash-head-solo">المقررات المقترحة حسب الخطة</h3>
            <AddRows list={suggested} minRows={6} busy={busy} onAdd={(id) => run(() => addCourse(id))} />
            <div className="card-btn-row">
              <button className="app-btn app-btn-accent" disabled={busy} onClick={() => run(addFullPlan)}>
                إضافة الخطة كاملة
              </button>
            </div>
          </section>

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
        </>
      )}

      {/* الأزرار السفلية */}
      <div className="reg-actions">
        {browsing && !hasSelection ? (
          <button className="app-btn app-btn-outline" onClick={() => setBrowsing(false)}>
            رجوع <ChevronLeft size={14} />
          </button>
        ) : (
          <Link to="/study-plan" className="app-btn app-btn-outline">
            العودة إلى الخطة <ChevronLeft size={14} />
          </Link>
        )}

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