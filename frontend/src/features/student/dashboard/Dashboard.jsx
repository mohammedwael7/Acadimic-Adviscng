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
import { CODE, CREDITS, byCourse, status } from "../../../shared/academic/courseColumns";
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
import { CATEGORY_NAME, STANDING } from "../../../shared/utils/labels";
import "./Dashboard.css";

const QUICK = [
  { label: "تسجيل المقررات", to: "/course-registration", icon: PenLine },
  { label: "الخطة الدراسية", to: "/study-plan", icon: ClipboardList },
  { label: "السجل الأكاديمي", to: "/transcript", icon: FileText },
  { label: "طلب اجتماع", to: "/advising/request", icon: CalendarPlus },
];

function NextStep({ registration: r }) {
  if (r.state !== "Open" || r.request?.status === "Confirmed") return null;
  const started = Boolean(r.request);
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
  const credits = r.selected.reduce((sum, c) => sum + c.credits, 0);
  const isConfirmed = r.request?.status === "Confirmed";
  const isDraft = r.request?.status === "Draft";
  return (
    <Card title="تسجيل المقررات" to="/course-registration">
      <Badge
        {...(r.state === "Open" ? { text: "التسجيل مفتوح", type: "success" } : { text: "التسجيل مغلق" })}
      />
      <p className="big-line">
        {isConfirmed
          ? `تم التسجيل · ${creditsText(credits)}`
          : isDraft
            ? `مسودة التسجيل · ${credits} من ${r.maxCredits} ساعة مسموحة`
            : "لم تبدأ التسجيل بعد"}
      </p>
      <Steps
        steps={[
          { title: "اختيار المقررات", state: isConfirmed ? "done" : isDraft ? "current" : "todo" },
          { title: "تأكيد التسجيل", state: isConfirmed ? "done" : "todo" },
        ]}
      />
    </Card>
  );
}

function Home({ data: d }) {
  const { registration: r, progress, plan, nextMeeting: meeting, lastSemester: last } = d;
  const isConfirmed = r.request?.status === "Confirmed";
  return (
    <>
      <div>
        <h2 className="welcome">أهلًا {d.fullName.split(" ")[0]}، مسيرتك الأكاديمية بين يديك</h2>
        <p className="muted">
          {[
            `المستوى ${levelName(d.level)}`,
            d.programName ?? `شعبة ${d.divisionName}`,
            semesterName(r.semester),
          ].join(" · ")}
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
            value: STANDING[d.standing].text,
            color: `var(--${STANDING[d.standing].type})`,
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
              label={`${CATEGORY_NAME[c.code]} · ${c.earned} / ${c.required} ساعة`}
              percent={(c.earned / c.required) * 100}
            />
          ))}
          <Progress
            label={`بحث ومقال (ضمن التخصص) · ${progress.research.earned} / ${progress.research.required} ساعة`}
            percent={(progress.research.earned / progress.research.required) * 100}
          />
        </Card>
        <RegistrationCard registration={r} />
      </div>
      <Card title="نظرة على الخطة الدراسية" to="/study-plan">
        <Tiles
          items={[
            { label: "مكتسبة", value: plan.earned, color: "var(--success)" },
            { label: "قيد الدراسة", value: plan.inProgress },
            { label: "متبقية دون تسجيل", value: plan.remaining, color: "var(--text-muted)" },
            { label: "مخطط لها", value: plan.planned, color: "var(--accent)" },
          ]}
        />
        <p className="muted">الخطة توضح توزيع المقررات؛ السجل الأكاديمي يعرض النتائج المعتمدة فقط.</p>
      </Card>
      <Card title={isConfirmed ? "مقررات الفصل الحالي" : "المقررات المختارة للفصل الحالي"} to="/courses">
        {r.selected.length ? (
          <Table
            label="المقررات"
            rows={r.selected}
            rowKey={byCourse}
            columns={[
              { head: "اسم المقرر", main: true, cell: (c) => c.name },
              CODE,
              CREDITS,
              isConfirmed ? status("قيد الدراسة", "info") : status("مختارة", "success"),
            ]}
          />
        ) : (
          <Empty icon={CalendarDays} title="لم تسجل أي مقررات بعد" text="تظهر المقررات هنا بعد اختيارها." />
        )}
      </Card>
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
              ["معدل الفصل", outOfFive(last.semester.gpa)],
              ["الساعات المكتسبة في الفصل", creditsText(last.semester.earnedCredits)],
              ["ساعات المعدل", creditsText(d.gpaCredits)],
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
