import { Link, useParams, useSearchParams } from "react-router-dom";
import StudyPlanView from "../../../shared/academic/StudyPlanView";
import TranscriptView from "../../../shared/academic/TranscriptView";
import { CODE, CREDITS, PREREQUISITES, byCourse, status } from "../../../shared/academic/courseColumns";
import ImprovementTab from "./ImprovementTab";
import RegistrationTab from "./RegistrationTab";
import defaultAvatar from "../../../assets/default-avatar.svg";
import { Card, Details, Loaded, Page, Table, Tabs } from "../../../shared/ui";
import { useApi } from "../../../shared/hooks/useApi";
import {
  getDashboard,
  getEnrollments,
  getProfile,
  getStudyPlan,
  getTranscript,
} from "../../../shared/services/students";
import {
  creditsText,
  levelName,
  outOfFive,
  semesterName,
  termName,
  yearText,
} from "../../../shared/utils/format";
import "./AdvisorStudent.css";
import { standingBadge } from "../../../shared/utils/labels";

function Overview({ profile: p }) {
  const enrolled = useApi(() => getEnrollments(p.studentId), p.studentId);
  const plan = useApi(() => getStudyPlan(p.studentId), p.studentId);
  return (
    <Loaded query={[enrolled, plan]}>
      {({ items, totalCredits }, { terms }) => {
        // The plan says which courses failed and are not passed yet; the page only lists them.
        const failed = terms.flatMap((t) => t.courses).filter((c) => c.status === "Failed");
        return (
          <>
            <div className="split">
              <Card title="المعلومات الشخصية والأكاديمية">
                <Details
                  rows={[
                    ["اسم الطالب", p.fullName],
                    ["البريد الجامعي", p.universityEmail],
                    ["القسم", p.department],
                    ["البرنامج", p.program ?? `شعبة ${p.division}`],
                    ["المستوى الدراسي", levelName(p.level)],
                  ]}
                />
              </Card>
              <Card title="الملخص الأكاديمي" badge={standingBadge(p.standing)}>
                <Details
                  rows={[
                    ["المعدل التراكمي", outOfFive(p.cgpa)],
                    ["الساعات المكتسبة", `${p.earnedCredits} من ${p.totalCredits}`],
                    ["الساعات المسجلة", creditsText(totalCredits)],
                    ["المقررات المسجلة", items.length],
                    ["الفصل الحالي", semesterName(p.semester)],
                  ]}
                />
              </Card>
            </div>
            {items.length > 0 && (
              <Card title="مقررات الفصل الحالي">
                <Table
                  label="مقررات الفصل الحالي"
                  rows={items}
                  rowKey={byCourse}
                  columns={[
                    { head: "اسم المقرر", main: true, cell: (c) => c.name },
                    CODE,
                    CREDITS,
                    PREREQUISITES,
                    status("قيد الدراسة", "info"),
                  ]}
                />
              </Card>
            )}
            {failed.length > 0 && (
              <Card title="مقررات لم يتم اجتيازها">
                <Table
                  label="مقررات لم يتم اجتيازها"
                  rows={failed}
                  rowKey={byCourse}
                  columns={[
                    { head: "اسم المقرر", main: true, cell: (c) => c.name },
                    CODE,
                    CREDITS,
                    status("راسب", "error"),
                  ]}
                />
              </Card>
            )}
          </>
        );
      }}
    </Loaded>
  );
}

function Transcript({ profile: { studentId } }) {
  const query = useApi(() => getTranscript(studentId), studentId);
  return <Loaded query={query}>{(transcript) => <TranscriptView transcript={transcript} />}</Loaded>;
}

function StudyPlan({ profile: { studentId } }) {
  const query = useApi(() => getStudyPlan(studentId), studentId);
  return <Loaded query={query}>{(plan) => <StudyPlanView plan={plan} />}</Loaded>;
}

const TABS = [
  { key: "overview", text: "نظرة عامة", title: "ملف الطالب", Tab: Overview },
  { key: "transcript", text: "السجل الأكاديمي", Tab: Transcript },
  { key: "plan", text: "الخطة الدراسية", Tab: StudyPlan },
  { key: "registration", text: "تسجيل المقررات", Tab: RegistrationTab },
  { key: "improvement", text: "خطة التحسين", Tab: ImprovementTab },
];

function AdvisorStudent() {
  const { id } = useParams();
  const [params, setParams] = useSearchParams();
  const profile = useApi(() => getProfile(id), id);
  // The semester that is open for registration, or else the running one.
  const dashboard = useApi(() => getDashboard(id), id);
  const { key, text, title, Tab } = TABS.find((t) => t.key === params.get("tab")) ?? TABS[0];
  return (
    <Page
      title={title ?? text}
      crumbs={
        <>
          <Link className="text-link" to="/advisor/students">
            الطلاب
          </Link>
          {profile.data && <span>› {profile.data.fullName}</span>}
        </>
      }
    >
      <Loaded query={[profile, dashboard]}>
        {(p, { registration }) => (
          <>
            <section className="card" aria-label="الطالب">
              <div className="card-head">
                <div className="person">
                  {/* A fixed picture: the API has no photo of the student. */}
                  <img className="person-photo" src={defaultAvatar} alt="" />
                  <div>
                    <h2>{p.fullName}</h2>
                    <p className="muted">
                      {[p.studentNumber, p.program ?? `شعبة ${p.division}`, `المستوى ${levelName(p.level)}`]
                        .filter(Boolean)
                        .join(" · ")}
                    </p>
                  </div>
                </div>
                {registration && (
                  <p className="muted">
                    {`العام الدراسي ${yearText(registration.semester.academicYear)} · ${termName(registration.semester.term)}`}
                  </p>
                )}
              </div>
              <Tabs
                label="ملف الطالب"
                items={TABS}
                value={key}
                onChange={(tab) => setParams(tab === "overview" ? {} : { tab })}
              />
            </section>
            <Tab key={p.studentId} profile={{ ...p, semester: registration?.semester ?? null }} />
          </>
        )}
      </Loaded>
    </Page>
  );
}

export default AdvisorStudent;
