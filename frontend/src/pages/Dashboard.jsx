import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import {
  ClipboardCheck, Award, ClipboardList, GraduationCap, ShieldCheck,
  ChevronLeft, CalendarPlus, PenLine, FileText,
  Check, Clock, Calendar,
} from "lucide-react";
import { getDashboard } from "../services/dashboardService";
import "./Dashboard.css";

/* شكل البيانات اللي بيرجعها getDashboard() (بعد الـ mapper في dashboardService):
{
  student: { firstName, level, department, semester, year },
  registration: { open, deadline, statusLabel, draftHours, maxHours,
                  steps: { review, select, submit }  // كل واحدة: "done" | "current" | "todo"
                },
  summary: { gpa, earnedHours, progressPercent, academicStatus: { label, type } },
  graduation: { earned, total, requirements: { university, college, major, elective } },
      // كل requirement: { done, total }
  plan: { earned, inProgress, remaining, planned },
  currentCourses: [{ id, name, code, hours, status: { label, type } }],
  meeting: { advisor, date, place } | null,
  advisorNote: string | undefined,
  warnings: { count },
  transcript: { lastSemester, semesterGpa, semesterHours, gpa }
}
*/

const val = (v, suffix = "") => (v === undefined || v === null ? "" : `${v}${suffix}`);

const GRAD_ROWS = [
  { key: "university", label: "متطلبات الجامعة" },
  { key: "college", label: "متطلبات الكلية" },
  { key: "major", label: "متطلبات التخصص" },
  { key: "elective", label: "مقررات اختيارية" },
];

const REG_STEPS = [
  { key: "review", title: "مراجعة الخطة والمتطلبات" },
  { key: "select", title: "اختيار المقررات" },
  { key: "submit", title: "إرسال الطلب للمرشد" },
];

const PLAN_TILES = [
  { key: "earned", label: "مكتسبة", color: "var(--success)" },
  { key: "inProgress", label: "قيد الدراسة", color: "var(--primary)" },
  { key: "remaining", label: "متبقية دون تسجيل", color: "var(--text-muted)" },
  { key: "planned", label: "مخطط لها", color: "var(--accent)" },
];

const QUICK_ACTIONS = [
  { label: "تسجيل المقررات", path: "/course-registration", icon: PenLine },
  { label: "الخطة الدراسية", path: "/study-plan", icon: ClipboardList },
  { label: "السجل الأكاديمي", path: "/transcript", icon: FileText },
  { label: "طلب اجتماع", path: "/advising", icon: CalendarPlus },
];

function SectionHead({ title, to }) {
  return (
    <div className="dash-head">
      <h3>{title}</h3>
      {to && (
        <Link to={to} className="dash-link">
          عرض الكل <ChevronLeft size={14} />
        </Link>
      )}
    </div>
  );
}

const BADGE_TYPES = ["success", "warning", "error", "info", "muted"];

function Badge({ type = "muted", children }) {
  const t = BADGE_TYPES.includes(type) ? type : "muted";
  return <span className={`badge badge-${t}`}>{children}</span>;
}

function Progress({ percent }) {
  return (
    <div className="progress">
      <div className="progress-fill" style={{ width: `${percent}%` }} />
    </div>
  );
}

// الأيقونة بتتحدد من حالة الخطوة الفعلية (done / current / todo)
function StepIcon({ state }) {
  if (state === "done")
    return <span className="reg-dot reg-dot-done"><Check size={14} /></span>;
  if (state === "current")
    return <span className="reg-dot reg-dot-current"><Clock size={14} /></span>;
  return <span className="reg-dot reg-dot-todo"><span className="reg-dot-inner" /></span>;
}

function InfoRow({ label, value }) {
  return (
    <div className="info-row">
      <span className="info-label">{label}</span>
      <span className="info-value">{value}</span>
    </div>
  );
}

