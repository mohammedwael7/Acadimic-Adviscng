import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { Users, FileText, AlertTriangle, CalendarDays, Info, ChevronLeft } from "lucide-react";
import { useAuth } from "../../context/AuthContext";
import { LEVELS } from "./studentLabels";
import { getAdvisorDashboard } from "../../services/advisorService";
import "./AdvisorDashboard.css";

const STATS = [
  { key: "assignedStudents", label: "إجمالي الطلاب المسندين", hint: "حسب الإسناد الإرشادي الحالي", icon: Users },
  { key: "newRegistrations", label: "التسجيلات الجديدة", hint: "خلال الأيام السبعة الماضية", icon: FileText },
  { key: "atRisk", label: "معرضون للتعثر", hint: "يحتاجون للمتابعة", icon: AlertTriangle, tone: "danger" },
  { key: "upcomingMeetings", label: "المواعيد القادمة", hint: "خلال الأيام السبعة القادمة", icon: CalendarDays },
];

const MEETING_STATUS = { scheduled: "مجدول" };

const REG_STATE = {
  confirmed: { label: "مؤكد", tone: "success" },
  updated: { label: "تم التحديث", tone: "info" },
  submitted: { label: "قيد المراجعة", tone: "warning" },
  draft: { label: "مسودة", tone: "neutral" },
};

const fmtFull = (iso) =>
  new Date(iso).toLocaleDateString("ar-EG", { day: "numeric", month: "long", year: "numeric" });

const pad = (n) => String(n ?? 0).padStart(2, "0");

const fmtDay = (iso) =>
  new Date(iso).toLocaleDateString("ar-EG-u-nu-latn", { day: "2-digit", month: "long" });
const fmtTime = (iso) =>
  new Date(iso).toLocaleTimeString("ar-EG-u-nu-latn", { hour: "numeric", minute: "2-digit" });

