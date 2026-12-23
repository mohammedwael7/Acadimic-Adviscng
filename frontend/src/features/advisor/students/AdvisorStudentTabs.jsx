import { useStudentTabData as useTabData } from "./hooks/useStudentTabData";
import { FileX } from "lucide-react";
import { Badge } from "../../../shared/components/Shared";
import { MobileCards } from "../../../shared/components/MobileCards";
import { val } from "../../../shared/utils/format";
import {
  getAdvisorStudentOverview,
  getAdvisorStudentTranscript,
  getAdvisorStudentStudyPlan,
  getAdvisorStudentRegistration,
} from "./advisorStudentsService";
import { TermCard } from "../../student/transcript/Transcript";
import { TermTable } from "../../student/study-plan/StudyPlan";
import "../../../shared/styles/Dashboard.css";
import "../../student/transcript/Transcript.css";
import "../../student/study-plan/StudyPlan.css";
import "./AdvisorStudent.css";

/* تابات ملف الطالب عند المرشد (تصميم 03–06). البيانات جاهزة من الباك، الفرونت بيعرض بس. */

function NoData() {
  return (
    <div className="empty-box">
      <span className="empty-icon"><FileX size={22} /></span>
      <strong>لا توجد بيانات لهذا الطالب</strong>
    </div>
  );
}

// حقل بعنوان صغير فوق القيمة (value نص، أو children لو محتاج تنسيق)
const Field = ({ label, value, children }) => (
  <div className="stu-field">
    <small>{label}</small>
    <span>{children ?? val(value)}</span>
  </div>
);

