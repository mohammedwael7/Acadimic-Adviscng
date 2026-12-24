import { Badge, Card, Progress, Steps, Tiles } from "../../shared/ui";
import "../student/streaming/Streaming.css";

const Rows = ({ rows }) => (
  <ul className="rows">
    {rows.map(([title, note, badge, type]) => (
      <li key={title}>
        <div className="grow">
          <strong>{title}</strong>
          <small>{note}</small>
        </div>
        <Badge text={badge} type={type} />
      </li>
    ))}
  </ul>
);

const Action = ({ children }) => <span className="btn btn-accent">{children}</span>;

/** Small copies of the real screens, made of the same shared pieces, with demo data. */
const PREVIEWS = {
  profile: () => (
    <Card title="التقدم نحو التخرج" badge={{ text: "قيد التقدم", type: "info" }}>
      <p className="big-line">68 من 146 ساعة معتمدة</p>
      <Progress label="متطلبات الجامعة" note="8 / 8 ساعات" percent={100} />
      <Progress label="متطلبات الكلية" note="30 / 30 ساعة" percent={100} />
      <Progress label="متطلبات التخصص" note="30 / 108 ساعة" percent={(30 / 108) * 100} />
    </Card>
  ),
  "study-plan": () => (
    <Card title="الخطة الدراسية">
      <Rows
        rows={[
          ["أساسيات برمجة هيكلية", "ر261 · 3 ساعات", "مجتازة", "success"],
          ["برمجة شيئية", "ر262 · 3 ساعات", "مجتازة", "success"],
          ["برمجة ويب", "ر363 · 3 ساعات", "قيد الدراسة", "info"],
          ["مشروع برمجة ويب", "ر366 · 3 ساعات", "متبقية", "muted"],
        ]}
      />
    </Card>
  ),
  streaming: () => (
    <Card title="رغباتي بالترتيب" note="الرغبة رقم 1 هي الأعلى أولوية.">
      <ol className="choices">
        {["علوم الحاسب", "رياضيات / علوم حاسب", "رياضيات", "فيزياء / علوم حاسب"].map((name, i) => (
          <li key={name}>
            <i>{i + 1}</i>
            <strong>{name}</strong>
          </li>
        ))}
      </ol>
    </Card>
  ),
  recommended: () => (
    <Card title="الخطة المقترحة" note="مرتبة حسب الأولوية من خطتك الدراسية ونتائجك المنشورة.">
      <Rows
        rows={[
          ["النظرية الإحصائية", "لم يتم اجتيازه، وهو متطلب سابق", "إعادة", "warning"],
          ["تصميم وتحليل خوارزميات", "مقرر الفصل القادم في الخطة", "إجباري", "brand"],
          ["نظم تشغيل", "مقرر الفصل القادم في الخطة", "إجباري", "brand"],
        ]}
      />
      <Action>إضافة الخطة المقترحة كاملة</Action>
    </Card>
  ),
  registration: () => (
    <Card title="حالة التسجيل" badge={{ text: "التسجيل مفتوح", type: "success" }}>
      <p className="big-line">18 ساعة مختارة</p>
      <Steps
        steps={[
          { title: "اختيار المقررات", state: "done" },
          { title: "مراجعة التحقق", state: "current" },
          { title: "تأكيد التسجيل", state: "todo" },
        ]}
      />
      <Action>تأكيد التسجيل</Action>
    </Card>
  ),
  transcript: () => (
    <Card title="ملخص السجل الأكاديمي">
      <Tiles
        items={[
          { label: "المعدل التراكمي", value: "2.87", color: "var(--accent)" },
          { label: "الساعات المكتسبة", value: "68", color: "var(--success)" },
        ]}
      />
      <Rows
        rows={[
          ["نظم قواعد بيانات", "ر263 · 3 ساعات", "مجتازة", "success"],
          ["بناء الحاسب", "ر265 · 3 ساعات", "مجتازة", "success"],
          ["النظرية الإحصائية", "ر243 · 3 ساعات", "راسب", "error"],
        ]}
      />
    </Card>
  ),
  advising: () => (
    <Card title="طلب لقاء" badge={{ text: "بانتظار الرد", type: "warning" }}>
      <p className="big-line">مراجعة مقررات الفصل القادم</p>
      <Steps
        steps={[
          { title: "إرسال الطلب", state: "done" },
          { title: "تحديد الموعد", note: "يحدده المرشد", state: "current" },
          { title: "اللقاء", state: "todo" },
        ]}
      />
    </Card>
  ),
  risks: () => (
    <Card title="خطة التحسين من المرشد" badge={{ text: "نشطة", type: "success" }}>
      <Rows
        rows={[
          ["إعادة مقرر: النظرية الإحصائية", "متطلب سابق لنظرية الاحتمالات (1)", "إعادة", "warning"],
          ["تقديم متطلب: شبكات حاسب (2)", "متطلب سابق لنظم تشغيل متقدم", "متطلب سابق", "brand"],
          ["لقاء مع المرشد", "مناقشة نتائج منتصف الفصل", "اختياري", "info"],
        ]}
      />
    </Card>
  ),
  "advisor-home": () => (
    <Card title="تنبيهات ذات أولوية" note="الحالات التي تحتاج إلى إجراء قريب">
      <Rows
        rows={[
          ["إنذار أكاديمي نشط", "طالب بلا خطة تحسين", "إنذار أكاديمي", "error"],
          ["طلب لقاء جديد", "مراجعة مقررات الفصل القادم", "بانتظار الرد", "warning"],
          ["لقاء قادم", "متابعة خطة التحسين", "مجدول", "success"],
        ]}
      />
    </Card>
  ),
  "advisor-students": () => (
    <Card title="ملف الطالب" badge={{ text: "معرّض للتعثر", type: "error" }}>
      <Tiles
        items={[
          { label: "المستوى", value: "الثاني" },
          { label: "المقررات المتبقية", value: "24", color: "var(--accent)" },
        ]}
      />
      <Rows
        rows={[
          ["انخفاض المعدل التراكمي", "رُصد بعد إعلان النتائج", "مفتوح", "error"],
          ["متطلب سابق ناقص", "النظرية الإحصائية", "مفتوح", "error"],
        ]}
      />
    </Card>
  ),
  "advisor-plan": () => (
    <Card title="خطة تحسين جديدة">
      <Rows
        rows={[
          ["إعادة مقرر", "النظرية الإحصائية", "الفصل الأول", "muted"],
          ["تقديم متطلب سابق", "شبكات حاسب (2)", "الفصل الأول", "muted"],
          ["تعديل العبء", "عدد ساعات أقل هذا الفصل", "الفصل الأول", "muted"],
        ]}
      />
      <Action>حفظ الخطة</Action>
    </Card>
  ),
  "advisor-meetings": () => (
    <Card title="طلبات اللقاء">
      <Rows
        rows={[
          ["مراجعة مقررات الفصل القادم", "حضوري", "بانتظار الرد", "warning"],
          ["متابعة خطة التحسين", "عن بُعد", "مجدول", "success"],
          ["اختيار مقرر صيفي", "حضوري", "مكتمل", "muted"],
        ]}
      />
      <Action>تحديد الموعد</Action>
    </Card>
  ),
};

/** A picture of a screen: nothing in it can be pressed or read aloud, the text of the feature says it. */
function FeaturePreview({ id }) {
  const Preview = PREVIEWS[id];
  return (
    <div className="landing-preview" data-preview={id} aria-hidden="true" inert>
      <Preview />
      <small>بيانات تجريبية للعرض فقط</small>
    </div>
  );
}

export default FeaturePreview;