function AdvisorDashboard() {
  const { advisor } = useAuth();
  const [data, setData] = useState(null);
  const [error, setError] = useState("");

  useEffect(() => {
    getAdvisorDashboard()
      .then(setData)
      .catch(() => setError("تعذّر تحميل لوحة التحكم."));
  }, []);

  if (error) return <p className="ad-message">{error}</p>;
  if (!data) return <p className="ad-message">جارٍ التحميل...</p>;

  const name = advisor?.name ?? data.advisorName;

  return (
    <div className="ad-page">
      <div className="ad-head">
        <h1>لوحة التحكم</h1>
        <p>تابع تسجيلات الطلاب المسندين إليك ولقاءات الإرشاد لهذا الفصل.</p>
      </div>

      <section className="ad-hero">
        <div className="ad-hero-text">
          <small>لوحة الإرشاد · {data.term.label}</small>
          <h2>أهلًا، {name}</h2>
          <p>جامعة الزقازيق · {data.term.year}</p>
        </div>
        <div className="ad-hero-term">
          <strong>{data.term.label}</strong>
          <span>{data.term.year}</span>
        </div>
      </section>

      <div className="ad-stats">
        {STATS.map(({ key, label, hint, icon: Icon, tone }) => (
          <div className="ad-stat" key={key}>
            <div className="ad-stat-top">
              <strong>{pad(data.stats[key])}</strong>
              <span className={`ad-stat-icon ${tone ?? ""}`}>
                <Icon size={16} />
              </span>
            </div>
            <b>{label}</b>
            <small>{hint}</small>
          </div>
        ))}
      </div>

      <div className="ad-grid">
        <section className="ad-card">
          <div className="ad-card-head">
            <div>
              <h2>اللقاءات القادمة</h2>
              <p>مواعيد المتابعة الإرشادية</p>
            </div>
            <Link to="/advisor/meetings" className="ad-link">
              عرض اللقاءات <ChevronLeft size={14} />
            </Link>
          </div>

          {data.meetings.length === 0 && <p className="ad-empty">لا توجد لقاءات قادمة.</p>}
          <ul className="ad-list">
            {data.meetings.slice(0, 3).map((m) => (
              <li key={m.id} className="ad-meeting">
                <div>
                  <strong>{m.studentName}</strong>
                  <small>
                    {fmtDay(m.at)} · {fmtTime(m.at)}
                  </small>
                </div>
                <span className="ad-tag">{MEETING_STATUS[m.status] ?? m.status}</span>
              </li>
            ))}
          </ul>
        </section>

        <section className="ad-card">
          <div className="ad-card-head">
            <div>
              <h2>تنبيهات ذات أولوية</h2>
              <p>الحالات التي تحتاج إلى إجراء قريب</p>
            </div>
          </div>

          {data.alerts.length === 0 && <p className="ad-empty">لا توجد تنبيهات حاليًا.</p>}
          <ul className="ad-list">
            {data.alerts.slice(0, 4).map((a) => (
              <li key={a.id} className={`ad-alert ${a.tone}`}>
                <Info size={18} />
                <div>
                  <strong>{a.title}</strong>
                  <small>
                    {a.studentName} · {a.note}
                  </small>
                </div>
                <Link to={`/advisor/students/${a.studentId}`} className="ad-link">
                  عرض <ChevronLeft size={14} />
                </Link>
              </li>
            ))}
          </ul>
        </section>
      </div>
      <section className="ad-card">
        <div className="ad-card-head">
          <h2>طلاب يحتاجون إلى متابعة</h2>
          <Link to="/advisor/students" className="ad-link">
           عرض طلابى <ChevronLeft size={14} /> 
          </Link>
        </div>

        <div className="ad-table-wrap">
          <table className="ad-table">
            <thead>
              <tr>
                <th>اسم الطالب</th>
                <th>الرقم الجامعي</th>
                <th>البرنامج</th>
                <th>المستوى</th>
                <th>المعدل التراكمي</th>
                <th>الحالة الأكاديمية</th>
                <th>الإجراءات</th>
              </tr>
            </thead>
            <tbody>
              {data.atRiskStudents.length === 0 && (
                <tr><td colSpan={7} className="ad-empty">لا يوجد طلاب يحتاجون إلى متابعة حاليًا.</td></tr>
              )}
              {data.atRiskStudents.slice(0, 5).map((s) => (
                <tr key={s.studentId}>
                  <td className="ad-strong">{s.name}</td>
                  <td>{s.studentNumber}</td>
                  <td>{s.program}</td>
                  <td>{LEVELS[s.level]}</td>
                  <td>{s.gpa?.toFixed(2) ?? "—"}</td>
                  <td><span className="ad-badge danger">معرّض للتعثر</span></td>
                  <td>
                    <Link to={`/advisor/students/${s.studentId}`} className="ad-link">
                      عرض الملف <ChevronLeft size={14} />
                    </Link>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      <section className="ad-card">
        <div className="ad-card-head">
          <h2>آخر نشاط لتسجيل المواد</h2>
        </div>

        <div className="ad-table-wrap">
          <table className="ad-table ad-table--compact">
            <thead>
              <tr>
                <th>الطالب</th>
                <th>الرقم الجامعي</th>
                <th>البرنامج</th>
                <th>المستوى</th>
                <th>آخر تحديث</th>
                <th>حالة التسجيل</th>
                <th>الإجراء</th>
              </tr>
            </thead>
            <tbody>
              {data.recentRegistrations.length === 0 && (
                <tr><td colSpan={7} className="ad-empty">لا يوجد نشاط تسجيل حديث.</td></tr>
              )}
              {data.recentRegistrations.slice(0, 3).map((r) => {
                const st = REG_STATE[r.state] ?? REG_STATE.draft;
                return (
                  <tr key={r.studentId}>
                    <td className="ad-strong">{r.name}</td>
                    <td>{r.studentNumber}</td>
                    <td>{r.program}</td>
                    <td>{LEVELS[r.level]}</td>
                    <td>{fmtFull(r.updatedAt)}</td>
                    <td><span className={`ad-badge ad-badge-dot ${st.tone}`}>{st.label}</span></td>
                    <td>
                      <Link
                        to={`/advisor/students/${r.studentId}?tab=registration`}
                        className="ad-link"
                      >
                        عرض التسجيل
                      </Link>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  );
}

export default AdvisorDashboard;