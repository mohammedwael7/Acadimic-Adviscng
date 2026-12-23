import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { Search, ChevronLeft } from "lucide-react";
import { Badge } from "../../../shared/components/Shared";
import { val } from "../../../shared/utils/format";
import { getCourses } from "./coursesService";
import "../../../shared/styles/Dashboard.css";
import "./Courses.css";

/* شكل البيانات المتوقعة (أسماء افتراضية):
{
  currentLevel: "الثالث",
  available:   [{ id, name, code, hours, prerequisite, status: { label, type } }],
  unavailable: [{ id, name, code, hours, prerequisite, status: { label, type }, reason }]
}
*/

function CourseRows({ list, minRows, withReason }) {
  const count = Math.max(minRows, list.length);
  return (
    <tbody>
      {Array.from({ length: count }).map((_, i) => {
        const c = list[i];
        return (
          <FragmentRow key={c?.id ?? i} c={c} withReason={withReason} />
        );
      })}
    </tbody>
  );
}

function FragmentRow({ c, withReason }) {
  return (
    <>
      <tr className={withReason && c?.reason ? "row-no-border" : ""}>
        <td>{c?.name ?? ""}</td>
        <td>{c?.code ?? ""}</td>
        <td>{c?.hours != null ? `${c.hours} ساعات` : ""}</td>
        <td>{c ? c.prerequisite || "---" : ""}</td>
        <td>
          {c?.status?.label && <Badge type={c.status.type}>{c.status.label}</Badge>}
        </td>
      </tr>
      {withReason && c?.reason && (
        <tr className="reason-row">
          <td colSpan={5}>{c.reason}</td>
        </tr>
      )}
    </>
  );
}

function CoursesTable({ list, minRows, withReason }) {
  return (
    <div className="table-wrap">
      <table className="courses-table plan-table">
        <thead>
          <tr>
            <th>اسم المقرر</th>
            <th>كود المقرر</th>
            <th>الساعات</th>
            <th>المتطلب</th>
            <th>الحالة</th>
          </tr>
        </thead>
        <CourseRows list={list} minRows={minRows} withReason={withReason} />
      </table>
    </div>
  );
}

function Courses() {
  const [data, setData] = useState(null);
  const [query, setQuery] = useState("");

  useEffect(() => {
    getCourses()
      .then(setData)
      .catch(() => setData(null));
  }, []);

  const filter = (list = []) => {
    const q = query.trim().toLowerCase();
    if (!q) return list;
    return list.filter(
      (c) =>
        c.name?.toLowerCase().includes(q) || c.code?.toLowerCase().includes(q)
    );
  };

  return (
    <div className="dash">
      <div>
        <h1 className="dash-title">المقررات الدراسية</h1>
        <p className="dash-sub">استكشف المقررات ومتطلباتها السابقة</p>
      </div>

      <section className="card">
        <h3 className="dash-head-solo">دليل المقررات</h3>

        <div className="courses-search">
          <Search size={16} />
          <input
            type="text"
            placeholder="ابحث باسم المقرر أو الكود"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
          />
        </div>

        <div className="card-btn-row courses-cta">
          <Link to="/course-registration" className="app-btn app-btn-accent">
            تسجيل المقررات المتاحة <ChevronLeft size={14} />
          </Link>
        </div>

        <p className="note">
          الفصل الدراسي الحالي · المستوى {val(data?.currentLevel)} · انقر المقرر لعرض تفاصيله.
        </p>
      </section>

      <section className="card">
        <h3 className="dash-head-solo">المقررات الحالية</h3>
        <CoursesTable list={filter(data?.available)} minRows={6} />
      </section>

      <section className="card">
        <h3 className="dash-head-solo">مقررات غير متاحة حاليًا</h3>
        <CoursesTable list={filter(data?.unavailable)} minRows={1} withReason />
      </section>

      <p className="dash-footer">جامعة الزقازيق · نظام الإرشاد الأكاديمي</p>
    </div>
  );
}

export default Courses;