function Dashboard() {
  const [data, setData] = useState(null);

  useEffect(() => {
    getDashboard()
      .then(setData)
      .catch(() => setData(null)); // لحد ما الباك يجهز الصفحة بتفضل فاضية
  }, []);

  const student = data?.student;
  const reg = data?.registration;
  const summary = data?.summary;
  const grad = data?.graduation;
  const plan = data?.plan;
  const courses = data?.currentCourses ?? [];
  const meeting = data?.meeting;
  const transcript = data?.transcript;

  const metaLine = [
    student?.level,
    student?.department,
    student?.semester,
    student?.year,
  ].filter(Boolean).join(" · ");

  // ساعات المسودة: من الباك لو موجودة، وإلا نجمعها من المقررات المعروضة
  const draftHours =
    reg?.draftHours ?? courses.reduce((s, c) => s + (Number(c.hours) || 0), 0);

  return (
    <div className="dash">
      {/* العنوان */}
      <div>
        <h1 className="dash-title">الرئيسية</h1>
        <p className="dash-sub">نظرة شاملة على مسيرتك الأكاديمية</p>
      </div>

      <div>
        <h2 className="dash-welcome">
          أهلًا {student?.firstName ?? ""}، مسيرتك الأكاديمية بين يديك
        </h2>
        <p className="dash-sub">{metaLine}</p>
      </div>

      {/* البانر: ثابت دايمًا، والتاريخ بس بيتغير */}
      <section className="banner">
        <span className="banner-icon"><ClipboardCheck size={26} /></span>
        <div className="banner-text">
          <small>مطلوب منك الآن</small>
          <h3>أكمل تسجيل مقررات الفصل الجديد</h3>
          <p>
            فترة التسجيل مفتوحة حتى {reg?.deadline ?? ""}. راجع اختياراتك وأرسلها للمرشد.
          </p>
        </div>
        <Link to="/course-registration" className="app-btn app-btn-accent banner-btn">
          استكمال التسجيل <ChevronLeft size={14} />
        </Link>
      </section>

      {/* الكروت الأربعة */}
      <div className="stats">
        <div className="stat-card">
          <strong>{val(summary?.gpa)}</strong>
          <span><i><Award size={18} /></i> المعدل التراكمي</span>
        </div>
        <div className="stat-card">
          <strong>{val(summary?.earnedHours)}</strong>
          <span><i><ClipboardList size={18} /></i> الساعات المكتسبة</span>
        </div>
        <div className="stat-card">
          <strong>{val(summary?.progressPercent, "%")}</strong>
          <span><i><GraduationCap size={18} /></i> التقدم نحو التخرج</span>
        </div>
        <div className="stat-card">
          <strong className={`status-${summary?.academicStatus?.type ?? ""}`}>
            {val(summary?.academicStatus?.label)}
          </strong>
          <span><i><ShieldCheck size={18} /></i> الحالة الأكاديمية</span>
        </div>
      </div>

      {/* تنبيهات أكاديمية (بتظهر بس لو فيه إنذار نشط) */}
      {data?.warnings?.count > 0 && (
        <section className="card">
          <SectionHead title="تنبيهات أكاديمية" to="/warnings" />
          <div className="empty-box">
            <p>لديك {data.warnings.count} إنذار نشط</p>
          </div>
        </section>
      )}

      {/* متطلبات التخرج | تسجيل المقررات */}
      <div className="grid-2">
        <section className="card">
          <SectionHead title="متطلبات التخرج" to="/graduation-progress" />
          <p className="big-line">
            {grad ? `${val(grad.earned)} من ${val(grad.total)} ساعة معتمدة` : ""}
          </p>
          {GRAD_ROWS.map(({ key, label }) => {
            const r = grad?.requirements?.[key];
            const percent = r?.total ? Math.round((r.done / r.total) * 100) : 0;
            return (
              <div className="req-row" key={key}>
                <div className="req-top">
                  <span>{label}{r ? ` · ${r.done} / ${r.total} ساعة` : ""}</span>
                  <small>{percent}%</small>
                </div>
                <Progress percent={percent} />
              </div>
            );
          })}
        </section>

        <section className="card">
          <SectionHead title="تسجيل المقررات" to="/course-registration" />

          <div className="reg-badge-slot">
            {reg?.statusLabel && <Badge type="success">{reg.statusLabel}</Badge>}
          </div>

          <p className="draft-line">
            مسودة التسجيل · {draftHours} من {val(reg?.maxHours)} ساعة مسموحة
          </p>
          <p className="note">أكمل اختيار مقرراتك ثم أرسل الطلب لاعتماده.</p>

          <ul className="reg-stepper">
            {REG_STEPS.map(({ key, title }) => {
              const state = reg?.steps?.[key] ?? "todo";
              return (
                <li className="reg-step" key={key}>
                  <StepIcon state={state} />
                  <div className="reg-step-text">
                    <strong>{title}</strong>
                    <small>{state === "done" ? "مكتمل" : ""}</small>
                  </div>
                </li>
              );
            })}
          </ul>

          <Link to="/course-registration" className="app-btn app-btn-accent card-btn">
            متابعة التسجيل <ChevronLeft size={14} />
          </Link>
        </section>
      </div>

      {/* نظرة على الخطة الدراسية */}
      <section className="card">
        <SectionHead title="نظرة على الخطة الدراسية" to="/study-plan" />
        <div className="plan-tiles">
          {PLAN_TILES.map((t) => (
            <div className="plan-tile" key={t.key}>
              <span><i className="dot" style={{ background: t.color }} /> {t.label}</span>
              <strong>{val(plan?.[t.key])}</strong>
            </div>
          ))}
        </div>
        <p className="note">الخطة توضح توزيع المقررات؛ السجل الأكاديمي يعرض النتائج المعتمدة فقط.</p>
      </section>

      {/* مقررات الفصل الحالي (مربوطة بالمقررات المسجلة) */}
      <section className="card">
        <SectionHead title="مقررات الفصل الحالي" to="/course-registration" />
        {courses.length === 0 ? (
          <div className="empty-box empty-box-lg">
            <span className="empty-icon"><Calendar size={20} /></span>
            <strong>لم تسجل أي مقررات بعد</strong>
            <p>ابدأ تسجيل مقررات الفصل الدراسي الأول لتظهر هنا.</p>
            <Link to="/course-registration" className="app-btn app-btn-outline">
              ابدأ التسجيل <ChevronLeft size={14} />
            </Link>
          </div>
        ) : (
          <div className="table-wrap">
            <table className="courses-table">
              <thead>
                <tr>
                  <th>اسم المقرر</th>
                  <th>كود المقرر</th>
                  <th>الساعات</th>
                  <th>الحالة</th>
                </tr>
              </thead>
              <tbody>
                {courses.map((c) => (
                  <tr key={c.id ?? c.code}>
                    <td>{c.name}</td>
                    <td>{c.code}</td>
                    <td>{val(c.hours)} ساعات</td>
                    <td><Badge type={c.status?.type}>{c.status?.label}</Badge></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      {/* اجتماعك الإرشادي القادم */}
      <section className="card">
        <SectionHead title="اجتماعك الإرشادي القادم" to="/advising" />
        {meeting ? (
          <>
            <InfoRow label="المرشد الأكاديمي" value={val(meeting.advisor)} />
            <InfoRow label="الموعد" value={val(meeting.date)} />
            <InfoRow label="المكان" value={val(meeting.place)} />
          </>
        ) : (
          <p className="empty">لا يوجد اجتماع قادم</p>
        )}
        {data?.advisorNote && (
          <p className="note">توصية المرشد: {data.advisorNote}</p>
        )}
        <div className="card-btn-row">
          <Link to="/advising" className="app-btn app-btn-outline">
            إدارة الاجتماعات <ChevronLeft size={14} />
          </Link>
        </div>
      </section>

      {/* ملخص السجل الأكاديمي */}
      <section className="card">
        <SectionHead title="ملخص السجل الأكاديمي" to="/transcript" />
        <InfoRow label="آخر فصل مكتمل" value={val(transcript?.lastSemester)} />
        <InfoRow label="معدل الفصل" value={transcript ? `${val(transcript.semesterGpa)} / 4.00` : ""} />
        <InfoRow label="الساعات المكتسبة في الفصل" value={transcript ? `${val(transcript.semesterHours)} ساعة` : ""} />
        <InfoRow label="المعدل التراكمي" value={val(transcript?.gpa)} />
      </section>

      {/* إجراءات سريعة */}
      <section className="card">
        <h3 className="dash-head-solo">إجراءات سريعة</h3>
        <div className="quick">
          {QUICK_ACTIONS.map(({ label, path, icon: Icon }) => (
            <Link to={path} className="quick-btn" key={label}>
              <span className="quick-icon"><Icon size={18} /></span>
              <span>{label}</span>
              <ChevronLeft size={14} />
            </Link>
          ))}
        </div>
      </section>

      <p className="dash-footer">جامعة الزقازيق · نظام الإرشاد الأكاديمي</p>
    </div>
  );
}

export default Dashboard;