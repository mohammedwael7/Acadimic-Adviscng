import { useState } from "react";
import { ShieldCheck, TriangleAlert } from "lucide-react";
import { creditsText } from "../utils/format";
import { Alert, Button, Card, Pager, Progress, Table } from "../ui";
import {
  CODE,
  COURSE_WITH_REASON,
  CREDITS,
  KIND,
  PREREQUISITES,
  action,
  blocked,
  byCourse,
} from "./courseColumns";

const MARK = { Pass: "✓", Warning: "!", Fail: "✕" };

/** What the server found when it checked the draft. */
export function Validation({ validation: v }) {
  return (
    <Alert
      type={v.canConfirm ? "success" : "warning"}
      icon={v.canConfirm ? ShieldCheck : TriangleAlert}
      title={`نتيجة التحقق: ${v.canConfirm ? "يمكن تأكيد التسجيل" : "لا يمكن تأكيد التسجيل"}`}
    >
      <ul>
        {v.results.map((r) => (
          <li key={r.ruleCode + r.message}>
            {MARK[r.severity]} <span>{r.message}</span>
          </li>
        ))}
      </ul>
    </Alert>
  );
}

export function CreditLoad({ credits, max }) {
  return (
    <Progress
      label={`${creditsText(credits)} مختارة من حد أقصى ${creditsText(max)}`}
      percent={(credits / max) * 100}
      note=""
    />
  );
}

export function ChosenCourses({ registration: { chosen, removeCourse, busy } }) {
  return (
    <Card title="المقررات المختارة">
      <Table
        label="المقررات المختارة"
        rows={chosen}
        rowKey={byCourse}
        columns={[
          COURSE_WITH_REASON,
          CODE,
          CREDITS,
          PREREQUISITES,
          KIND,
          action((c) => (
            <Button small busy={busy} onClick={() => removeCourse(c.courseId)}>
              إزالة
            </Button>
          )),
        ]}
      />
    </Card>
  );
}

/** Other courses of this semester. A course the student may not take stays visible, with the reason. */
export function OtherCourses({
  title,
  courses,
  registration: { addCourse, busy, chosenIds, request, isDraft, period },
}) {
  const rows = courses.filter((c) => !chosenIds.has(c.courseId));
  if (!rows.length) return null;
  const left = period.maxCredits - (isDraft ? request.totalCredits : 0);
  const isFull = rows.every((c) => c.credits > left);
  return (
    <Card title={title}>
      <Table
        label={title}
        rows={rows}
        rowKey={byCourse}
        rowClass={blocked}
        columns={[
          COURSE_WITH_REASON,
          CODE,
          CREDITS,
          PREREQUISITES,
          action((c) => (
            <Button
              small
              variant="accent"
              busy={busy}
              disabled={!c.isEligible || c.credits > left}
              onClick={() => addCourse(c.courseId)}
            >
              {c.isEligible ? "إضافة" : "غير متاح"}
            </Button>
          )),
        ]}
      />
      {isFull && (
        <p className="muted">
          تم الوصول إلى الحد الأقصى {creditsText(period.maxCredits)}. لإضافة مقرر آخر، يلزم إزالة مقرر مختار
          أولًا.
        </p>
      )}
    </Card>
  );
}

const PAGE_SIZE = 5;

/**
 * The courses of this semester, five on a page. A chosen course stays in its place as added, and a course the student
 * may not take stays visible with the reason.
 */
export function CourseList({ courses, registration: { addCourse, busy, chosenIds, request, isDraft, period } }) {
  const [page, setPage] = useState(1);
  if (!courses.length) return null;
  const pages = Math.ceil(courses.length / PAGE_SIZE);
  const shown = courses.slice((page - 1) * PAGE_SIZE, page * PAGE_SIZE);
  const left = period.maxCredits - (isDraft ? request.totalCredits : 0);
  return (
    <Card title="المقررات الدراسية">
      <Table
        label="المقررات الدراسية"
        rows={shown}
        rowKey={byCourse}
        rowClass={blocked}
        columns={[
          COURSE_WITH_REASON,
          CODE,
          CREDITS,
          PREREQUISITES,
          action((c) =>
            chosenIds.has(c.courseId) ? (
              <Button small disabled>
                تمت الإضافة
              </Button>
            ) : (
              <Button
                small
                variant="accent"
                busy={busy}
                disabled={!c.isEligible || c.credits > left}
                aria-label={c.isEligible ? `إضافة ${c.name}` : undefined}
                onClick={() => addCourse(c.courseId)}
              >
                {c.isEligible ? "إضافة" : "غير متاح"}
              </Button>
            ),
          ),
        ]}
      />
      <Pager page={Math.min(page, pages)} pages={pages} onChange={setPage} label="صفحات المقررات" />
      {courses.some((c) => !chosenIds.has(c.courseId) && c.isEligible) &&
        courses.every((c) => chosenIds.has(c.courseId) || !c.isEligible || c.credits > left) && (
          <p className="muted">
            تم الوصول إلى الحد الأقصى {creditsText(period.maxCredits)}. لإضافة مقرر آخر، يلزم إزالة مقرر مختار
            أولًا.
          </p>
        )}
    </Card>
  );
}
