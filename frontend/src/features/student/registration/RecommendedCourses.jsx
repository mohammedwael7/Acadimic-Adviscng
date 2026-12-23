import { ImprovementPlan } from "../../../shared/academic/followUp";
import SuggestedPlan from "../../../shared/academic/SuggestedPlan";
import { Actions, Alert, Button, Empty, ErrorAlert, Loaded, Page, Tiles } from "../../../shared/ui";
import { useApi } from "../../../shared/hooks/useApi";
import { useRegistration } from "./useRegistration";
import { activePlan, getImprovementPlans } from "../../../shared/services/followUp";
import { getSuggestedPlan } from "../../../shared/services/students";
import { semesterName } from "../../../shared/utils/format";

/** The system's plan is the only list of courses here. The advisor's plan shows only when there is one. */
function RecommendedCourses() {
  const suggested = useApi(getSuggestedPlan);
  const plans = useApi(getImprovementPlans);
  const registration = useRegistration();
  const { period, request, error } = registration;
  const canAdd = period?.state === "Open" && request?.status !== "Confirmed";

  return (
    <Page title="المقررات الموصى بها" subtitle={semesterName(suggested.data?.semester)}>
      <Loaded query={[suggested, plans, registration.query]}>
        {(set, all) => {
          const plan = activePlan(all);
          return (
            <>
              <Alert title="الخطة المقترحة ليست تسجيلًا">
                <p>
                  {canAdd
                    ? "يمكن إضافة مقرر واحد أو الخطة كاملة إلى تسجيل المقررات مباشرة، ويتم التأكيد من شاشة تسجيل المقررات."
                    : request?.status === "Confirmed"
                      ? "تم تأكيد تسجيلك. يمكن تعديله من شاشة تسجيل المقررات."
                      : "فترة التسجيل غير مفتوحة، والخطة للاطلاع فقط."}
                </p>
              </Alert>
              <Tiles
                items={[
                  { label: "ساعات الخطة المقترحة", value: set.totalCredits },
                  {
                    label: "المضاف لمسودة التسجيل",
                    value: registration.isDraft ? request.totalCredits : 0,
                    color: "var(--success)",
                  },
                  { label: "الحد الأدنى للعبء", value: period.minCredits, color: "var(--text-muted)" },
                  { label: "الحد الأقصى للعبء", value: period.maxCredits, color: "var(--accent)" },
                ]}
              />
              <ErrorAlert error={error} />
              {set.items.length ? (
                <SuggestedPlan
                  set={set}
                  chosen={canAdd ? registration.chosenIds : new Set()}
                  registration={registration}
                  canAdd={canAdd}
                  addAllText="إضافة الخطة المقترحة كاملة"
                />
              ) : (
                <Empty title="لا توجد خطة مقترحة حاليًا" text="تظهر هنا بعد نشر النتائج وقبل فترة التسجيل." />
              )}
              {plan && (
                <ImprovementPlan plan={plan} title="خطة التحسين من المرشد">
                  <Actions>
                    <Button arrow to="/advising/request">
                      طلب لقاء مع المرشد
                    </Button>
                    <Button variant="accent" arrow to="/risks">
                      عرض خطة التحسين
                    </Button>
                  </Actions>
                </ImprovementPlan>
              )}
              <Actions>
                <Button arrow to="/study-plan">
                  العودة إلى الخطة
                </Button>
                <Button
                  variant="accent"
                  arrow
                  to={period.type === "Summer" ? "/summer-registration" : "/course-registration"}
                >
                  الانتقال إلى التسجيل
                </Button>
              </Actions>
            </>
          );
        }}
      </Loaded>
    </Page>
  );
}

export default RecommendedCourses;
