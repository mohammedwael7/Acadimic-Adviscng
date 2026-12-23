import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { Users, FileText, AlertTriangle, CalendarDays, Info, ChevronLeft } from "lucide-react";
import { Badge } from "../../../shared/components/Shared";
import { val } from "../../../shared/utils/format";
import { useAuth } from "../../auth/AuthContext";
import { getAdvisorDashboard } from "./advisorDashboardService";
import "../../../shared/styles/Dashboard.css";
import "./AdvisorDashboard.css";

/* شكل البيانات المتوقعة من الباك (أسماء افتراضية):
{
  semester: { term: "الفصل الدراسي الأول", year: "2026 / 2027" },
  stats: { students, newRegistrations, atRisk, upcomingMeetings },
  meetings: [{ id, student, date, status: { label, type } }],
  alerts: [{ id, title, text, type: "danger" | "info", link }],
  followUp: [{ id, name, nationalId, program, level, gpa, status: { label, type } }],
  recentRegistrations: [{ id, name, code, program, level, updatedAt, status: { label, type } }]
}
*/

const STATS = [
  { key: "students", label: "إجمالي الطلاب المسندين", note: "حسب الإسناد الإرشادي الحالي", icon: Users },
  { key: "newRegistrations", label: "التسجيلات الجديدة", note: "خلال الأيام السبعة الماضية", icon: FileText },
  { key: "atRisk", label: "معرضون للتعثر", note: "يحتاجون للمتابعة", icon: AlertTriangle, danger: true },
  { key: "upcomingMeetings", label: "المواعيد القادمة", note: "خلال الأيام السبعة القادمة", icon: CalendarDays },
];

const pad = (n) => (n == null ? "" : String(n).padStart(2, "0"));
const fill = (list, min) => Array.from({ length: Math.max(min, list.length) }, (_, i) => list[i]);

function StatusBadge({ s, dot }) {
  if (!s?.label) return null;
  return (
    <Badge type={s.type}>
      {dot && <i className="dot ad-dot" />} {s.label}
    </Badge>
  );
}

function AdvisorDashboard() {
  const { student } = useAuth(); // بيانات المرشد (الاسم والبريد)
  const [data, setData] = useState(null);

  useEffect(() => {
    getAdvisorDashboard()
      .then(setData)
      .catch(() => setData(null));
  }, []);

  const meetings = data?.meetings ?? [];
  const alerts = data?.alerts ?? [];
  const followUp = data?.followUp ?? [];
  const recent = data?.recentRegistrations ?? [];
  const sem = data?.semester;

  return (
    <div className="dash">
      <div>
        <h1 className="dash-title">لوحة التحكم</h1>
        <p className="dash-sub">تابع تسجيلات الطلاب المسندين إليك ولقاءات الإرشاد لهذا الفصل.</p>
      </div>

      {/* البانر */}
      <section className="ad-banner">
        <div className="ad-banner-text">
          <small>لوحة الإرشاد{sem?.term ? ` · ${sem.term}` : ""}</small>
          <h2>أهلًا، {student?.name ?? ""}</h2>
          <p>جامعة الزقازيق{sem?.year ? ` · ${sem.year}` : ""}</p>
        </div>
        <div className="ad-banner-sem">
          <strong>{val(sem?.term)}</strong>
          <span>{val(sem?.year)}</span>
        </div>
      </section>

      {/* الكروت الأربعة */}
      <div className="ad-stats">
        {STATS.map(({ key, label, note, icon: Icon, danger }) => (
          <div className="ad-stat" key={key}>
            <div className="ad-stat-top">
              <strong>{pad(data?.stats?.[key])}</strong>
              <span className={`ad-stat-icon ${danger ? "danger" : ""}`}><Icon size={16} /></span>
            </div>
            <b>{label}</b>
            <small>{note}</small>
          </div>
        ))}
      </div>

      {/* اللقاءات القادمة | التنبيهات */}
      <div className="grid-2">
        <section className="card">
          <div className="dash-head">
            <div>
              <h3>اللقاءات القادمة</h3>
              <p className="ad-head-sub">مواعيد المتابعة الإرشادية</p>
            </div>
            <Link to="/advisor/meetings" className="dash-link">
              عرض اللقاءات <ChevronLeft size={14} />
            </Link>
          </div>
          <div className="ad-list">
            {fill(meetings, 2).map((m, i) => (
              <div className="ad-meeting" key={m?.id ?? i}>
                <div>
                  <strong>{val(m?.student)}</strong>
                  <small>{val(m?.date)}</small>
                </div>
                <StatusBadge s={m?.status} />
              </div>
            ))}
          </div>
        </section>

        <section className="card">
          <div className="dash-head">
            <div>
              <h3>تنبيهات ذات أولوية</h3>
              <p className="ad-head-sub">الحالات التي تحتاج إلى إجراء قريب</p>
            </div>
          </div>
          <div className="ad-list">
            {fill(alerts, 4).map((a, i) => (
              <div className={`ad-alert ${a ? `ad-alert-${a.type}` : "ad-alert-empty"}`} key={a?.id ?? i}>
                <Info size={18} />
                <div className="ad-alert-text">
                  <strong>{val(a?.title)}</strong>
                  <small>{val(a?.text)}</small>
                </div>
                {a && (
                  <Link to={a.link ?? "/advisor/students"} className="dash-link">
                    عرض <ChevronLeft size={14} />
                  </Link>
                )}
              </div>
            ))}
          </div>
        </section>
      </div>

      {/* طلاب يحتاجون إلى متابعة */}
      <section className="card">
        <div className="dash-head">
          <h3>طلاب يحتاجون إلى متابعة</h3>
          <Link to="/advisor/students" className="dash-link">
            عرض طلابي <ChevronLeft size={14} />
          </Link>
        </div>
        <div className="table-wrap">
          <table className="courses-table ad-table">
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
              {fill(followUp, 2).map((s, i) => (
                <tr key={s?.id ?? i}>
                  <td>{val(s?.name)}</td>
                  <td>{val(s?.nationalId)}</td>
                  <td>{val(s?.program)}</td>
                  <td>{val(s?.level)}</td>
                  <td>{val(s?.gpa)}</td>
                  <td><StatusBadge s={s?.status} /></td>
                  <td>
                    {s && (
                      <Link to={`/advisor/students/${s.id}`} className="dash-link">
                        عرض الملف <ChevronLeft size={14} />
                      </Link>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      {/* آخر نشاط لتسجيل المواد */}
      <section className="card">
        <h3 className="dash-head-solo">آخر نشاط لتسجيل المواد</h3>
        <div className="table-wrap">
          <table className="courses-table ad-table ad-zebra">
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
              {fill(recent, 3).map((r, i) => (
                <tr key={r?.id ?? i}>
                  <td className="ad-bold">{val(r?.name)}</td>
                  <td>{val(r?.code)}</td>
                  <td>{val(r?.program)}</td>
                  <td>{val(r?.level)}</td>
                  <td>{val(r?.updatedAt)}</td>
                  <td><StatusBadge s={r?.status} dot /></td>
                  <td>
                    {r && (
                      <Link to={`/advisor/students/${r.id}`} className="ad-underline">
                        عرض التسجيل
                      </Link>
                    )}
                  </td>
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

export default AdvisorDashboard;