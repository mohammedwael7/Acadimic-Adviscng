import {
  CalendarDays,
  CalendarPlus,
  ChevronLeft,
  ClipboardCheck,
  ClipboardList,
  FileText,
  PenLine,
} from "lucide-react";
import { Link } from "react-router-dom";
import { CODE, CREDITS, byCourse } from "../../../shared/academic/courseColumns";
import {
  Actions,
  Badge,
  Button,
  Card,
  Details,
  Empty,
  Loaded,
  Page,
  Progress,
  Steps,
  Table,
  Tiles,
} from "../../../shared/ui";
import { useApi } from "../../../shared/hooks/useApi";
import { getDashboard } from "../../../shared/services/students";
import {
  creditsText,
  dateText,
  dateTimeText,
  gpaText,
  levelName,
  outOfFive,
  semesterName,
} from "../../../shared/utils/format";
import { standingBadge } from "../../../shared/utils/labels";
import "./Dashboard.css";

const QUICK = [
  { label: "تسجيل المقررات", to: "/course-registration", icon: PenLine },
  { label: "الخطة الدراسية", to: "/study-plan", icon: ClipboardList },
  { label: "السجل الأكاديمي", to: "/transcript", icon: FileText },
  { label: "طلب اجتماع", to: "/advising/request", icon: CalendarPlus },
];

function NextStep({ registration: r }) {
  const started = r?.state === "Draft";
  if (!started && r?.state !== "NotStarted") return null;
  const to = r.type === "Summer" ? "/summer-registration" : "/course-registration";
  return (
    <section className="next-step">
      <span className="next-step-icon">
        <ClipboardCheck size={26} />
      </span>
      <div>
        <small>مطلوب منك الآن</small>
        <h2>
          {started ? "أكمل تسجيل مقررات الفصل الجديد" : `التسجيل في ${semesterName(r.semester)} متاح الآن`}
        </h2>
        <p>
          {started
            ? `فترة التسجيل مفتوحة حتى ${dateText(r.closesAt)}. راجع اختياراتك وأكّد التسجيل.`
            : "ابدأ باختيار المقررات المناسبة لخطتك الدراسية."}
        </p>
      </div>
      <Button variant="accent" arrow to={to}>
        {started ? "استكمال التسجيل" : "ابدأ تسجيل المقررات"}
      </Button>
    </section>
  );
}

function RegistrationCard({ registration: r }) {
  const isDraft = r.state === "Draft";
  const isRegistered = !isDraft && r.courses.length > 0;
  return (
    <Card title="تسجيل المقررات" to="/course-registration">
      <Badge {...(r.isOpen ? { text: "التسجيل مفتوح", type: "success" } : { text: "التسجيل مغلق" })} />
      <p className="big-line">
        {isRegistered
          ? `تم التسجيل · ${creditsText(r.credits)}`
          : isDraft
            ? `مسودة التسجيل · ${r.credits} من ${r.maxCredits} ساعة مسموحة`
            : r.isOpen
              ? "لم تبدأ التسجيل بعد"
              : "لا توجد مقررات مسجلة"}
      </p>
      <Steps
        steps={[
          { title: "اختيار المقررات", state: isRegistered ? "done" : isDraft ? "current" : "todo" },
          { title: "تأكيد التسجيل", state: isRegistered ? "done" : "todo" },
        ]}
      />
    </Card>
  );
}

const COURSE_STATE = {
  head: "الحالة",
  end: true,
  cell: (c) => (
    <Badge
      {...(c.isRegistered ? { text: "قيد الدراسة", type: "info" } : { text: "مختارة", type: "success" })}
    />
  ),
};

function SemesterCourses({ registration: r }) {
  const isDraft = r.state === "Draft";
  return (
    <Card title={isDraft ? "المقررات المختارة للفصل الحالي" : "مقررات الفصل الحالي"} to="/courses">
      {r.courses.length ? (
        <Table
          label="المقررات"
          rows={r.courses}
          rowKey={byCourse}
          columns={[{ head: "اسم المقرر", main: true, cell: (c) => c.name }, CODE, CREDITS, COURSE_STATE]}
        />
      ) : (
        <Empty icon={CalendarDays} title="لم تسجل أي مقررات بعد" text="تظهر المقررات هنا بعد اختيارها." />
      )}
    </Card>
  );
}

