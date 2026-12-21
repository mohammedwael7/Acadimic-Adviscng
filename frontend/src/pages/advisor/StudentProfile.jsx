import { useEffect, useState } from "react";
import { Link, useParams, useSearchParams } from "react-router-dom";
import { ChevronLeft } from "lucide-react";
import { getAdvisorStudentById } from "../../services/advisorService";
import { LEVELS } from "./studentLabels";
import StudentTranscript from "./StudentTranscript";
import StudentStudyPlan from "./StudentStudyPlan";
import StudentRegistration from "./StudentRegistration";
import "./StudentProfile.css";

const TABS = [
  { key: "overview", label: "نظرة عامة" },
  { key: "academic", label: "السجل الأكاديمي" },
  { key: "plan", label: "الخطة الدراسية" },
  { key: "registration", label: "تسجيل المواد" },
];

const initials = (name = "") =>
  name.trim().split(/\s+/).slice(0, 2).map((w) => w[0]).join(" ");

function Field({ label, value, ltr }) {
  return (
    <div className="sp-field">
      <span>{label}</span>
      <strong className={ltr ? "sp-ltr" : ""}>{value ?? "—"}</strong>
    </div>
  );
}

const hoursLabel = (n) => (n === 1 ? "ساعة" : n === 2 ? "ساعتان" : `${n} ساعات`);

