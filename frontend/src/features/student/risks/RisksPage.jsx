import { ClipboardList } from "lucide-react";
import { ImprovementPlan, Risks, WarningAlert, Warnings } from "../../../shared/academic/followUp";
import { Actions, Alert, Button, Empty, Loaded, Page, Tiles } from "../../../shared/ui";
import { useStudent } from "../StudentContext";
import { useApi } from "../../../shared/hooks/useApi";
import { activePlan, getImprovementPlans, getRisks, getWarnings } from "../../../shared/services/followUp";
import { getCurrentPeriod } from "../registration/registrationService";
import { creditsText, gpaText } from "../../../shared/utils/format";

function RisksPage() {
  const profile = useStudent();
  const risks = useApi(getRisks);
  const warnings = useApi(getWarnings);
  const plans = useApi(getImprovementPlans);
  const period = useApi(getCurrentPeriod);
  return (
    <Page title="المخاطر وخطة التحسين" subtitle="ما رصده النظام من نتائجك، وخطة المرشد إن وُجدت">
      <Loaded query={[profile, risks, warnings, plans, period]}>
        {(me, found, issued, all, { maxCredits }) => {
          const open = found.filter((r) => r.status !== "Resolved");
          const active = issued.filter((w) => w.status === "Active");
          const plan = activePlan(all);
          return (
            <>
              {active.length ? (
                <WarningAlert warnings={issued} />
              ) : (
                <Alert type="success" title="لا توجد إنذارات أكاديمية نشطة">
                  {!open.length && <p>لم يرصد النظام أي مخاطر في آخر مراجعة لنتائجك المنشورة.</p>}
                </Alert>
              )}
              <Tiles
                items={[
                  { label: "المعدل التراكمي", value: gpaText(me.cgpa), color: "var(--accent)" },
                  { label: "الإنذارات النشطة", value: active.length, color: "var(--warning)" },
                  { label: "المخاطر المفتوحة", value: open.length, color: "var(--error)" },
                  { label: "العبء المسموح", value: creditsText(maxCredits) },
                ]}
              />
              {open.length > 0 && <Risks risks={open} />}
              {plan ? (
                <ImprovementPlan plan={plan}>
                  <Actions>
                    <Button arrow to="/advising/request">
                      طلب لقاء مع المرشد
                    </Button>
                    <Button variant="accent" arrow to="/recommended-courses">
                      عرض المقررات الموصى بها
                    </Button>
                  </Actions>
                </ImprovementPlan>
              ) : (
                <Empty
                  icon={ClipboardList}
                  title="لا توجد خطة تحسين حاليًا"
                  text="يضع المرشد خطة التحسين إذا رأى أنك تحتاج إليها، وتظهر هنا وفي المقررات الموصى بها."
                />
              )}
              <Warnings warnings={issued} />
            </>
          );
        }}
      </Loaded>
    </Page>
  );
}

export default RisksPage;