function Home({ data: d }) {
  const { registration: r, progress, nextMeeting: meeting, lastSemester: last } = d;
  const standing = standingBadge(d.standing);
  return (
    <>
      <div>
        <h2 className="welcome">أهلًا {d.fullName.split(" ")[0]}، مسيرتك الأكاديمية بين يديك</h2>
        <p className="muted">
          {[
            `المستوى ${levelName(d.level)}`,
            d.programName ?? `شعبة ${d.divisionName}`,
            semesterName(r?.semester),
          ]
            .filter(Boolean)
            .join(" · ")}
        </p>
      </div>
      <NextStep registration={r} />
      <Tiles
        items={[
          { label: "المعدل التراكمي", value: gpaText(d.cgpa), color: "var(--accent)" },
          { label: "الساعات المكتسبة", value: progress.totalEarned, color: "var(--success)" },
          { label: "التقدم نحو التخرج", value: `${Math.round(progress.percent)}%` },
          {
            label: "الحالة الأكاديمية",
            value: standing.text,
            color: standing.type === "muted" ? "var(--text-muted)" : `var(--${standing.type})`,
          },
        ]}
      />
      <div className="split">
        <Card title="متطلبات التخرج" to="/academic-profile">
          <p className="big-line">
            {progress.totalEarned} من {progress.totalRequired} ساعة معتمدة
          </p>
          {progress.categories.map((c) => (
            <Progress
              key={c.code}
              label={`${c.name} · ${c.earned} / ${c.required} ساعة`}
              percent={(c.earned / c.required) * 100}
            />
          ))}
        </Card>
        {r && <RegistrationCard registration={r} />}
      </div>
      <Card title="نظرة على الخطة الدراسية" to="/study-plan">
        <Tiles
          items={[
            { label: "مكتسبة", value: progress.totalEarned, color: "var(--success)" },
            {
              label: "المتبقي للتخرج",
              value: progress.totalRequired - progress.totalEarned,
              color: "var(--text-muted)",
            },
            ...(r
              ? [{ label: r.state === "Draft" ? "في المسودة" : "مسجلة هذا الفصل", value: r.credits }]
              : []),
          ]}
        />
        <p className="muted">الخطة توضح توزيع المقررات؛ السجل الأكاديمي يعرض النتائج المعتمدة فقط.</p>
      </Card>
      {r && <SemesterCourses registration={r} />}
      {meeting && (
        <Card title="اجتماعك الإرشادي القادم" to="/advising">
          <Details
            rows={[
              ["المرشد الأكاديمي", meeting.advisorName],
              ["الموعد", dateTimeText(meeting.scheduledAt)],
              ["المكان", meeting.location],
              ["ملاحظة المرشد", meeting.advisorNote],
            ]}
          />
          <Actions>
            <Button arrow to="/advising">
              إدارة الاجتماعات
            </Button>
          </Actions>
        </Card>
      )}
      {last && (
        <Card title="ملخص السجل الأكاديمي" to="/transcript">
          <Details
            rows={[
              ["آخر فصل مكتمل", semesterName(last)],
              ["معدل الفصل", outOfFive(last.gpa)],
              ["الساعات المكتسبة في الفصل", creditsText(last.earnedCredits)],
            ]}
          />
        </Card>
      )}
      <Card title="إجراءات سريعة">
        <div className="quick">
          {QUICK.map(({ label, to, icon: Icon }) => (
            <Link key={to} to={to}>
              <span className="tile-icon">
                <Icon size={18} />
              </span>
              <span>{label}</span>
              <ChevronLeft size={14} />
            </Link>
          ))}
        </div>
      </Card>
    </>
  );
}

function Dashboard() {
  const query = useApi(getDashboard);
  return (
    <Page title="الرئيسية" subtitle="نظرة شاملة على مسيرتك الأكاديمية">
      <Loaded query={query}>{(data) => <Home data={data} />}</Loaded>
    </Page>
  );
}

export default Dashboard;
