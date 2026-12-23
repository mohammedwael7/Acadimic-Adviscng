import { useEffect, useState } from "react";
import { MobileCards } from "../../../shared/components/MobileCards";
import { Badge } from "../../../shared/components/Shared";
import { getStudyPlan } from "./studyPlanService";
import { PLAN_TERMS } from "./planTerms";
import "../../../shared/styles/Dashboard.css";
import "./StudyPlan.css";

/* شكل البيانات المتوقعة من الباك (أسماء افتراضية):
{
  currentTerm: "3-1",
  terms: {
    "1-1": [{ id, name, code, hours, prerequisite, status, prereqUnmet }],
    "1-2": [...],
    ...
    "4-2": [...]
  }
}
status: passed | inProgress | planned | remaining | failed
*/

const STATUS = {
  passed: { label: "مجتازة", type: "success" },
  inProgress: { label: "قيد الدراسة", type: "info" },
  planned: { label: "مخطط لها", type: "warning" },
  remaining: { label: "متبقية", type: "muted" },
  failed: { label: "راسب", type: "error" },
};

const LEGEND = ["passed", "inProgress", "remaining", "planned"];

// جدول فصل واحد، بتستخدمه صفحة الطالب وتاب الخطة عند المرشد
// mobileCards: يعرض كروت مكان الجدول على الموبايل (تصميم المرشد)
// c.hoursLabel: نص الساعات لو مختلف (ساعتان / ساعة واحدة)، و c.retake: صف إعادة مقرر بلون مميز
export function TermTable({ term, courses, isCurrent, mobileCards = false }) {
  return (
    <section className={`card ${isCurrent ? "term-current" : ""}`}>
      <h3 className="dash-head-solo">
        المستوى {term.level} · الفصل {term.semester} · {term.hours} ساعة
      </h3>
      <div className={`table-wrap ${mobileCards ? "m-hide-sm" : ""}`}>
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
            {Array.from({ length: Math.max(term.rows ?? 0, courses.length) }).map((_, i) => {
              const c = courses[i];
              const s = c ? STATUS[c.status] : null;
              return (
                <tr key={c?.id ?? i} className={c?.prereqUnmet || c?.retake ? "row-unmet" : ""}>
                  <td>{c?.name ?? ""}</td>
                  <td>{c?.code ?? ""}</td>
                  <td>{c?.hoursLabel ?? (c?.hours != null ? `${c.hours} ساعات` : "")}</td>
                  <td>{c ? c.prerequisite || "---" : ""}</td>
                  <td>{s && <Badge type={s.type}>{s.label}</Badge>}</td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
      {mobileCards && (
        <MobileCards
          items={courses.map((c, i) => ({
            key: c.id ?? i,
            title: c.name,
            badge: STATUS[c.status],
            meta: [
              c.code ? `كود المقرر: ${c.code}` : "",
              c.hoursLabel ?? `${c.hours} ساعات`,
              `المتطلب: ${c.prerequisite || "---"}`,
            ],
          }))}
        />
      )}
    </section>
  );
}

function StudyPlan() {
  const [data, setData] = useState(null);

  useEffect(() => {
    getStudyPlan()
      .then(setData)
      .catch(() => setData(null));
  }, []);

  return (
    <div className="dash">
      <div>
        <h1 className="dash-title">الخطة الدراسية</h1>
        <p className="dash-sub">رحلتك الدراسية موزعة حسب المستوى والفصل</p>
      </div>

      <section className="card">
        <h3 className="dash-head-solo">خطة برنامج علوم الحاسب · 146 ساعة</h3>
        <p className="plan-desc">
          8 فصول دراسية · 48 مقررًا · 3 ساعات لكل مقرر. تشمل 6 ساعات لمشروعي التخرج.
        </p>
        <div className="plan-legend">
          {LEGEND.map((k) => (
            <Badge key={k} type={STATUS[k].type}>{STATUS[k].label}</Badge>
          ))}
        </div>
        <p className="note">هذه خريطة متطلبات وليست سجل درجات. اجتياز المتطلبات السابقة شرط لإتاحة المقررات.</p>
      </section>

      {PLAN_TERMS.map((t) => (
        <TermTable
          key={t.key}
          term={t}
          courses={data?.terms?.[t.key] ?? []}
          isCurrent={data?.currentTerm === t.key}
        />
      ))}

      <p className="dash-footer">جامعة الزقازيق · نظام الإرشاد الأكاديمي</p>
    </div>
  );
}

export default StudyPlan;