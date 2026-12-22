import { useEffect, useState } from "react";
import { useOutletContext } from "react-router-dom";
import { LayoutDashboard } from "lucide-react";
import { Badge } from "../components/common/Shared";
import { val } from "../utils/format";
import {
  getAdvisorStudentTranscript,
  getAdvisorStudentStudyPlan,
  getAdvisorStudentRegistration,
} from "../services/advisorService";
import { TranscriptContent } from "./Transcript";
import { TRANSCRIPT_STATIC, USE_STATIC } from "./transcriptStatic";
import { TermTable } from "./StudyPlan";
import { PLAN_TERMS } from "./planTerms";
import "./Dashboard.css";
import "./StudyPlan.css";
import "./AdvisorStudent.css";

// بيحمّل بيانات التاب بالـ id بتاع الطالب من الـ Outlet
function useTabData(load) {
  const { id } = useOutletContext();
  const [data, setData] = useState(null);
  useEffect(() => {
    load(id)
      .then(setData)
      .catch(() => setData(null));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [id]);
  return data;
}

/* ---------- نظرة عامة (لسه مفيش تصميم) ---------- */
export function StudentOverviewTab() {
  return (
    <div className="empty-box">
      <span className="empty-icon"><LayoutDashboard size={22} /></span>
      <strong>نظرة عامة (قيد التنفيذ)</strong>
    </div>
  );
}

/* ---------- السجل الأكاديمي: نفس محتوى سجل الطالب ---------- */
// USE_STATIC نفس مفتاح صفحة الطالب في transcriptStatic.js
const loadTranscript = (id) =>
  USE_STATIC ? Promise.resolve(TRANSCRIPT_STATIC) : getAdvisorStudentTranscript(id);

export function StudentTranscriptTab() {
  const data = useTabData(loadTranscript);
  return <TranscriptContent data={data} />;
}

/* ---------- الخطة الدراسية ----------
شكل البيانات: نفس خطة الطالب + info
{ currentTerm, terms: { "1-1": [...] }, info: { program, planName, level, totalCredits } }
*/
export function StudentStudyPlanTab() {
  const data = useTabData(getAdvisorStudentStudyPlan);
  const info = data?.info;

  return (
    <>
      <section className="card">
        <h3 className="dash-head-solo">الخطة المعتمدة للبرنامج</h3>
        <div className="stu-fields">
          <div><small>البرنامج</small><span>{val(info?.program)}</span></div>
          <div><small>نسخة الخطة</small><span>{val(info?.planName)}</span></div>
          <div><small>المستوى الحالي</small><span>{val(info?.level)}</span></div>
          <div><small>إجمالي متطلبات البرنامج</small><span>{val(info?.totalCredits, " ساعة")}</span></div>
        </div>
      </section>

      {PLAN_TERMS.map((t) => (
        <TermTable
          key={t.key}
          term={t}
          courses={data?.terms?.[t.key] ?? []}
          isCurrent={data?.currentTerm === t.key}
        />
      ))}
    </>
  );
}

/* ---------- تسجيل المواد (عرض فقط) ----------
شكل البيانات:
{
  semester, submittedAt, hours, count,
  status: { label, type },
  courses: [{ id, name, code, hours, type, status: { label, type } }],
  log: [{ id, text, time }]
}
*/
export function StudentRegistrationTab() {
  const { student } = useOutletContext();
  const data = useTabData(getAdvisorStudentRegistration);
  const courses = data?.courses ?? [];
  const log = data?.log ?? [];
  const rows = data ? courses : [undefined, undefined, undefined]; // صفوف هيكلية قبل وصول البيانات

  return (
    <>
      <section className="card">
        <div className="stu-reg-head">
          <h3 className="dash-head-solo">ملخص التسجيل</h3>
          {data?.status && <Badge type={data.status.type}>{data.status.label}</Badge>}
        </div>
        <div className="stu-fields">
          <div><small>الفصل الدراسي</small><span>{val(data?.semester)}</span></div>
          <div><small>تاريخ الإرسال</small><span>{val(data?.submittedAt)}</span></div>
          <div><small>الساعات المسجلة</small><span>{val(data?.hours)}</span></div>
          <div><small>عدد المقررات</small><span>{val(data?.count)}</span></div>
        </div>
        <p className="stu-info">
          أرسل الطالب هذا التسجيل. المراجعة الإرشادية للاطلاع، وليست خطوة اعتماد إلزامية.
        </p>
      </section>

      <section className="card">
        <h3 className="dash-head-solo">المقررات المسجلة</h3>
        <p className="stu-lead">{student?.term ? `تم تسجيل هذه المقررات في ${student.term}.` : ""}</p>
        <div className="table-wrap">
          <table className="courses-table stu-reg-table">
            <thead>
              <tr>
                <th>اسم المقرر</th>
                <th>كود المقرر</th>
                <th>الساعات</th>
                <th>نوع المقرر</th>
                <th>الحالة</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((c, i) => (
                <tr key={c?.id ?? i}>
                  <td>{c?.name ?? ""}</td>
                  <td>{c?.code ?? ""}</td>
                  <td>{c?.hours != null ? `${c.hours} ساعات` : ""}</td>
                  <td>{c?.type ?? ""}</td>
                  <td>{c?.status && <Badge type={c.status.type}>{c.status.label}</Badge>}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        {data && courses.length === 0 && <p className="note">لا توجد مقررات مسجلة لهذا الفصل.</p>}
      </section>

      <section className="card">
        <h3 className="dash-head-solo">سجل التغييرات</h3>
        {log.length > 0 ? (
          <ul className="stu-log">
            {log.map((l) => (
              <li key={l.id}>
                <strong>{l.text}</strong>
                <span>{l.time}</span>
              </li>
            ))}
          </ul>
        ) : (
          <p className="note">{data ? "لا توجد تغييرات مسجلة على طلب التسجيل." : ""}</p>
        )}
      </section>
    </>
  );
}
