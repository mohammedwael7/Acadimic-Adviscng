// import { useEffect, useState } from "react";
// import { CalendarDays } from "lucide-react";
// import { Badge, val } from "../components/common/Shared";
// import { getTranscript } from "../services/transcriptService";
// import "./Dashboard.css";
// import "./Transcript.css";

// /* شكل البيانات المتوقعة من الباك (أسماء افتراضية):
// {
//   summary: { gpa, earnedHours, gpaHours, registeredHours, qualityPoints },
//   terms: [{
//     id, academicYear: "2024-2025", level: "المستوى الأول", term: "الفصل الأول", department,
//     cumulative: { total, max, percent, grade, points, hours },
//     semester:   { total, max, percent, grade, points, hours },
//     courses: [{ id, code, name, hours, max, min, score, points, grade, status }]
//   }]
// }
// status: passed | failed | withdrawn
// */

// const one = (n) => (n == null ? "" : Number(n).toFixed(1));
// const pct = (n) => (n == null ? "" : `${Number(n).toFixed(2)}%`);
// const ratio = (t, m) => (t == null || m == null ? "" : `${t} / ${m}`);

// const PASS = {
//   passed: { label: "نعم", type: "success" },
//   failed: { label: "لا", type: "error" },
//   withdrawn: { label: "منسحب", type: "muted" },
// };

// function StatsRow({ title, s }) {
//   const cells = [
//     { label: "المجموع", value: ratio(s?.total, s?.max) },
//     { label: "النسبة", value: pct(s?.percent) },
//     { label: "التقدير", value: val(s?.grade) },
//     { label: "النقاط", value: one(s?.points) },
//     { label: "الساعات المجتازة", value: val(s?.hours) },
//   ];
//   return (
//     <div className="tr-stat-row">
//       <strong>{title}</strong>
//       {cells.map((c) => (
//         <div key={c.label}>
//           <small>{c.label}</small>
//           <span>{c.value}</span>
//         </div>
//       ))}
//     </div>
//   );
// }

// function TermCard({ t }) {
//   return (
//     <section className="card">
//       <h3 className="dash-head-solo">العام الأكاديمي: {t.academicYear}</h3>

//       <div className="tr-meta">
//         <div><small>المستوى الدراسي</small><span>{val(t.level)}</span></div>
//         <div><small>الفصل الدراسي</small><span>{val(t.term)}</span></div>
//         <div><small>القسم / الشعبة</small><span>{val(t.department)}</span></div>
//       </div>

//       <div className="tr-stats">
//         <StatsRow title="تراكمي الفصل" s={t.cumulative} />
//         <StatsRow title="نتيجة الفصل" s={t.semester} />
//       </div>

//       <div className="table-wrap">
//         <table className="courses-table tr-table">
//           <thead>
//             <tr>
//               <th>م</th>
//               <th>كود المقرر</th>
//               <th>اسم المقرر</th>
//               <th>عظمى</th>
//               <th>صغرى</th>
//               <th>ساعات</th>
//               <th>نقاط</th>
//               <th>درجة</th>
//               <th>تقدير</th>
//               <th>ناجح</th>
//             </tr>
//           </thead>
//           <tbody>
//             {(t.courses ?? []).map((c, i) => {
//               const p = PASS[c.status];
//               return (
//                 <tr key={c.id ?? i}>
//                   <td>{i + 1}</td>
//                   <td>{c.code}</td>
//                   <td>{c.name}</td>
//                   <td>{val(c.max)}</td>
//                   <td>{val(c.min)}</td>
//                   <td>{val(c.hours)}</td>
//                   <td>{one(c.points)}</td>
//                   <td>{c.score == null ? "—" : c.score}</td>
//                   <td>{val(c.grade)}</td>
//                   <td>{p && <Badge type={p.type}>{p.label}</Badge>}</td>
//                 </tr>
//               );
//             })}
//           </tbody>
//         </table>
//       </div>
//     </section>
//   );
// }

// function Transcript() {
//   const [data, setData] = useState(null);

//   useEffect(() => {
//     getTranscript()
//       .then(setData)
//       .catch(() => setData(null));
//   }, []);

//   const s = data?.summary;
//   const terms = data?.terms ?? [];

//   return (
//     <div className="dash">
//       <div>
//         <h1 className="dash-title">السجل الأكاديمي</h1>
//         <p className="dash-sub">نتائج دراسية حسب العام والفصل الدراسي</p>
//       </div>

//       {/* ملخص السجل المعتمد */}
//       <section className="card">
//         <h3 className="dash-head-solo">ملخص السجل المعتمد</h3>
//         <div className="tr-summary">
//           {[
//             { label: "المعدل التراكمي", value: val(s?.gpa) },
//             { label: "الساعات المكتسبة", value: val(s?.earnedHours) },
//             { label: "ساعات المعدل", value: val(s?.gpaHours) },
//             { label: "الساعات المسجلة", value: val(s?.registeredHours) },
//           ].map((c) => (
//             <div className="tr-sum-card" key={c.label}>
//               <span><i className="dot" style={{ background: "var(--success)" }} /> {c.label}</span>
//               <strong>{c.value}</strong>
//             </div>
//           ))}
//         </div>

