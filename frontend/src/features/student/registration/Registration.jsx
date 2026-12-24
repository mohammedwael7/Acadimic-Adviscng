import { useRef } from "react";
import { CalendarDays, CircleCheck, Lock } from "lucide-react";
import { CODE, CREDITS, PREREQUISITES, byCourse, status } from "../../../shared/academic/courseColumns";
import { ChosenCourses, CourseList, CreditLoad, Validation } from "../../../shared/academic/RegistrationDraft";
import {
  Actions,
  Alert,
  Button,
  Card,
  Details,
  Empty,
  ErrorAlert,
  Loaded,
  Page,
  Steps,
  Table,
} from "../../../shared/ui";
import { useApi } from "../../../shared/hooks/useApi";
import { useRegistration } from "./useRegistration";
import { getEligibleCourses } from "../../../shared/services/students";
import { creditsText, dateText, semesterName } from "../../../shared/utils/format";

const NAME = { head: "اسم المقرر", main: true, cell: (c) => c.name };

function Registered({ registration: { request, period, startEditing, busy } }) {
  const canEdit = Boolean(period.editableUntil);
  return (
    <>
      <Card title="تم تسجيل المقررات بنجاح" badge={{ text: "تم التسجيل", type: "success" }}>
        <p className="muted">
          <CircleCheck size={16} /> تم تأكيد تسجيلك في {semesterName(period.semester)}.
        </p>
        <Details
          rows={[
            ["الساعات المسجلة", creditsText(request.totalCredits)],
            ["عدد المقررات", request.items.length],
            ["تاريخ التسجيل", dateText(request.confirmedAt)],
          ]}
        />
        {canEdit && (
          <>
            <p className="muted">فترة التعديل مفتوحة حتى {dateText(period.editableUntil)}.</p>
            <Actions>
              <Button variant="accent" arrow busy={busy} onClick={startEditing}>
                تعديل التسجيل
              </Button>
            </Actions>
          </>
        )}
      </Card>
      <Card title="المقررات المسجلة">
        <Table
          label="المقررات المسجلة"
          rows={request.items}
          rowKey={byCourse}
          columns={[NAME, CODE, CREDITS, PREREQUISITES, status("مسجل", "success")]}
        />
      </Card>
    </>
  );
}

function Closed({ period }) {
  const isSummer = period.type === "Summer";
  return (
    <>
      <Card
        title={isSummer ? "التسجيل المفتوح الآن هو الصيفي" : "انتهت فترة تسجيل المقررات"}
        badge={{ text: "التسجيل مغلق" }}
      >
        <p>
          {isSummer
            ? "يمكن التسجيل من شاشة التسجيل الصيفي."
            : `لا يمكن تسجيل أو تعديل المقررات في ${semesterName(period.semester)} الآن.`}
        </p>
        {isSummer ? (
          <Actions>
            <Button variant="accent" arrow to="/summer-registration">
              الانتقال إلى التسجيل الصيفي
            </Button>
          </Actions>
        ) : (
          <Details
            rows={[
              ["بداية الفترة", dateText(period.opensAt)],
              ["نهاية الفترة", dateText(period.closesAt)],
            ]}
          />
        )}
      </Card>
      {!isSummer && (
        <Alert icon={Lock} title="التسجيل غير متاح حاليًا">
          <p>إذا كنت بحاجة إلى تسجيل المقررات، يرجى التواصل مع المرشد الأكاديمي أو إدارة شؤون الطلاب.</p>
          <Button variant="accent" arrow to="/advising">
            التواصل مع المرشد الأكاديمي
          </Button>
        </Alert>
      )}
    </>
  );
}

function Draft({ registration, courses }) {
  const { period, request, isDraft, isEditing, chosen, busy, error, confirm, cancel } = registration;
  const list = useRef(null);
  const credits = isDraft ? request.totalCredits : 0;
  const canConfirm = isDraft && request.validation.canConfirm;

  return (
    <>
      <Card
        title={isEditing ? "تعديل التسجيل" : "حالة التسجيل"}
        badge={
          isEditing
            ? { text: "وضع التعديل", type: "info" }
            : isDraft
              ? { text: "مسودة" }
              : { text: "لم يبدأ التسجيل" }
        }
      >
        <CreditLoad credits={credits} max={period.maxCredits} />
        <p className="muted">
          فترة التسجيل: {dateText(period.opensAt)} – {dateText(period.closesAt)} · الحد الأدنى{" "}
          {creditsText(period.minCredits)} · الحد الأقصى {creditsText(period.maxCredits)}
        </p>
        <Steps
          steps={[
            { title: "اختيار المقررات", state: canConfirm ? "done" : "current" },
            { title: "مراجعة التحقق", state: canConfirm ? "done" : "todo" },
            { title: "تأكيد التسجيل", state: canConfirm ? "current" : "todo" },
          ]}
        />
      </Card>
      {chosen.length ? (
        <ChosenCourses registration={registration} />
      ) : (
        <Empty icon={CalendarDays} title="لم تختر أي مقررات بعد" text="اختر مقرراتك من قائمة المقررات الدراسية.">
          <Button arrow onClick={() => list.current.scrollIntoView({ behavior: "smooth" })}>
            استعرض المقررات
          </Button>
        </Empty>
      )}
      <ErrorAlert error={error} />
      {chosen.length > 0 && <Validation validation={request.validation} />}
      <div ref={list} className="page">
        <CourseList courses={courses} registration={registration} />
      </div>
      <Actions>
        {isEditing ? (
          <Button busy={busy} onClick={cancel}>
            إلغاء التعديلات
          </Button>
        ) : (
          <Button arrow to="/study-plan">
            العودة إلى الخطة
          </Button>
        )}
        <Button variant="accent" arrow busy={busy} disabled={!canConfirm} onClick={confirm}>
          {isEditing ? "تأكيد التعديلات" : "تأكيد التسجيل"}
        </Button>
      </Actions>
      <p className="muted">تبقى اختياراتك مسودة قابلة للتعديل حتى تؤكد التسجيل.</p>
    </>
  );
}

function Registration() {
  const registration = useRegistration();
  const eligible = useApi(getEligibleCourses);
  const { period, request } = registration;
  return (
    <Page title="تسجيل المقررات" subtitle={period && semesterName(period.semester)}>
      <Loaded query={[registration.query, eligible]}>
        {(_, courses) => {
          if (period.type === "Summer") return <Closed period={period} />;
          if (request?.status === "Confirmed")
            return (
              <>
                <ErrorAlert error={registration.error} />
                <Registered registration={registration} />
              </>
            );
          // An edit goes on after the main period, for as long as the server keeps it open.
          if (period.state !== "Open" && !registration.isEditing) return <Closed period={period} />;
          return <Draft registration={registration} courses={courses} />;
        }}
      </Loaded>
    </Page>
  );
}

export default Registration;
