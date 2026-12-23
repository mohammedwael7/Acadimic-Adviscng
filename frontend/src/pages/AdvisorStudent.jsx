import { useEffect, useState } from "react";
import { Link, NavLink, Outlet, useLocation, useParams } from "react-router-dom";
import { ChevronLeft } from "lucide-react";
import { val } from "../utils/format";
import { getAdvisorStudent } from "../services/advisorService";
import "./Dashboard.css";
import "./AdvisorStudent.css";

/* ملف الطالب عند المرشد (تصميم 03–07): هيدر الطالب + 5 تابات، وكل تاب صفحة لوحدها جوه الـ Outlet

شكل البيانات المتوقعة من الباك (أسماء افتراضية):
{ id, name, initials, avatarUrl, studentCode, program, level, year, term }
*/

const TABS = [
  {
    path: "",
    label: "نظرة عامة",
    title: "ملف الطالب",
    sub: "البيانات الأكاديمية للطالب ضمن الإسناد الإرشادي الحالي.",
  },
  {
    path: "transcript",
    label: "السجل الأكاديمي",
    title: "السجل الأكاديمي",
    sub: "النتائج النهائية المعتمدة، مرتبة حسب الفصل الدراسي.",
  },
  {
    path: "study-plan",
    label: "الخطة الدراسية",
    title: "الخطة الدراسية",
    sub: "الخطة الرسمية للمقررات وحالة استيفائها.",
  },
  {
    path: "registration",
    label: "تسجيل المقررات",
    title: "تسجيل المقررات",
    sub: "مراجعة تسجيل المقررات الفعلي وتحديثاته.",
  },
  {
    path: "improvement-plan",
    label: "خطة التحسين",
    title: "خطة التحسين",
    sub: "يضعها المرشد عندما يرى أن الطالب يحتاج إليها، حسب حالته الأكاديمية.",
  },
];

function AdvisorStudent() {
  const { id } = useParams();
  const { pathname } = useLocation();
  const [student, setStudent] = useState(null);
  const [error, setError] = useState("");

  useEffect(() => {
    getAdvisorStudent(id)
      .then((s) => {
        setError("");
        setStudent(s);
      })
      .catch((err) => {
        setStudent(null);
        setError(err.response?.data?.message || "تعذر تحميل بيانات الطالب");
      });
  }, [id]);

  // /advisor/students/:id/<tab>
  const current = TABS.find((t) => t.path === (pathname.split("/")[4] ?? "")) ?? TABS[0];
  const base = `/advisor/students/${id}`;

  return (
    <div className="dash">
      <nav className="stu-crumbs" aria-label="مسار الصفحة">
        <Link to="/advisor/students">الطلاب</Link>
        <ChevronLeft size={14} />
        <span>{val(student?.name)}</span>
      </nav>

      <div>
        <h1 className="dash-title">{current.title}</h1>
        <p className="dash-sub">{current.sub}</p>
      </div>

      {error ? (
        <div className="empty-box">
          <strong>{error}</strong>
        </div>
      ) : (
        <>
          <section className="card stu-card">
            <div className="stu-head">
              <div className="stu-who">
                {student?.avatarUrl ? (
                  <img className="stu-avatar" src={student.avatarUrl} alt="" />
                ) : (
                  <span className="stu-avatar">{val(student?.initials)}</span>
                )}
                <div>
                  <h2>{val(student?.name)}</h2>
                  <p>
                    {student
                      ? [student.studentCode, student.program, student.level].filter(Boolean).join("  ·  ")
                      : ""}
                  </p>
                </div>
              </div>
              <p className="stu-term">
                {student ? `العام الدراسي ${val(student.year)}  ·  ${val(student.term)}` : ""}
              </p>
            </div>

            <nav className="stu-tabs">
              {TABS.map((t) => (
                <NavLink
                  key={t.path}
                  to={t.path ? `${base}/${t.path}` : base}
                  end
                  className={({ isActive }) => (isActive ? "active" : "")}
                >
                  {t.label}
                </NavLink>
              ))}
            </nav>
          </section>

          <Outlet context={{ id, student }} />
        </>
      )}
    </div>
  );
}

export default AdvisorStudent;