/* ---------- 03 · نظرة عامة ---------- */
export function StudentOverviewTab() {
  const data = useTabData(getAdvisorStudentOverview);
  if (data === null) return <NoData />;
  const p = data?.personal;
  const a = data?.academic;
  const current = data?.currentCourses ?? [];
  const failed = data?.failedCourses ?? [];

  return (
    <>
      <div className="stu-overview">
        <section className="card">
          <h3 className="dash-head-solo">المعلومات الشخصية والأكاديمية</h3>
          <div className="stu-grid stu-grid-3">
            <Field label="اسم الطالب" value={p?.name} />
            <Field label="الرقم الجامعي" value={p?.studentCode} />
            <Field label="البريد الجامعي" value={p?.email} />
            <Field label="البرنامج" value={p?.program} />
            <Field label="القسم" value={p?.department} />
            <Field label="المستوى الدراسي" value={p?.level} />
            <Field label="العام الدراسي" value={p?.academicYear} />
            <Field label="بيانات القيد" value={p?.enrollment} />
            <Field label="الفصل الحالي" value={p?.term} />
          </div>
        </section>

        <section className="card">
          <h3 className="dash-head-solo">الملخص الأكاديمي</h3>
          <div className="stu-grid stu-grid-2">
            <Field label="المعدل التراكمي">{a && <bdi dir="ltr">{a.gpa} / {a.gpaScale}</bdi>}</Field>
            <Field label="الساعات المكتسبة" value={a ? `${a.earnedHours} من ${a.requiredHours}` : ""} />
            <Field label="الساعات المسجلة" value={a?.registeredHours} />
            <Field label="المقررات المجتازة" value={a?.passedCourses} />
            <Field label="الفصل الحالي" value={a?.currentTerm} />
          </div>
        </section>
      </div>

      <section className="card">
        <h3 className="dash-head-solo">مقررات الفصل الحالي</h3>
        <div className="table-wrap m-hide-sm">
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
              {current.map((c) => (
                <tr key={c.id}>
                  <td>{c.name}</td>
                  <td>{c.code}</td>
                  <td>{c.hours} ساعات</td>
                  <td>{c.prerequisite || "---"}</td>
                  <td>{c.status && <Badge type={c.status.type}>{c.status.label}</Badge>}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <MobileCards
          items={current.map((c) => ({
            key: c.id,
            title: c.name,
            badge: c.status,
            meta: [`كود المقرر: ${c.code}`, `${c.hours} ساعات`, `المتطلب: ${c.prerequisite || "---"}`],
          }))}
        />
        {data && current.length === 0 && <p className="note">لا توجد مقررات مسجلة في الفصل الحالي.</p>}
      </section>

      {failed.length > 0 && (
        <section className="card">
          <h3 className="dash-head-solo">مقررات لم يتم اجتيازها</h3>
          <div className="table-wrap m-hide-sm">
            <table className="courses-table plan-table">
              <thead>
                <tr>
                  <th>اسم المقرر</th>
                  <th>كود المقرر</th>
                  <th>الساعات</th>
                  <th>الدرجة</th>
                  <th>الحالة</th>
                </tr>
              </thead>
              <tbody>
                {failed.map((c) => (
                  <tr key={c.id}>
                    <td>{c.name}</td>
                    <td>{c.code}</td>
                    <td>{c.hours} ساعات</td>
                    <td className="stu-score-fail">{val(c.score)}</td>
                    <td>{c.status && <Badge type={c.status.type}>{c.status.label}</Badge>}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <MobileCards
            items={failed.map((c) => ({
              key: c.id,
              title: c.name,
              badge: c.status,
              tone: "error",
              meta: [`كود المقرر: ${c.code}`, `${c.hours} ساعات`, `الدرجة: ${val(c.score)}`],
            }))}
          />
        </section>
      )}
    </>
  );
}

/* ---------- 04 · السجل الأكاديمي ----------
شكل البيانات: { summary: { gpa, gpaScale, earnedHours, gpaHours, qualityPoints }, gradeScale, terms: [...] }
(الفصول نفس شكل سجل الطالب في transcriptStatic.js) */
export function StudentTranscriptTab() {
  const data = useTabData(getAdvisorStudentTranscript);
  if (data === null) return <NoData />;
  const s = data?.summary;

  return (
    <>
      <section className="card">
        <h3 className="dash-head-solo">ملخص السجل المعتمد</h3>
        <div className="tr-summary stu-summary-3">
          {[
            { label: "المعدل التراكمي", value: val(s?.gpa) },
            { label: "الساعات المكتسبة", value: val(s?.earnedHours) },
            { label: "ساعات المعدل", value: val(s?.gpaHours) },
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
              {s.qualityPoints} نقطة ÷ {s.gpaHours} ساعة محتسبة في المعدل ={" "}
              <bdi className="tr-ltr" dir="ltr">{s.gpa} / {s.gpaScale}</bdi>
            </>
          ) : (
            ""
          )}
        </p>
        <p className="note">{data?.gradeScale ?? ""}</p>
      </section>

      {(data?.terms ?? []).map((t) => (
        <TermCard t={t} key={t.id} mobileCards />
      ))}

      <section className="tr-how">
        <h4>كيف تُحتسب النتائج؟</h4>
        <p>المقرر الراسب يظل ظاهرًا ويدخل في حساب المعدل بصفر نقاط، دون ساعات مكتسبة.</p>
        <p>عند تكرار الرسوب في مقرر، يُحتسب الرسوب مرة واحدة فقط في المعدل التراكمي (مادة 20).</p>
        <p>لا تُحتسب مقررات الفصل الحالي قبل اعتماد نتائجها.</p>
      </section>
    </>
  );
}

/* ---------- 05 · الخطة الدراسية ----------
شكل البيانات:
{ title, summary, currentTerm, terms: [{ key, level, semester, hours, courses: [{ id, name, code, hours, prerequisite, status, retake }] }] }
*/
const PLAN_LEGEND = [
  { key: "passed", label: "مجتازة", type: "success" },
  { key: "inProgress", label: "قيد الدراسة", type: "info" },
  { key: "remaining", label: "متبقية", type: "muted" },
  { key: "planned", label: "مخطط لها", type: "warning" },
];

const hoursLabel = (h) => (h === 1 ? "ساعة واحدة" : h === 2 ? "ساعتان" : `${h} ساعات`);

export function StudentStudyPlanTab() {
  const data = useTabData(getAdvisorStudentStudyPlan);
  if (data === null) return <NoData />;

  return (
    <>
      <section className="card">
        <h3 className="dash-head-solo">{data?.title ?? ""}</h3>
        <p className="stu-lead">{data?.summary ?? ""}</p>
        <div className="plan-legend">
          {PLAN_LEGEND.map((l) => (
            <Badge key={l.key} type={l.type}>{l.label}</Badge>
          ))}
        </div>
        <p className="note">هذه خريطة متطلبات وليست سجل درجات. اجتياز المتطلبات السابقة شرط لإتاحة المقررات.</p>
      </section>

      {(data?.terms ?? []).map((t) => (
        <TermTable
          key={t.key}
          term={t}
          courses={t.courses.map((c) => ({ ...c, hoursLabel: hoursLabel(c.hours) }))}
          isCurrent={data.currentTerm === t.key}
          mobileCards
        />
      ))}
    </>
  );
}

/* ---------- 06 · تسجيل المقررات (عرض فقط) ----------
شكل البيانات:
{
  semester, submittedAt, hours, count, termLabel,
  status: { label, type },
  courses: [{ id, name, code, hours, type, status: { label, type } }],
  log: [{ id, text, time }]
}
*/
export function StudentRegistrationTab() {
  const data = useTabData(getAdvisorStudentRegistration);
  if (data === null) return <NoData />;
  const courses = data?.courses ?? [];
  const log = data?.log ?? [];

  return (
    <>
      <section className="card">
        <div className="stu-reg-head">
          <h3 className="dash-head-solo">ملخص التسجيل</h3>
          {data?.status && <Badge type={data.status.type}>• {data.status.label}</Badge>}
        </div>
        <div className="stu-grid stu-grid-4 stu-grid-flat">
          <Field label="الفصل الدراسي" value={data?.semester} />
          <Field label="تاريخ الإرسال" value={data?.submittedAt} />
          <Field label="الساعات المسجلة" value={data?.hours} />
          <Field label="عدد المقررات" value={data?.count} />
        </div>
        <p className="stu-info">
          أرسل الطالب هذا التسجيل. المراجعة الإرشادية للاطلاع، وليست خطوة اعتماد إلزامية.
        </p>
      </section>

      <section className="card">
        <h3 className="dash-head-solo">المقررات المسجلة</h3>
        <p className="stu-lead">
          {data?.termLabel ? `المقررات التي سجلها الطالب ل${data.termLabel}. للاطلاع فقط.` : ""}
        </p>
        <div className="table-wrap m-hide-sm">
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
              {courses.map((c) => (
                <tr key={c.id}>
                  <td>{c.name}</td>
                  <td>{c.code}</td>
                  <td>{c.hours} ساعات</td>
                  <td>{c.type}</td>
                  <td>{c.status && <Badge type={c.status.type}>{c.status.label}</Badge>}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <MobileCards
          items={courses.map((c) => ({
            key: c.id,
            title: c.name,
            badge: c.status,
            meta: [`كود المقرر: ${c.code}`, `${c.hours} ساعات`, c.type],
          }))}
        />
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
