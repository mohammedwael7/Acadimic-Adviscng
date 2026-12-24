import { useState } from "react";
import { ClipboardList } from "lucide-react";
import { useAction } from "../../../shared/hooks/useAction";
import { useApi } from "../../../shared/hooks/useApi";
import {
  activePlan,
  closePlan,
  getImprovementPlans,
  getRisks,
  getWarnings,
  updatePlanOutcome,
} from "../../../shared/services/followUp";
import { dateText } from "../../../shared/utils/format";
import { PLAN_STATE } from "../../../shared/utils/labels";
import { ImprovementPlan, Risks, WarningAlert, Warnings } from "../../../shared/academic/followUp";
import {
  Actions,
  Badge,
  Button,
  Card,
  Empty,
  ErrorAlert,
  Field,
  Loaded,
  Modal,
  Table,
} from "../../../shared/ui";
import MeetingDialog from "../meetings/MeetingDialog";
import PlanForm from "./PlanForm";

function CloseDialog({ plan, onClose, onDone }) {
  const [note, setNote] = useState("");
  const { run, busy, error } = useAction();
  const close = async (status) => {
    const closed = await run(() => closePlan(plan, status, note.trim() || null));
    if (closed) onDone(closed);
  };
  return (
    <Modal
      title="إغلاق خطة التحسين"
      text="اختر نتيجة الخطة. تبقى الخطة محفوظة في سجل الطالب."
      onClose={onClose}
      actions={
        <>
          <Button variant="accent" busy={busy} onClick={() => close("Completed")}>
            اكتملت الخطة
          </Button>
          <Button busy={busy} onClick={() => close("Cancelled")}>
            إلغاء الخطة
          </Button>
          <Button onClick={onClose}>رجوع</Button>
        </>
      }
    >
      <ErrorAlert error={error} />
      <Field label="ملاحظة النتيجة" as="textarea" value={note} onChange={(e) => setNote(e.target.value)} />
    </Modal>
  );
}

/** Corrects the result or the note of a plan that is already closed. */
function OutcomeDialog({ plan, onClose, onDone }) {
  const [status, setStatus] = useState(plan.status);
  const [note, setNote] = useState(plan.outcomeNote ?? "");
  const { run, busy, error } = useAction();
  const save = async () => {
    const saved = await run(() => updatePlanOutcome(plan, status, note.trim() || null));
    if (saved) onDone(saved);
  };
  return (
    <Modal
      title="تعديل خطة سابقة"
      text={plan.goals}
      onClose={onClose}
      onSubmit={save}
      actions={
        <>
          <Button type="submit" variant="accent" busy={busy}>
            حفظ التعديل
          </Button>
          <Button onClick={onClose}>إلغاء</Button>
        </>
      }
    >
      <ErrorAlert error={error} />
      <Field label="نتيجة الخطة" as="select" value={status} onChange={(e) => setStatus(e.target.value)}>
        <option value="Completed">اكتملت</option>
        <option value="Cancelled">أُلغيت</option>
      </Field>
      <Field label="ملاحظة النتيجة" as="textarea" value={note} onChange={(e) => setNote(e.target.value)} />
    </Modal>
  );
}

const OLD_PLANS = [
  {
    head: "الهدف",
    main: true,
    cell: (p) => (
      <>
        {p.goals}
        {p.outcomeNote && <small>{p.outcomeNote}</small>}
      </>
    ),
  },
  { head: "الفترة", cell: (p) => `${dateText(p.startDate)} – ${dateText(p.targetDate)}` },
  { head: "الحالة", cell: (p) => <Badge {...PLAN_STATE[p.status]} /> },
];

function ImprovementTab({ profile }) {
  const id = profile.studentId;
  const risks = useApi(() => getRisks(id), id);
  const warnings = useApi(() => getWarnings(id), id);
  const plans = useApi(() => getImprovementPlans(id), id);
  const [mode, setMode] = useState(null); // write, close or meet
  const [editing, setEditing] = useState(null); // a closed plan

  const done = (changed) => {
    setMode(null);
    plans.setData({
      ...plans.data,
      items: [changed, ...plans.data.items.filter((p) => p.planId !== changed.planId)],
    });
  };

  return (
    <Loaded query={[risks, warnings, plans]}>
      {(found, issued, all) => {
        const open = found.filter((r) => r.status !== "Resolved");
        const warning = issued.find((w) => w.status === "Active");
        const plan = activePlan(all);
        const old = all.items.filter((p) => p !== plan);
        // The server accepts a plan only for a recorded risk or warning.
        const cause = warning
          ? { warningId: warning.warningId }
          : open.length
            ? { riskId: open[0].riskId }
            : null;
        const suggestions = all.suggestions ?? [];
        const semesters = [
          ...new Map(
            [
              profile.semester,
              ...suggestions.map((s) => s.targetSemester),
              ...(plan?.items ?? []).map((i) => i.targetSemester),
            ]
              .filter(Boolean)
              .map((s) => [s.semesterId, s]),
          ).values(),
        ];

        return (
          <>
            <WarningAlert warnings={issued} />
            {mode === "write" ? (
              <PlanForm
                studentId={id}
                plan={plan}
                cause={cause}
                suggestions={suggestions}
                semesters={semesters}
                onCancel={() => setMode(null)}
                onSaved={done}
                onStale={plans.reload}
              />
            ) : plan ? (
              <ImprovementPlan plan={plan}>
                <Actions>
                  <Button onClick={() => setMode("close")}>إغلاق الخطة</Button>
                  <Button arrow onClick={() => setMode("meet")}>
                    جدولة لقاء
                  </Button>
                  <Button variant="accent" arrow onClick={() => setMode("write")}>
                    تعديل الخطة
                  </Button>
                </Actions>
              </ImprovementPlan>
            ) : cause ? (
              <Empty
                icon={ClipboardList}
                title="لا توجد خطة تحسين لهذا الطالب"
                text="تُضاف الخطة إذا رأيت أن الطالب يحتاج إليها. لا تظهر للطالب إلا بعد حفظها."
              >
                <Button variant="accent" arrow onClick={() => setMode("write")}>
                  إنشاء خطة تحسين
                </Button>
              </Empty>
            ) : (
              <Empty
                icon={ClipboardList}
                title="لا يحتاج الطالب إلى خطة تحسين حاليًا"
                text="تُنشأ الخطة عند وجود خطر أو إنذار أكاديمي مسجل."
              />
            )}
            {open.length > 0 && <Risks risks={open} />}
            <Warnings warnings={issued} />
            {old.length > 0 && (
              <Card title="الخطط السابقة">
                <Table
                  label="الخطط السابقة"
                  rows={old}
                  rowKey={(p) => p.planId}
                  columns={[
                    ...OLD_PLANS,
                    {
                      head: "",
                      end: true,
                      cell: (p) => (
                        <Button small onClick={() => setEditing(p)}>
                          تعديل
                        </Button>
                      ),
                    },
                  ]}
                />
              </Card>
            )}
            {mode === "close" && <CloseDialog plan={plan} onClose={() => setMode(null)} onDone={done} />}
            {mode === "meet" && <MeetingDialog student={profile} onClose={() => setMode(null)} />}
            {editing && (
              <OutcomeDialog
                plan={editing}
                onClose={() => setEditing(null)}
                onDone={(changed) => {
                  setEditing(null);
                  done(changed);
                }}
              />
            )}
          </>
        );
      }}
    </Loaded>
  );
}

export default ImprovementTab;
