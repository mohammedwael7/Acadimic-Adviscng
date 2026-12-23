import { User } from "lucide-react";
import { Link, useParams, useSearchParams } from "react-router-dom";
import StudyPlanView from "../components/academic/StudyPlanView";
import TranscriptView from "../components/academic/TranscriptView";
import { CODE, CREDITS, byCourse, status } from "../components/academic/courseColumns";
import ImprovementTab from "../components/advisor/ImprovementTab";
import RegistrationTab from "../components/advisor/RegistrationTab";
import { Badge, Card, Details, Loaded, Page, Table, Tabs, Tiles } from "../components/ui";
import { useApi } from "../hooks/useApi";
import { getEnrollments, getProfile, getStudyPlan, getTranscript } from "../services/students";
import { levelName, outOfFive, semesterName } from "../utils/format";
import { STANDING } from "../utils/labels";

function Overview({ profile: p }) {
  const enrolled = useApi(() => getEnrollments(p.studentId), p.studentId);
  return (
    <Loaded query={enrolled}>
      {({ items, totalCredits }) => (
        <>
          <Card title="الملخص الأكاديمي" badge={STANDING[p.standing]}>
            <Tiles
              items={[
                { label: "المعدل التراكمي", value: outOfFive(p.cgpa), color: "var(--accent)" },
                {
                  label: "الساعات المكتسبة",
                  value: `${p.earnedCredits} من ${p.totalCredits}`,
                  color: "var(--success)",
                },
                { label: "الساعات المسجلة", value: totalCredits },
              ]}
            />
          </Card>
          <Card title="المعلومات الشخصية والأكاديمية">
            <Details
              rows={[
                ["اسم الطالب", p.fullName],
                ["البريد الجامعي", p.universityEmail],
                ["القسم", p.department],
                ["البرنامج", p.program ?? `شعبة ${p.division}`],
                ["المستوى الدراسي", levelName(p.level)],
                ["الفصل الحالي", semesterName(p.semester)],
              ]}
            />
          </Card>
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
                  status("قيد الدراسة", "info"),
                ]}
              />
            </Card>
          )}
        </>
      )}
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
  { key: "overview", text: "نظرة عامة", Tab: Overview },
  { key: "transcript", text: "السجل الأكاديمي", Tab: Transcript },
  { key: "plan", text: "الخطة الدراسية", Tab: StudyPlan },
  { key: "registration", text: "تسجيل المقررات", Tab: RegistrationTab },
  { key: "improvement", text: "خطة التحسين", Tab: ImprovementTab },
];

function AdvisorStudent() {
  const { id } = useParams();
  const [params, setParams] = useSearchParams();
  const query = useApi(() => getProfile(id), id);
  const { key, text, Tab } = TABS.find((t) => t.key === params.get("tab")) ?? TABS[0];
  return (
    <Page
      title={text}
      subtitle={
        <>
          <Link className="text-link" to="/advisor/students">
            الطلاب
          </Link>
          {query.data && ` › ${query.data.fullName}`}
        </>
      }
    >
      <Loaded query={query}>
        {(p) => (
          <>
            <section className="card" aria-label="الطالب">
              <div className="card-head">
                <div className="person">
                  <span className="tile-icon">
                    <User size={24} />
                  </span>
                  <div>
                    <h2>{p.fullName}</h2>
                    <p className="muted">
                      {[p.program ?? `شعبة ${p.division}`, `المستوى ${levelName(p.level)}`].join(" · ")}
                    </p>
                  </div>
                </div>
                <Badge type="info" text={semesterName(p.semester)} />
              </div>
              <Tabs
                label="ملف الطالب"
                items={TABS}
                value={key}
                onChange={(tab) => setParams(tab === "overview" ? {} : { tab })}
              />
            </section>
            <Tab key={p.studentId} profile={p} />
          </>
        )}
      </Loaded>
    </Page>
  );
}

export default AdvisorStudent;
