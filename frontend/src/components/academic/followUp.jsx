import { CalendarDays, Gauge, PenLine, TriangleAlert, Users } from "lucide-react";
import { dateText, gpaText, semesterName } from "../../utils/format";
import {
  PLAN_STATE,
  RISK_SEVERITY,
  RISK_STATUS,
  RISK_TYPE,
  WARNING_STATUS,
  planItemTitle,
  warningNumber,
} from "../../utils/labels";
import { Alert, Badge, Card, Details, Table } from "../ui";
import "./followUp.css";

const ICON = {
  RepeatCourse: PenLine,
  PrioritizePrereq: CalendarDays,
  SummerCourse: CalendarDays,
  AdjustLoad: Gauge,
  OptionalMeeting: Users,
};

/** The items of an improvement plan. `action(item)` adds a control at the end of the row. */
export function PlanItems({ items, action }) {
  return (
    <ul className="rows">
      {items.map((item) => {
        const Icon = ICON[item.actionType] ?? PenLine;
        return (
          <li key={item.itemId}>
            <span className="tile-icon">
              <Icon size={20} />
            </span>
            <div className="grow">
              <strong>{planItemTitle(item)}</strong>
              <small>{item.reasonText}</small>
            </div>
            <small className="plan-term">{semesterName(item.targetSemester)}</small>
            {action?.(item)}
          </li>
        );
      })}
    </ul>
  );
}

export function ImprovementPlan({ plan, title = "خطة التحسين", children }) {
  return (
    <Card title={title} badge={PLAN_STATE[plan.status]}>
      <Details
        rows={[
          ["الهدف", plan.goals],
          ["الفترة", `${dateText(plan.startDate)} – ${dateText(plan.targetDate)}`],
          ["مبرر المرشد", plan.rationale],
          ["ملاحظة النتيجة", plan.outcomeNote],
        ]}
      />
      <PlanItems items={plan.items} />
      {children}
    </Card>
  );
}

export function WarningAlert({ warnings }) {
  const active = warnings.find((w) => w.status === "Active");
  if (!active) return null;
  return (
    <Alert
      type="warning"
      title={`إنذار أكاديمي ${active.number === 1 ? "أول" : active.number === 2 ? "ثانٍ" : `رقم ${active.number}`}`}
    >
      <p>
        المعدل التراكمي {gpaText(active.cgpaAtWarning)} عند إغلاق {semesterName(active.semester)}، وهو أقل من
        1.00 (مادة 22).
      </p>
    </Alert>
  );
}

export function Risks({ risks }) {
  return (
    <Card title="المخاطر المرصودة" note="يرصدها النظام تلقائيًا من النتائج المنشورة والخطة الدراسية.">
      {risks.length === 0 && <p className="muted">لا توجد مخاطر مفتوحة.</p>}
      {risks.map((r) => (
        <article className={`risk risk-${r.severity}`} key={r.riskId}>
          <div className="card-head">
            <h3>
              <TriangleAlert size={20} /> {RISK_TYPE[r.type] ?? r.type}
            </h3>
            <div className="badges">
              <Badge {...RISK_SEVERITY[r.severity]} />
              <Badge {...RISK_STATUS[r.status]} />
            </div>
          </div>
          <p>{r.description}</p>
          <Details
            rows={[
              ["القياس", r.measure],
              ["الخطوة المقترحة", r.suggestedAction],
            ]}
          />
        </article>
      ))}
    </Card>
  );
}

export function Warnings({ warnings }) {
  if (!warnings.length) return null;
  return (
    <Card title="سجل الإنذارات">
      <Table
        label="سجل الإنذارات"
        rows={warnings}
        rowKey={(w) => w.warningId}
        columns={[
          { head: "الفصل الدراسي", main: true, cell: (w) => semesterName(w.semester) },
          { head: "الإنذار", cell: (w) => warningNumber(w.number) },
          { head: "المعدل وقت الإنذار", cell: (w) => gpaText(w.cgpaAtWarning) },
          { head: "الحالة", end: true, cell: (w) => <Badge {...WARNING_STATUS[w.status]} /> },
        ]}
      />
      <p className="muted">
        إذا تكرر المعدل المتدني يصدر الإنذار الثاني ويصبح الطالب مراقبًا أكاديميًا، وإذا استمر بعد ذلك يُفصل
        من الكلية (مادة 22).
      </p>
    </Card>
  );
}