//         <p className="tr-formula">
//           {s ? `${val(s.qualityPoints)} نقطة ÷ ${val(s.gpaHours)} ساعة محتسبة في المعدل = ${val(s.gpa)} / 4.00` : ""}
//         </p>
//         <p className="note">سلم الدرجات: A = 4.0 · B+ = 3.5 · B = 3.0 · C = 2.0 · F = 0.0 · W = منسحب</p>
//       </section>

//       {/* الفصول: بتظهر بس لو فيها بيانات */}
//       {terms.map((t) => (
//         <TermCard t={t} key={t.id ?? `${t.academicYear}-${t.term}`} />
//       ))}

//       {data && terms.length === 0 && (
//         <div className="empty-box">
//           <span className="empty-icon"><CalendarDays size={22} /></span>
//           <strong>لا توجد نتائج معتمدة بعد</strong>
//           <p>ستظهر نتائج كل فصل هنا بعد اعتمادها.</p>
//         </div>
//       )}

//       {/* كيف تحتسب النتائج */}
//       <section className="tr-how">
//         <h4>كيف تُحتسب النتائج؟</h4>
//         <p>المقرر الراسب F يظل ظاهرًا ويدخل في حساب المعدل بصفر نقاط دون ساعات مكتسبة.</p>
//         <p>المقرر المنسحب W يظل ظاهرًا لكنه لا يدخل في المعدل ولا في الساعات المكتسبة.</p>
//         <p>لا تُحتسب مقررات الفصل الحالي قبل اعتماد نتائجها.</p>
//       </section>

//       <p className="dash-footer">جامعة الزقازيق · نظام الإرشاد الأكاديمي</p>
//     </div>
//   );
// }

// export default Transcript;

import { useEffect, useState } from "react";
import { CalendarDays } from "lucide-react";
import { Badge } from "../components/common/Shared";
import { MobileCards } from "../components/common/MobileCards";
import { val } from "../utils/format";
import { getTranscript } from "../services/transcriptService";
import { TRANSCRIPT_STATIC, USE_STATIC } from "./transcriptStatic";
import "./Dashboard.css";
import "./Transcript.css";


const one = (n) => (n == null ? "" : Number(n).toFixed(1));
const pct = (n) => (n == null ? "" : `${Number(n).toFixed(2)}%`);
const ratio = (t, m) => (t == null || m == null ? "" : `${t} / ${m}`);

const PASS = {
  passed: { label: "نعم", type: "success" },
  failed: { label: "لا", type: "error" },
  withdrawn: { label: "منسحب", type: "muted" },
};

function StatsRow({ title, s }) {
  const cells = [
    { label: "المجموع", value: ratio(s?.total, s?.max), ltr: true },
    { label: "النسبة", value: pct(s?.percent), ltr: true },
    { label: "التقدير", value: val(s?.grade) },
    { label: "النقاط", value: one(s?.points) },
    { label: "الساعات المجتازة", value: val(s?.hours) },
  ];
  return (
    <div className="tr-stat-row">
      <strong>{title}</strong>
      {cells.map((c) => (
        <div key={c.label}>
          <small>{c.label}</small>
          <span>{c.ltr ? <bdi className="tr-ltr">{c.value}</bdi> : c.value}</span>
        </div>
      ))}
    </div>
  );
}

