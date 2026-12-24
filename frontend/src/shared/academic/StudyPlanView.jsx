import { ClipboardList } from "lucide-react";
import { creditsText, levelName, termName } from "../utils/format";
import { PLAN_STATUS } from "../utils/labels";
import { Badge, Card, Empty, Table } from "../ui";
import { CODE, CREDITS, PLAN_STATE_COLUMN, PREREQUISITES, byCourse } from "./courseColumns";

const COLUMNS = [
  {
    head: "اسم المقرر",
    main: true,
    cell: (c) => `${c.name}${c.isElective ? " · اختياري" : ""}`,
  },
  CODE,
  CREDITS,
  PREREQUISITES,
  PLAN_STATE_COLUMN,
];

const termTitle = (t) =>
  t.level ? `المستوى ${levelName(t.level)} · ${termName(t.term)}` : "مقررات تُدرس في أي مستوى";
const choiceText = ({ name, credits, courses }) =>
  `${name}: اختر ${courses === 1 ? "مقررًا واحدًا" : courses === 2 ? "مقررين" : courses ? `${courses} مقررات` : "من المقررات الاختيارية"} (${creditsText(credits)})`;

function StudyPlanView({ plan }) {
  if (!plan.terms.length)
    return (
      <Empty icon={ClipboardList} title="لا توجد خطة دراسية بعد" text="تظهر الخطة هنا بعد تحديدها لك." />
    );
  const title = plan.programName
    ? `خطة برنامج ${plan.programName} · ${plan.totalCredits} ساعة`
    : `خطة شعبة ${plan.divisionName}`;
  return (
    <>
      <Card title={title}>
        <p className="muted">146 ساعة: 8 متطلبات جامعة، و30 متطلبات كلية، و108 متطلبات تخصص (مادة 9).</p>
        <div className="badges">
          {["Passed", "InProgress", "Remaining", "Failed"].map((s) => (
            <Badge key={s} {...PLAN_STATUS[s]} />
          ))}
        </div>
        <p className="muted">
          هذه خريطة متطلبات وليست سجل درجات. اجتياز المتطلبات السابقة شرط لإتاحة المقررات.
        </p>
      </Card>
      {plan.terms.map((t) => (
        <Card key={`${t.level}-${t.term}`} title={`${termTitle(t)} · ${creditsText(t.credits)}`}>
          <Table
            label={termTitle(t)}
            rows={t.courses}
            columns={COLUMNS}
            rowClass={(c) => (c.status === "Failed" ? "row-blocked" : undefined)}
            rowKey={byCourse}
          />
          {t.choices.map((c) => (
            <p key={c.name} className="muted">
              {choiceText(c)}
            </p>
          ))}
        </Card>
      ))}
    </>
  );
}

export default StudyPlanView;