function CoursesTable({ title, columns, rows, emptyText }) {
  return (
    <section className="sp-card">
      <h2>{title}</h2>
      <div className="sp-table-wrap">
        <table className="sp-table">
          <thead>
            <tr>
              {columns.map((c) => (
                <th key={c.key} style={c.width ? { width: c.width } : undefined}>
                  {c.label}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {rows.length === 0 && (
              <tr>
                <td colSpan={columns.length} className="sp-empty">{emptyText}</td>
              </tr>
            )}
            {rows.map((r) => (
              <tr key={r.code}>
                {columns.map((c) => (
                  <td key={c.key}>{c.render ? c.render(r) : r[c.key]}</td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </section>
  );
}

function StudentProfile() {
  const { studentId } = useParams();
  const [student, setStudent] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [searchParams] = useSearchParams();
  const initialTab = TABS.some((x) => x.key === searchParams.get("tab"))
    ? searchParams.get("tab")
    : "overview";
  const [tab, setTab] = useState(initialTab);

  useEffect(() => {
    setLoading(true);
    setError("");
    getAdvisorStudentById(studentId)
      .then(setStudent)
      .catch(() => setError("تعذّر تحميل بيانات الطالب."))
      .finally(() => setLoading(false));
  }, [studentId]);

  if (loading) return <p className="sp-message">جارٍ التحميل...</p>;
  if (error) return <p className="sp-message">{error}</p>;
  if (!student) {
    return (
      <div className="sp-message">
        <p>لم يتم العثور على هذا الطالب.</p>
        <Link to="/advisor/students">الرجوع لقائمة الطلاب</Link>
      </div>
    );
  }

  const d = student.details;
  const level = LEVELS[student.academicLevel];
  
  const recommendedCols = [
    { key: "titleAr", label: "اسم المقرر" },
    { key: "code", label: "كود المقرر", width: "14%" },
    { key: "creditHours", label: "الساعات", width: "13%", render: (r) => hoursLabel(r.creditHours) },
    { key: "prerequisite", label: "المتطلب", width: "14%" },
    {
      key: "status",
      label: "الحالة",
      width: "14%",
      render: (r) => <span className="sp-badge warning">{r.status}</span>,
    },
  ];

  const strugglingCols = [
    { key: "titleAr", label: "اسم المقرر" },
    { key: "code", label: "كود المقرر", width: "14%" },
    { key: "creditHours", label: "الساعات", width: "13%", render: (r) => hoursLabel(r.creditHours) },
    {
      key: "gpa",
      label: "المعدل التراكمي",
      width: "14%",
      render: (r) => <span className="sp-gpa-low">{r.gpa.toFixed(1)}</span>,
    },
    {
      key: "status",
      label: "الحالة",
      width: "14%",
      render: (r) => (
        <span className={`sp-badge ${r.status === "مجتازة" ? "info" : "danger"}`}>
          {r.status}
        </span>
      ),
    },
  ];

  return (
    <div className="sp-page">
      <nav className="sp-breadcrumb" aria-label="مسار الصفحة">
        <Link to="/advisor/students">الطلاب</Link>
        <ChevronLeft size={14} />
        <span>{student.fullNameAr}</span>
      </nav>

      <div className="sp-head">
        <h1>الملف الشخصي للطالب</h1>
        <p>البيانات الأكاديمية للطالب ضمن الإسناد الإرشادي الحالي.</p>
      </div>

      <section className="sp-card sp-hero">
        <div className="sp-hero-top">
          <div className="sp-avatar">
            {student.photoUrl ? (
              <img src={student.photoUrl} alt="" />
            ) : (
              <span className="sp-initials">{initials(student.fullNameAr)}</span>
            )}
          </div>
          <div className="sp-hero-text">
            <h2>{student.fullNameAr}</h2>
            <p>
              {student.studentNumber} · {student.program.nameAr} · المستوى {level}
            </p>
            <p className="sp-hero-term">
              العام الدراسي {d.academicYear} · {d.term}
            </p>
          </div>
          <span className="sp-pill">
            <i /> إسناد إرشادي نشط
          </span>
        </div>

        <div className="sp-tabs" role="tablist">
          {TABS.map((t) => (
            <button
              key={t.key}
              role="tab"
              aria-selected={tab === t.key}
              className={tab === t.key ? "active" : ""}
              onClick={() => setTab(t.key)}
            >
              {t.label}
            </button>
          ))}
        </div>
      </section>

      {tab === "academic" ? (
        <StudentTranscript transcript={student.transcript} />
      ) : tab === "plan" ? (
        <StudentStudyPlan plan={student.studyPlan} currentLevel={level} />
      ) : tab === "registration" ? (
        <StudentRegistration
          registration={student.registration}
          term={d.term}
          academicYear={d.academicYear}
        />
      ) : tab !== "overview" ? (
        <section className="sp-card">
          <p className="sp-empty">هذا القسم قيد التطوير.</p>
        </section>
      ) : (
        <>
          <div className="sp-grid">
            <section className="sp-card">
              <h2>المعلومات الشخصية والأكاديمية</h2>
              <div className="sp-fields sp-fields--3">
                <Field label="اسم الطالب" value={student.fullNameAr} />
                <Field label="الرقم الجامعي" value={student.studentNumber} />
                <Field label="البريد الجامعي" value={d.email} ltr />
                <Field label="البرنامج" value={student.program.nameAr} />
                <Field label="القسم" value={d.department} />
                <Field label="المستوى الدراسي" value={level} />
                <Field label="العام الدراسي" value={d.academicYear} />
                <Field label="بيانات القيد" value={d.enrollmentStatus} />
                <Field label="الفصل الحالي" value={d.term} />
              </div>
            </section>

            <section className="sp-card">
              <h2>الملخص الأكاديمي</h2>
              <div className="sp-fields sp-fields--rows">
                <Field
                  label="المعدل التراكمي"
                  value={
                    student.cumulativeGpa != null
                      ? `${student.cumulativeGpa.toFixed(2)} / 4.00`
                      : "—"
                  }
                />
                <Field label="الساعات المكتسبة" value={d.earnedCredits} />
                <Field label="الساعات المسجلة" value={d.registeredCredits} />
                <Field label="المقررات المكتملة" value={d.completedCourses} />
                <Field label="الفصل الحالي" value={`${d.term} ${d.academicYear}`} />
              </div>
            </section>
          </div>

          <CoursesTable
            title="المقررات المقترحة حسب الخطة"
            columns={recommendedCols}
            rows={student.recommendedCourses}
            emptyText="لا توجد مقررات مقترحة حاليًا."
          />

          <CoursesTable
            title="المقررات سبب التعثر"
            columns={strugglingCols}
            rows={student.strugglingCourses}
            emptyText="لا توجد مقررات متعثرة لهذا الطالب."
          />
        </>
      )}
    </div>
  );
}

export default StudentProfile;