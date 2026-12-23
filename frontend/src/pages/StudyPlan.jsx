import StudyPlanView from "../components/academic/StudyPlanView";
import { Loaded, Page } from "../components/ui";
import { useApi } from "../hooks/useApi";
import { getStudyPlan } from "../services/students";

function StudyPlan() {
  const query = useApi(getStudyPlan);
  return (
    <Page title="الخطة الدراسية" subtitle="رحلتك الدراسية موزعة حسب المستوى والفصل">
      <Loaded query={query}>{(plan) => <StudyPlanView plan={plan} />}</Loaded>
    </Page>
  );
}

export default StudyPlan;
