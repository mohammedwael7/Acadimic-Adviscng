import { FileText } from "lucide-react";
import { gpaText, termName, yearText } from "../utils/format";
import { PLAN_STATUS } from "../utils/labels";
import { Alert, Badge, Card, Empty, Table, Tiles } from "../ui";
import { byCourse } from "./courseColumns";
import "./TranscriptView.css";

const shown = (value) => value ?? "—";

const COLUMNS = [
  { head: "م", cell: (_, i) => i + 1 },
  { head: "كود المقرر", cell: (c) => c.code },
  { head: "اسم المقرر", main: true, cell: (c) => `${c.name}${c.isExempted ? " · معادلة" : ""}` },
  { head: "ساعات", cell: (c) => c.credits },
  { head: "النسبة", cell: (c) => (c.percent == null ? "—" : <bdi>{c.percent}%</bdi>) },
  { head: "نقاط (من 5)", cell: (c) => gpaText(c.points) },
  { head: "تقدير", cell: (c) => shown(c.grade) },
  { head: "الحالة", end: true, cell: (c) => <Badge {...PLAN_STATUS[c.status]} /> },
];

/** The figures come from the server; a figure that is not published yet is a dash. */
function Totals({ t }) {
  return (
    <div className="term-totals">
      <strong>نتيجة الفصل</strong>
      <span>
        <small>معدل الفصل</small>
        {gpaText(t.gpa)}
      </span>
      <span>
        <small>المعدل التراكمي</small>
        {gpaText(t.cgpa)}
      </span>
      <span>
        <small>الساعات المجتازة</small>
        {`${t.earnedCredits} من ${t.registeredCredits}`}
      </span>
    </div>
  );
}

function TranscriptView({ transcript: { summary: s, terms } }) {
  if (!terms.length) {
    return <Empty icon={FileText} title="لا توجد نتائج منشورة بعد" text="تظهر نتائج كل فصل هنا بعد نشرها." />;
  }
  return (
    <>
      <Card title="ملخص السجل المعتمد">
        <Tiles
          items={[
            { label: "المعدل التراكمي", value: gpaText(s.cgpa), color: "var(--success)" },
            { label: "الساعات المكتسبة", value: s.earnedCredits, color: "var(--success)" },
          ]}
        />
        <p className="muted">
          سلم الدرجات (مادة 20): ممتاز 3.5–5.0 · جيد جدًا 2.5–3.4 · جيد 1.5–2.4 · مقبول 1.0–1.4 · راسب 0
        </p>
      </Card>
      {terms.map((t) => (
        <Card
          key={t.semesterId}
          title={`العام الأكاديمي: ${yearText(t.academicYear)} · ${termName(t.term)}`}
          badge={t.isPublished ? undefined : { text: "النتائج لم تُنشر بعد", type: "warning" }}
        >
          {t.isPublished && <Totals t={t} />}
          <Table
            label={`نتائج ${termName(t.term)} ${t.academicYear}`}
            rows={t.courses}
            columns={COLUMNS}
            rowKey={byCourse}
          />
        </Card>
      ))}
      <Alert title="كيف تُحتسب النتائج؟">
        <p>المقرر الراسب يظل ظاهرًا ويدخل في حساب المعدل بصفر نقاط، دون ساعات مكتسبة.</p>
        <p>عند تكرار الرسوب في مقرر، يُحتسب الرسوب مرة واحدة فقط في المعدل التراكمي (مادة 20).</p>
        <p>لا تُحتسب مقررات الفصل الحالي قبل اعتماد نتائجها.</p>
      </Alert>
    </>
  );
}

export default TranscriptView;