// فصل واحد في السجل، بتستخدمه صفحة الطالب وتاب السجل عند المرشد
// mobileCards: يعرض كروت مكان الجدول على الموبايل (تصميم المرشد)
export function TermCard({ t, mobileCards = false }) {
  return (
    <section className="card">
      <h3 className="dash-head-solo">العام الأكاديمي: <bdi dir="ltr">{t.academicYear}</bdi></h3>

      <div className="tr-meta">
        <div><small>المستوى الدراسي</small><span>{val(t.level)}</span></div>
        <div><small>الفصل الدراسي</small><span>{val(t.term)}</span></div>
        <div><small>القسم / الشعبة</small><span>{val(t.department)}</span></div>
      </div>

      <div className="tr-stats">
        <StatsRow title="تراكمي الفصل" s={t.cumulative} />
        <StatsRow title="نتيجة الفصل" s={t.semester} />
      </div>

      <div className={`table-wrap ${mobileCards ? "m-hide-sm" : ""}`}>
        <table className="courses-table tr-table">
          <thead>
            <tr>
              <th>م</th>
              <th>كود المقرر</th>
              <th>اسم المقرر</th>
              <th>عظمى</th>
              <th>صغرى</th>
              <th>ساعات</th>
              <th>نقاط</th>
              <th>درجة</th>
              <th>تقدير</th>
              <th>ناجح</th>
            </tr>
          </thead>
          <tbody>
            {(t.courses ?? []).map((c, i) => {
              const p = PASS[c.status];
              return (
                <tr key={c.id ?? i}>
                  <td>{i + 1}</td>
                  <td>{c.code}</td>
                  <td>{c.name}</td>
                  <td>{val(c.max)}</td>
                  <td>{val(c.min)}</td>
                  <td>{val(c.hours)}</td>
                  <td>{one(c.points)}</td>
                  <td>{c.score == null ? "—" : c.score}</td>
                  <td>{val(c.grade)}</td>
                  <td>{p && <Badge type={p.type}>{p.label}</Badge>}</td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
      {mobileCards && (
        <MobileCards
          items={(t.courses ?? []).map((c, i) => ({
            key: c.id ?? i,
            num: i + 1,
            title: c.name,
            badge: PASS[c.status],
            meta: [
              `كود المقرر: ${c.code}`,
              `عظمى: ${val(c.max)}`,
              `صغرى: ${val(c.min)}`,
              `ساعات: ${val(c.hours)}`,
              `نقاط: ${one(c.points)}`,
              `درجة: ${c.score == null ? "—" : c.score}`,
              c.grade ? `تقدير: ${c.grade}` : "",
            ],
          }))}
        />
      )}
    </section>
  );
}

// محتوى السجل (من غير عنوان الصفحة)، بتستخدمه صفحة الطالب وتاب السجل عند المرشد
export function TranscriptContent({ data }) {
  const s = data?.summary;
  const terms = data?.terms ?? [];

  return (
    <>
      {/* ملخص السجل المعتمد */}
      <section className="card">
        <h3 className="dash-head-solo">ملخص السجل المعتمد</h3>
        <div className="tr-summary">
          {[
            { label: "المعدل التراكمي", value: val(s?.gpa) },
            { label: "الساعات المكتسبة", value: val(s?.earnedHours) },
            { label: "ساعات المعدل", value: val(s?.gpaHours) },
            { label: "الساعات المسجلة", value: val(s?.registeredHours) },
          ].map((c) => (
            <div className="tr-sum-card" key={c.label}>
              <span><i className="dot" style={{ background: "var(--success)" }} /> {c.label}</span>
              <strong>{c.value}</strong>
            </div>
          ))}
        </div>

        <p className="tr-formula">
          {s ? (
            <>
              {val(s.qualityPoints)} نقطة ÷ {val(s.gpaHours)} ساعة محتسبة في المعدل ={" "}
              <bdi className="tr-ltr">{val(s.gpa)} / 4.00</bdi>
          </>
        ) : (
          ""
        )}
      </p>
      <p className="note">سلم الدرجات: A = 4.0 · B+ = 3.5 · B = 3.0 · C = 2.0 · F = 0.0 · W = منسحب</p>
    </section>

    {/* الفصول: بتظهر بس لو فيها بيانات، والفصل الجديد بيظهر لوحده بعد اعتماده */}
    {terms.map((t) => (
      <TermCard t={t} key={t.id ?? `${t.academicYear}-${t.term}`} />
    ))}

    {data && terms.length === 0 && (
      <div className="empty-box">
        <span className="empty-icon"><CalendarDays size={22} /></span>
        <strong>لا توجد نتائج معتمدة بعد</strong>
        <p>ستظهر نتائج كل فصل هنا بعد اعتمادها.</p>
      </div>
    )}

    {/* كيف تحتسب النتائج */}
    <section className="tr-how">
      <h4>كيف تُحتسب النتائج؟</h4>
      <p>المقرر الراسب F يظل ظاهرًا ويدخل في حساب المعدل بصفر نقاط دون ساعات مكتسبة.</p>
      <p>المقرر المنسحب W يظل ظاهرًا لكنه لا يدخل في المعدل ولا في الساعات المكتسبة.</p>
      <p>لا تُحتسب مقررات الفصل الحالي قبل اعتماد نتائجها.</p>
    </section>
    </>
  );
}

function Transcript() {
  // البيانات الثابتة بتتحط كقيمة ابتدائية بدل setState جوه الـ effect
  const [data, setData] = useState(USE_STATIC ? TRANSCRIPT_STATIC : null);

  useEffect(() => {
    if (USE_STATIC) return;
    getTranscript()
      .then(setData)
      .catch(() => setData(null));
  }, []);

  return (
    <div className="dash">
      <div>
        <h1 className="dash-title">السجل الأكاديمي</h1>
        <p className="dash-sub">نتائج دراسية حسب العام والفصل الدراسي</p>
      </div>

      <TranscriptContent data={data} />

      <p className="dash-footer">جامعة الزقازيق · نظام الإرشاد الأكاديمي</p>
    </div>
  );
}

export default Transcript;
