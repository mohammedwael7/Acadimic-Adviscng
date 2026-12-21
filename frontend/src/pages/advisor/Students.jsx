import { useEffect, useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import { Search, ChevronLeft, ChevronRight, Info } from "lucide-react";
import { getAdvisorStudents } from "../../services/advisorService";
import { LEVELS, STANDINGS } from "./studentLabels";
import "./Students.css";

const PAGE_SIZE = 9;

function Students() {
  const navigate = useNavigate();
  const [students, setStudents] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  const [query, setQuery] = useState("");
  const [level, setLevel] = useState("");
  const [program, setProgram] = useState("");
  const [standing, setStanding] = useState("");
  const [page, setPage] = useState(1);

  useEffect(() => {
    getAdvisorStudents()
      .then(setStudents)
      .catch(() => setError("تعذّر تحميل قائمة الطلاب. حاولي مرة أخرى."))
      .finally(() => setLoading(false));
  }, []);

  const programs = useMemo(
    () => [...new Set(students.map((s) => s.program.nameAr))],
    [students]
  );

  const filtered = useMemo(() => {
    const q = query.trim();
    return students.filter(
      (s) =>
        (!q || s.fullNameAr.includes(q) || s.studentNumber.includes(q)) &&
        (!level || String(s.academicLevel) === level) &&
        (!program || s.program.nameAr === program) &&
        (!standing || s.academicStanding === standing)
    );
  }, [students, query, level, program, standing]);

  const totalPages = Math.max(1, Math.ceil(filtered.length / PAGE_SIZE));
  const current = Math.min(page, totalPages);
  const rows = filtered.slice((current - 1) * PAGE_SIZE, current * PAGE_SIZE);

  // نافذة من 5 صفحات كحد أقصى حوالين الصفحة الحالية
  const start = Math.max(1, Math.min(current - 2, totalPages - 4));
  const pages = Array.from(
    { length: Math.min(5, totalPages) },
    (_, i) => start + i
  );

  const onFilter = (setter) => (e) => {
    setter(e.target.value);
    setPage(1);
  };

  return (
    <div className="students-page">
      <div className="students-head">
        <h1>الطلاب</h1>
        <p>الطلاب المسندون إليك حاليًا ضمن قائمة الإرشاد الأكاديمي.</p>
        <span className="students-count">{students.length} طالبًا مسندًا</span>
      </div>

      <section className="students-card">
        <h2>الطلاب المرشدون</h2>
        <p className="students-card-sub">عرض نتائج نموذجية من قائمة الإرشاد الحالية</p>

        <div className="students-toolbar">
          <div className="students-search">
            <Search size={16} />
            <input
              type="text"
              value={query}
              onChange={onFilter(setQuery)}
              placeholder="ابحث بالاسم أو الرقم الجامعي"
            />
          </div>

          <select value={level} onChange={onFilter(setLevel)} aria-label="المستوى">
            <option value="">المستوى</option>
            {Object.entries(LEVELS).map(([v, l]) => (
              <option key={v} value={v}>{l}</option>
            ))}
          </select>

          <select value={program} onChange={onFilter(setProgram)} aria-label="البرنامج">
            <option value="">البرنامج</option>
            {programs.map((p) => (
              <option key={p} value={p}>{p}</option>
            ))}
          </select>

          <select value={standing} onChange={onFilter(setStanding)} aria-label="الحالة الأكاديمية">
            <option value="">الحالة الأكاديمية</option>
            {Object.entries(STANDINGS).map(([v, s]) => (
              <option key={v} value={v}>{s.label}</option>
            ))}
          </select>
        </div>

        <div className="students-table-wrap">
          <table className="students-table">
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
              {loading && (
                <tr><td colSpan={7} className="students-empty">جارٍ التحميل...</td></tr>
              )}
              {!loading && error && (
                <tr><td colSpan={7} className="students-empty">{error}</td></tr>
              )}
              {!loading && !error && rows.length === 0 && (
                <tr>
                  <td colSpan={7} className="students-empty">
                    لا توجد نتائج مطابقة. جرّبي تغيير البحث أو الفلاتر.
                  </td>
                </tr>
              )}
              {rows.map((s) => {
                const st = STANDINGS[s.academicStanding] ?? STANDINGS.NEW;
                return (
                  <tr key={s.studentId}>
                    <td className="students-name">{s.fullNameAr}</td>
                    <td>{s.studentNumber}</td>
                    <td>{s.program.nameAr}</td>
                    <td>{LEVELS[s.academicLevel] ?? s.academicLevel}</td>
                    <td>{s.cumulativeGpa?.toFixed(2) ?? "—"}</td>
                    <td>
                      <span className={`students-badge ${st.tone}`}>{st.label}</span>
                    </td>
                    <td>
                      <button
                        className="students-view"
                        onClick={() => navigate(`/advisor/students/${s.studentId}`)}
                      >
                        <span>عرض الملف</span>
                        <ChevronLeft size={14} />
                      </button>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>

        {totalPages > 1 && (
          <nav className="students-pagination" aria-label="الصفحات">
            <button
              onClick={() => setPage(current - 1)}
              disabled={current === 1}
              aria-label="السابق"
            >
              <ChevronRight size={14} />
            </button>
            {pages.map((n) => (
              <button
                key={n}
                className={n === current ? "active" : ""}
                onClick={() => setPage(n)}
                aria-current={n === current ? "page" : undefined}
              >
                {n}
              </button>
            ))}
            <button
              onClick={() => setPage(current + 1)}
              disabled={current === totalPages}
              aria-label="التالي"
            >
              <ChevronLeft size={14} />
            </button>
          </nav>
        )}
      </section>

      <div className="students-note">
        <Info size={16} />
        <span>تظهر هذه القائمة الطلاب المسندين إليك في سجل الإرشاد الأكاديمي.</span>
      </div>
    </div>
  );
}

export default Students;