import { Badge } from "../../components/common/Shared";
import { LEVELS } from "./studentLabels";
import "../Dashboard.css";
import "../StudyPlan.css";

// نفس شكل صفحة الخطة الدراسية عند الطالب، لكن ببيانات الطالب اللي المرشد فاتح ملفه

const STATUS = {
  passed: { label: "مجتازة", type: "success" },
  inProgress: { label: "قيد الدراسة", type: "info" },
  planned: { label: "مخطط لها", type: "warning" },
  remaining: { label: "متبقية", type: "muted" },
  failed: { label: "راسب", type: "error" },
};

const TERMS = { 1: "الأول", 2: "الثاني" };

function Info({ label, value }) {
  return (
    <div className="sp-field">
      <span>{label}</span>
      <strong>{value ?? "—"}</strong>
    </div>
  );
}

function TermTable({ termKey, courses, isCurrent }) {
  const [level, semester] = termKey.split("-").map(Number);
  const hours = courses.reduce((sum, c) => sum + (c.hours ?? 0), 0);

  return (
    <section className={`card ${isCurrent ? "term-current" : ""}`}>
      <h3 className="dash-head-solo">
        المستوى {LEVELS[level]} · الفصل {TERMS[semester]} · {hours} ساعة
      </h3>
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
          <tbody>
            {courses.map((c) => {
              const s = STATUS[c.status];
              return (
                <tr key={c.id ?? c.code} className={c.prereqUnmet ? "row-unmet" : ""}>
                  <td>{c.name}</td>
                  <td>{c.code}</td>
                  <td>{c.hours != null ? `${c.hours} ساعات` : ""}</td>
                  <td>{c.prerequisite || "---"}</td>
                  <td>{s && <Badge type={s.type}>{s.label}</Badge>}</td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
    </section>
  );
}

function StudentStudyPlan({ plan, currentLevel }) {
  if (!plan) {
    return (
      <section className="sp-card">
        <p className="sp-empty">لا توجد خطة دراسية لهذا الطالب.</p>
      </section>
    );
  }

  const keys = Object.keys(plan.terms ?? {}).sort();

  return (
    <div className="sp-stack">
      <section className="sp-card">
        <h2>الخطة المعتمدة للبرنامج</h2>
        <div className="sp-fields sp-fields--4">
          <Info label="البرنامج" value={plan.programName} />
          <Info label="نسخة الخطة" value={plan.planVersion} />
          <Info label="المستوى الحالي" value={currentLevel} />
          <Info label="إجمالي متطلبات البرنامج" value={`${plan.totalCredits} ساعة`} />
        </div>
      </section>

      {keys.map((k) => (
        <TermTable
          key={k}
          termKey={k}
          courses={plan.terms[k]}
          isCurrent={plan.currentTerm === k}
        />
      ))}
    </div>
  );
}

export default StudentStudyPlan;