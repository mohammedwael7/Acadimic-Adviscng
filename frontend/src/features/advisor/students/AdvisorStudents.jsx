import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { ChevronLeft, ChevronsLeft, ChevronsRight, Search } from "lucide-react";
import { Badge } from "../../../shared/components/Shared";
import { MobileCards } from "../../../shared/components/MobileCards";
import { getAdvisorStudents } from "./advisorStudentsService";
import "../../../shared/styles/Dashboard.css";
import "./AdvisorStudent.css";

/* 02 · الطلاب: الطلاب المسندون للمرشد
البحث والفلترة والصفحات بتتعمل في الباك (الـ Mock بيقلدها)

شكل الرد المتوقع:
{
  items: [{ id, code, name, program, level, gpa, standing: { label, type } }],
  total, assignedTotal, page, pageSize,
  filters: { programs: [], levels: [], standings: [] }
}
*/

const PAGE_SIZE = 10;

function FilterSelect({ label, value, options, onChange }) {
  return (
    <select className="stu-filter" value={value} onChange={(e) => onChange(e.target.value)} aria-label={label}>
      <option value="">{label}</option>
      {options.map((o) => (
        <option key={o} value={o}>{o}</option>
      ))}
    </select>
  );
}

function AdvisorStudents() {
  const [query, setQuery] = useState({ q: "", program: "", level: "", standing: "", page: 1 });
  const [data, setData] = useState(null);
  const [error, setError] = useState("");

  useEffect(() => {
    let alive = true;
    // انتظار بسيط بعد الكتابة في البحث قبل الطلب
    const t = setTimeout(() => {
      getAdvisorStudents({ ...query, pageSize: PAGE_SIZE })
        .then((d) => {
          if (!alive) return;
          setError("");
          setData(d);
        })
        .catch((err) => alive && setError(err.response?.data?.message || "تعذر تحميل الطلاب"));
    }, 250);
    return () => {
      alive = false;
      clearTimeout(t);
    };
  }, [query]);

  const set = (k) => (v) => setQuery((q) => ({ ...q, [k]: v, page: 1 }));
  const items = data?.items ?? [];
  const pages = data ? Math.max(1, Math.ceil(data.total / (data.pageSize || PAGE_SIZE))) : 1;
  const goTo = (p) => setQuery((q) => ({ ...q, page: Math.min(Math.max(1, p), pages) }));
  const f = data?.filters;

  return (
    <div className="dash">
      <div className="stu-page-head">
        <div>
          <h1 className="dash-title">الطلاب</h1>
          <p className="dash-sub">الطلاب المسندون إليك حاليًا ضمن الإرشاد الأكاديمي.</p>
        </div>
        {data && <span className="stu-count">{data.assignedTotal} طالبًا مسندًا <i className="dot" /></span>}
      </div>

      <section className="card">
        <h3 className="dash-head-solo stu-title">الطلاب المسندون</h3>
        <p className="stu-lead">عرض نتائج نموذجية من قائمة الإسناد الحالية</p>

        <div className="stu-filters">
          <label className="stu-search">
            <Search size={20} />
            <input
              value={query.q}
              onChange={(e) => set("q")(e.target.value)}
              placeholder="ابحث بالاسم أو الرقم الجامعي"
            />
          </label>
          <FilterSelect label="المستوى" value={query.level} options={f?.levels ?? []} onChange={set("level")} />
          <FilterSelect label="البرنامج" value={query.program} options={f?.programs ?? []} onChange={set("program")} />
          <FilterSelect label="الحالة الأكاديمية" value={query.standing} options={f?.standings ?? []} onChange={set("standing")} />
        </div>

        {error && <p className="alert-error">{error}</p>}

        <div className="table-wrap m-hide-sm">
          <table className="courses-table stu-list-table">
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
              {items.map((s) => (
                <tr key={s.id}>
                  <td className="stu-name">{s.name}</td>
                  <td>{s.code}</td>
                  <td>{s.program || "—"}</td>
                  <td>{s.level}</td>
                  <td>{s.gpa}</td>
                  <td>{s.standing && <Badge type={s.standing.type}>{s.standing.label}</Badge>}</td>
                  <td>
                    <Link to={`/advisor/students/${s.id}`} className="stu-open">
                      عرض الملف <ChevronLeft size={14} />
                    </Link>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <MobileCards
          items={items.map((s) => ({
            key: s.id,
            title: s.name,
            badge: s.standing,
            meta: [
              `الرقم الجامعي: ${s.code}`,
              `البرنامج: ${s.program || "—"}`,
              `المستوى: ${s.level}`,
              `المعدل التراكمي: ${s.gpa}`,
            ],
            action: (
              <Link to={`/advisor/students/${s.id}`} className="stu-open stu-open-card">
                عرض الملف <ChevronLeft size={14} />
              </Link>
            ),
          }))}
        />

        {data && items.length === 0 && <p className="note">لا يوجد طلاب مطابقون للبحث.</p>}

        {pages > 1 && (
          <nav className="stu-pages" aria-label="الصفحات">
            <button type="button" onClick={() => goTo(1)} disabled={query.page === 1} aria-label="الأولى">
              <ChevronsRight size={14} />
            </button>
            {Array.from({ length: pages }, (_, i) => i + 1).map((p) => (
              <button
                type="button"
                key={p}
                className={p === query.page ? "active" : ""}
                onClick={() => goTo(p)}
              >
                {p}
              </button>
            ))}
            <button type="button" onClick={() => goTo(pages)} disabled={query.page === pages} aria-label="الأخيرة">
              <ChevronsLeft size={14} />
            </button>
          </nav>
        )}
      </section>

      <p className="stu-info stu-scope">تقتصر هذه القائمة على الطلاب المسندين إليك في سجل الإرشاد الأكاديمي.</p>
    </div>
  );
}

export default AdvisorStudents;
