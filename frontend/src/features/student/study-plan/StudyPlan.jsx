import StudyPlanView from "../../../shared/academic/StudyPlanView";
import { Loaded, Page } from "../../../shared/ui";
import { useApi } from "../../../shared/hooks/useApi";
import { getStudyPlan } from "../../../shared/services/students";

function StudyPlan() {
  const query = useApi(getStudyPlan);
  return (
    <Page title="الخطة الدراسية" subtitle="رحلتك الدراسية موزعة حسب المستوى والفصل">
      <Loaded query={query}>{(plan) => <StudyPlanView plan={plan} />}</Loaded>
    </Page>
  );
}

export default StudyPlan;
