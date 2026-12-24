import { CalendarDays, ChevronLeft, FileText, Info, TriangleAlert, Users } from "lucide-react";
import { Link, useSearchParams } from "react-router-dom";
import StreamingNoticeDialog from "./StreamingNoticeDialog";
import { LEVEL, NUMBER, PROGRAM, STUDENT, STUDENT_COLUMNS } from "../students/studentColumns";
import { Badge, Button, Card, Empty, Loaded, Page, Table } from "../../../shared/ui";
import { useAuth } from "../../auth/AuthContext";
import { useApi } from "../../../shared/hooks/useApi";
import { getAdvisorDashboard } from "../advisorService";
import { dateText, dateTimeText, semesterName, yearText } from "../../../shared/utils/format";
import { MEETING_STATUS, REQUEST_STATUS } from "../../../shared/utils/labels";
import "./AdvisorDashboard.css";

const STATS = [
  { key: "students", label: "إجمالي الطلاب المسندين", note: "حسب الإسناد الإرشادي الحالي", icon: Users },
  { key: "newRegistrations", label: "التسجيلات الجديدة", note: "خلال الأيام السبعة الماضية", icon: FileText },
  { key: "atRisk", label: "معرضون للتعثر", note: "يحتاجون للمتابعة", icon: TriangleAlert, tone: "stat-risk" },
  {
    key: "upcomingMeetings",
    label: "المواعيد القادمة",
    note: "خلال الأيام السبعة القادمة",
    icon: CalendarDays,
  },
];

const ALERT_LINK = {
  Warning: (a) => `/advisor/students/${a.studentId}?tab=improvement`,
  Streaming: (a) => `/advisor/dashboard?streaming=${a.studentId}`,
  Meeting: (a) => `/advisor/meetings/${a.meetingId}`,
};
const REGISTRATION_COLUMNS = [
  STUDENT,
  NUMBER,
  PROGRAM,
  LEVEL,
  { head: "آخر تحديث", cell: (r) => dateText(r.updatedAt) },
  { head: "حالة التسجيل", cell: (r) => <Badge {...REQUEST_STATUS[r.status]} /> },
  {
    head: "الإجراء",
    end: true,
    cell: (r) => (
      <Button small arrow to={`/advisor/students/${r.studentId}?tab=registration`}>
        عرض التسجيل
      </Button>
    ),
  },
];
const byStudent = (s) => s.studentId;

function Alerts({ alerts }) {
  return (
    <Card title="تنبيهات ذات أولوية" note="الحالات التي تحتاج إلى إجراء قريب">
      {!alerts.length && <p className="muted">لا توجد حالات تحتاج إلى إجراء.</p>}
      <ul className="alerts">
        {alerts.map((a) => (
          <li key={`${a.type}-${a.studentId ?? a.meetingId}`}>
            <Link to={ALERT_LINK[a.type](a)} className={a.type === "Meeting" ? "alert-info" : "alert-error"}>
              <Info size={20} />
              <span>
                <strong>{a.title}</strong>
                <small>{a.text}</small>
              </span>
              <b>
                عرض <ChevronLeft size={14} />
              </b>
            </Link>
          </li>
        ))}
      </ul>
    </Card>
  );
}

function AdvisorDashboard() {
  const { user } = useAuth();
  const [params, setParams] = useSearchParams();
  const query = useApi(getAdvisorDashboard);
  const streaming = params.get("streaming");
  return (
    <Page title="لوحة التحكم" subtitle="تابع تسجيلات الطلاب المسندين إليك ولقاءات الإرشاد لهذا الفصل.">
      <Loaded query={query}>
        {({ semester, stats, upcomingMeetings, alerts, followUp, recentRegistrations }) => (
          <>
            <section className="hello">
              <div>
                <small>لوحة الإرشاد · {semesterName(semester)}</small>
                <h2>{`أهلًا، ${user.fullName}`}</h2>
              </div>
              <span>جامعة الزقازيق · {yearText(semester.academicYear)}</span>
            </section>
            <dl className="stats">
              {STATS.map(({ key, label, note, icon: Icon, tone = "" }) => (
                <div key={key} className={`card ${tone}`}>
                  <span className="tile-icon">
                    <Icon size={20} />
                  </span>
                  <dt>
                    {label}
                    <small>{note}</small>
                  </dt>
                  <dd>{stats[key]}</dd>
                </div>
              ))}
            </dl>
            <div className="split">
              <Card title="اللقاءات القادمة" note="مواعيد المتابعة الإرشادية" to="/advisor/meetings">
                {!upcomingMeetings.length && <Empty icon={CalendarDays} title="لا توجد لقاءات قادمة" />}
                <ul className="rows">
                  {upcomingMeetings.map((m) => (
                    <li key={m.meetingId}>
                      <div className="grow">
                        <Link className="text-link" to={`/advisor/meetings/${m.meetingId}`}>
                          {m.studentName}
                        </Link>
                        <small className="sub">{dateTimeText(m.scheduledAt)}</small>
                      </div>
                      <Badge {...MEETING_STATUS[m.status]} />
                    </li>
                  ))}
                </ul>
              </Card>
              <Alerts alerts={alerts} />
            </div>
            <Card title="طلاب يحتاجون إلى متابعة" to="/advisor/students?isAtRisk=true">
              {followUp.length ? (
                <Table
                  label="طلاب يحتاجون إلى متابعة"
                  rows={followUp}
                  columns={STUDENT_COLUMNS}
                  rowKey={byStudent}
                />
              ) : (
                <p className="muted">لا يوجد طلاب معرضون للتعثر.</p>
              )}
            </Card>
            <Card title="آخر نشاط لتسجيل المواد">
              <Table
                label="آخر نشاط لتسجيل المواد"
                rows={recentRegistrations}
                columns={REGISTRATION_COLUMNS}
                rowKey={byStudent}
              />
            </Card>
          </>
        )}
      </Loaded>
      {streaming && (
        <StreamingNoticeDialog
          studentId={streaming}
          onClose={() => setParams({}, { replace: true })}
          onSent={query.reload}
        />
      )}
    </Page>
  );
}

export default AdvisorDashboard;
