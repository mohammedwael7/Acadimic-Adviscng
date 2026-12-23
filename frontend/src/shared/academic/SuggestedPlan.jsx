import { Badge, Button, Card, Table } from "../ui";
import { CODE, COURSE_WITH_REASON, CREDITS, KIND, PREREQUISITES, action, byCourse } from "./courseColumns";

/** The system's suggested plan, with one button for each course and one for all. Without `canAdd` it is only shown. */
function SuggestedPlan({ set, chosen, registration, addAllText, canAdd = true }) {
  const { addCourse, addPlan, busy, period } = registration;
  const allAdded = set.items.every((c) => chosen.has(c.courseId));
  return (
    <Card title="الخطة المقترحة" note="مرتبة حسب الأولوية من خطتك الدراسية ونتائجك المنشورة.">
      <Table
        label="الخطة المقترحة"
        rows={set.items}
        rowKey={byCourse}
        columns={[
          { head: "#", cell: (c) => c.priority },
          COURSE_WITH_REASON,
          CODE,
          CREDITS,
          PREREQUISITES,
          KIND,
          action((c) =>
            !canAdd ? (
              <Badge text="مقترح" />
            ) : chosen.has(c.courseId) ? (
              <Badge type="success" text="مضاف للمسودة" />
            ) : (
              <Button small busy={busy} onClick={() => addCourse(c.courseId)}>
                أضف للتسجيل
              </Button>
            ),
          ),
        ]}
      />
      {canAdd && (
        <>
          <p className="muted">
            يضيف كل المقررات إلى تسجيل المقررات بضغطة واحدة، بعد التحقق من المتطلبات السابقة والحد الأقصى{" "}
            {period.maxCredits} ساعة.
          </p>
          <Button
            variant="accent"
            busy={busy}
            disabled={allAdded}
            onClick={() => addPlan(set.recommendationSetId)}
          >
            {allAdded ? "تمت إضافة الخطة كاملة" : addAllText}
          </Button>
        </>
      )}
    </Card>
  );
}

export default SuggestedPlan;
