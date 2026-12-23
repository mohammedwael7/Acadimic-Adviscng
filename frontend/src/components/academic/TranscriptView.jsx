import { FileText } from "lucide-react";
import { gpaText, levelName, outOfFive, termName, yearText } from "../../utils/format";
import { Alert, Badge, Card, Details, Empty, Table, Tiles } from "../ui";
import "./TranscriptView.css";

const one = (n) => Number(n).toFixed(1);

const COLUMNS = [
  { head: "م", cell: (_, i) => i + 1 },
  { head: "كود المقرر", cell: (c) => c.code },
  { head: "اسم المقرر", main: true, cell: (c) => c.name },
  { head: "عظمى", cell: (c) => c.maxMark },
  { head: "صغرى", cell: (c) => c.minMark },
  { head: "ساعات", cell: (c) => c.credits },
  { head: "نقاط", cell: (c) => one(c.points) },
  { head: "درجة", cell: (c) => c.mark },
  { head: "تقدير", cell: (c) => c.grade },
  {
    head: "ناجح",
    end: true,
    cell: (c) => <Badge type={c.isPassed ? "success" : "error"} text={c.isPassed ? "نعم" : "لا"} />,
  },
];

function Totals({ title, t }) {
  return (
    <div className="term-totals">
      <strong>{title}</strong>
      <span>
        <small>المجموع</small>
        <bdi>
          {t.marks} / {t.maxMarks}
        </bdi>
      </span>
      <span>
        <small>النسبة</small>
        <bdi>{t.percent.toFixed(2)}%</bdi>
      </span>
      <span>
        <small>التقدير</small>
        {t.grade}
      </span>
      <span>
        <small>النقاط</small>
        {one(t.points)}
      </span>
      <span>
        <small>الساعات المجتازة</small>
        {t.earnedCredits}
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
            { label: "ساعات المعدل", value: s.gpaCredits, color: "var(--success)" },
          ]}
        />
        <p>{`${s.qualityPoints} نقطة ÷ ${s.gpaCredits} ساعة محتسبة في المعدل = ${outOfFive(s.cgpa)}`}</p>
        <p className="muted">
          سلم الدرجات (مادة 20): ممتاز 3.5–5.0 · جيد جدًا 2.5–3.4 · جيد 1.5–2.4 · مقبول 1.0–1.4 · راسب 0
        </p>
      </Card>
      {terms.map((t) => (
        <Card
          key={`${t.academicYear}-${t.term}`}
          title={`العام الأكاديمي: ${yearText(t.academicYear)} · ${termName(t.term)}`}
        >
          <Details
            rows={[
              ["المستوى الدراسي", `المستوى ${levelName(t.level)}`],
              ["القسم / الشعبة", t.department],
            ]}
          />
          <div>
            <Totals title="تراكمي الفصل" t={t.cumulative} />
            <Totals title="نتيجة الفصل" t={t.semester} />
          </div>
          <Table
            label={`نتائج ${termName(t.term)} ${t.academicYear}`}
            rows={t.courses}
            columns={COLUMNS}
            rowKey={(c) => c.code}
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
