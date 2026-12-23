import { creditsText, levelName, termName } from "../../utils/format";
import { PLAN_STATUS } from "../../utils/labels";
import { Badge, Card, Table } from "../ui";
import { CODE, CREDITS, PLAN_STATE_COLUMN, PREREQUISITES } from "./courseColumns";

const COLUMNS = [
  {
    head: "اسم المقرر",
    main: true,
    cell: (c) => `${c.name}${c.isRetake ? " · إعادة" : c.isElective && c.code ? " · اختياري" : ""}`,
  },
  CODE,
  CREDITS,
  PREREQUISITES,
  PLAN_STATE_COLUMN,
];

function StudyPlanView({ plan }) {
  const title = plan.programName
    ? `خطة برنامج ${plan.programName} · ${plan.totalCredits} ساعة`
    : `خطة شعبة ${plan.divisionName}`;
  return (
    <>
      <Card title={title}>
        <p className="muted">146 ساعة: 8 متطلبات جامعة، و30 متطلبات كلية، و108 متطلبات تخصص (مادة 9).</p>
        <div className="badges">
          {["Passed", "InProgress", "Remaining", "Planned"].map((s) => (
            <Badge key={s} {...PLAN_STATUS[s]} />
          ))}
        </div>
        <p className="muted">
          هذه خريطة متطلبات وليست سجل درجات. اجتياز المتطلبات السابقة شرط لإتاحة المقررات.
        </p>
      </Card>
      {plan.terms.map((t) => (
        <Card
          key={`${t.level}-${t.term}`}
          className={t.isCurrent ? "card-current" : ""}
          title={`المستوى ${levelName(t.level)} · ${termName(t.term)} · ${creditsText(t.credits)}`}
        >
          <Table
            label={`المستوى ${levelName(t.level)} ${termName(t.term)}`}
            rows={t.courses}
            columns={COLUMNS}
            rowClass={(c) => (c.status === "Failed" ? "row-blocked" : undefined)}
            rowKey={(c, i) => c.code ?? i}
          />
        </Card>
      ))}
    </>
  );
}

export default StudyPlanView;
