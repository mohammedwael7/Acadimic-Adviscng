import {
  CODE,
  COURSE_WITH_REASON,
  CREDITS,
  KIND,
  PREREQUISITES,
  byCourse,
  status,
} from "../../../shared/academic/courseColumns";
import {
  ChosenCourses,
  CreditLoad,
  OtherCourses,
  Validation,
} from "../../../shared/academic/RegistrationDraft";
import { Actions, Alert, Button, Card, Details, ErrorAlert, Loaded, Page, Table } from "../../../shared/ui";
import { useApi } from "../../../shared/hooks/useApi";
import { useRegistration } from "./useRegistration";
import { getEligibleCourses, getSuggestedPlan } from "../../../shared/services/students";
import { creditsText, dateText, semesterName } from "../../../shared/utils/format";

function Unavailable() {
  return (
    <>
      <Alert title="التسجيل الصيفي غير متاح حاليًا">
        <p>
          تظهر هنا المقررات المطروحة صيفًا التي لم يتم اجتيازها أو تؤخر التخرج، عند فتح فترة التسجيل الصيفي.
        </p>
      </Alert>
      <Card title="شروط التسجيل الصيفي">
        <Details
          rows={[
            ["المقررات", "مطروحة في الفصل الصيفي، ومتطلباتها السابقة مستوفاة"],
            ["المستوى", "ليست من مستوى أعلى من المستوى المقيد به"],
            ["الساعات", "6 ساعات معتمدة بحد أقصى (مادة 6)"],
            ["الفترة", "فترة التسجيل الصيفي مفتوحة"],
          ]}
        />
        <Actions>
          <Button arrow to="/study-plan">
            عرض الخطة الدراسية
          </Button>
        </Actions>
      </Card>
    </>
  );
}

function Confirmed({ request }) {
  return (
    <>
      <Alert type="success" title="تم تأكيد التسجيل الصيفي">
        <p>
          عدد المقررات {request.items.length} بإجمالي {creditsText(request.totalCredits)}، ووصلك إشعار
          بالتأكيد.
        </p>
      </Alert>
      <Card title="المقررات المسجلة">
        <Table
          label="المقررات المسجلة"
          rows={request.items}
          rowKey={byCourse}
          columns={[COURSE_WITH_REASON, CODE, CREDITS, PREREQUISITES, KIND, status("مسجل", "success")]}
        />
      </Card>
      <Card title="ماذا بعد؟">
        <Details
          rows={[
            ["المعدل التراكمي", "تدخل النتيجة في المعدل بعد إغلاق الفصل الصيفي"],
            ["عند الاجتياز", "تُحسب درجة النجاح، ويُحتسب الرسوب مرة واحدة فقط (مادة 20)"],
          ]}
        />
        <Actions>
          <Button arrow to="/transcript">
            عرض السجل الأكاديمي
          </Button>
          <Button variant="accent" arrow to="/dashboard">
            العودة إلى الرئيسية
          </Button>
        </Actions>
      </Card>
    </>
  );
}

function Draft({ registration, set, courses }) {
  const { period, request, isDraft, chosen, chosenIds, busy, error, addPlan, confirm, cancel } = registration;
  const summerCourses = [
    ...set.items,
    ...courses.filter((c) => !set.items.some((s) => s.courseId === c.courseId)),
  ];
  return (
    <>
      <Card title="حالة التسجيل الصيفي" badge={isDraft ? { text: "مسودة" } : { text: "لم يبدأ التسجيل" }}>
        <CreditLoad credits={isDraft ? request.totalCredits : 0} max={period.maxCredits} />
        <p className="muted">
          فترة التسجيل: {dateText(period.opensAt)} – {dateText(period.closesAt)} · لا يوجد حد أدنى للساعات
        </p>
      </Card>
      {set.items.length > 0 && (
        <Card title="الخطة المقترحة" note={set.items.map((c) => `${c.name} ${c.code}`).join(" · ")}>
          <Button
            variant="accent"
            busy={busy}
            disabled={set.items.every((c) => chosenIds.has(c.courseId))}
            onClick={() => addPlan(set.recommendationSetId)}
          >
            إضافة الخطة كاملة
          </Button>
        </Card>
      )}
      <ErrorAlert error={error} />
      {chosen.length > 0 && <ChosenCourses registration={registration} />}
      <OtherCourses title="المقررات المطروحة صيفًا" courses={summerCourses} registration={registration} />
      {chosen.length > 0 && <Validation validation={request.validation} />}
      <Actions>
        {isDraft && (
          <Button busy={busy} onClick={cancel}>
            إلغاء المسودة
          </Button>
        )}
        <Button
          variant="accent"
          arrow
          busy={busy}
          disabled={!isDraft || !request.validation.canConfirm}
          onClick={confirm}
        >
          تأكيد التسجيل الصيفي
        </Button>
      </Actions>
      <p className="muted">
        كل مقرر صيفي يُسجَّل كمحاولة جديدة، والمحاولة السابقة تظل ظاهرة في السجل الأكاديمي.
      </p>
    </>
  );
}

/** The same requests as the normal registration, during a Summer period. */
function SummerRegistration() {
  const registration = useRegistration();
  const suggested = useApi(getSuggestedPlan);
  const eligible = useApi(getEligibleCourses);
  const { period, request } = registration;
  const isSummer = period?.type === "Summer";
  return (
    <Page title="التسجيل الصيفي" subtitle={isSummer && semesterName(period.semester)}>
      <Loaded query={[registration.query, suggested, eligible]}>
        {(_, set, courses) => {
          if (isSummer && request?.status === "Confirmed") return <Confirmed request={request} />;
          if (!isSummer || period.state !== "Open") return <Unavailable />;
          return <Draft registration={registration} set={set} courses={courses} />;
        }}
      </Loaded>
    </Page>
  );
}

export default SummerRegistration;
