import { useState } from "react";
import { ChevronDown, ChevronUp, ShieldCheck } from "lucide-react";
import { CODE, CREDITS, byCourse, status } from "../../../shared/academic/courseColumns";
import {
  Actions,
  Alert,
  Badge,
  Button,
  Card,
  Details,
  ErrorAlert,
  Loaded,
  Page,
  Progress,
  Steps,
  Table,
  Tiles,
} from "../../../shared/ui";
import { useAction } from "../../../shared/hooks/useAction";
import { useApi } from "../../../shared/hooks/useApi";
import { getMyStreaming, saveChoices } from "./streamingService";
import { creditsText, gpaText, yearText } from "../../../shared/utils/format";
import "./Streaming.css";

const OUTCOME = {
  Assigned: { text: "تم التوزيع", type: "success" },
  NotAssigned: { text: "لم يتم التوزيع" },
};

const Numbers = ({ data: d }) => (
  <Tiles
    items={[
      { label: "الشعبة", value: d.divisionName },
      { label: "مقررات تم اجتيازها", value: d.passedCourses, color: "var(--success)" },
      { label: "ساعات تم اجتيازها", value: d.passedCredits, color: "var(--success)" },
      { label: "المعدل التراكمي", value: gpaText(d.cgpa), color: "var(--accent)" },
    ]}
  />
);

function Result({ data: d }) {
  const got = d.choices.find((c) => c.outcome === "Assigned");
  return (
    <>
      {got ? (
        <Alert type="success" title={`تم توزيعك على برنامج ${got.name}`}>
          <p>الرغبة رقم {got.rank} · تم إسناد الخطة الدراسية للبرنامج إلى حسابك.</p>
          <Button arrow to="/study-plan">
            عرض الخطة الدراسية
          </Button>
        </Alert>
      ) : (
        <Alert type="warning" title="لم يتم توزيعك على برنامج">
          <p>راجع مجلس الكلية أو شئون الطلبة.</p>
          <Button arrow to="/settings?section=notifications">
            عرض الإشعارات
          </Button>
        </Alert>
      )}
      <Card title="رغباتك المسجلة">
        <ol className="choices">
          {d.choices.map((c) => (
            <li key={c.programId}>
              <i>{c.rank}</i>
              <strong>{c.name}</strong>
              <Badge {...OUTCOME[c.outcome]} />
            </li>
          ))}
        </ol>
        <p className="muted">تم قفل الرغبات بعد صدور القرار. تعديل المسار لاحقًا يخضع لشروط مادة 16.</p>
      </Card>
    </>
  );
}

function NotEligible({ data: d }) {
  return (
    <>
      <Alert type="warning" title="شرط التشعيب غير مستوفى حتى الآن">
        <p>
          تم اجتياز {d.passedCourses} مقررات ({creditsText(d.passedCredits)}). المطلوب {d.requiredCourses}{" "}
          مقررات أو {creditsText(d.requiredCredits)} على الأقل من مقررات المستوى الأول.
        </p>
      </Alert>
      <Numbers data={d} />
      <Card title="التقدم نحو شرط التشعيب">
        <Progress
          label={`${d.passedCredits} من ${d.requiredCredits} ساعة معتمدة`}
          percent={(d.passedCredits / d.requiredCredits) * 100}
        />
        <p className="muted">متطلبات الجامعة لا تُحتسب ضمن هذه المقررات (مادة 11).</p>
      </Card>
      {d.remainingCourses.length > 0 && (
        <Card title="مقررات لم يتم اجتيازها">
          <Table
            label="مقررات لم يتم اجتيازها"
            rows={d.remainingCourses}
            rowKey={byCourse}
            columns={[
              { head: "اسم المقرر", main: true, cell: (c) => c.name },
              CODE,
              CREDITS,
              status("لم يتم اجتيازه", "warning"),
            ]}
          />
          <Actions>
            <Button arrow to="/summer-registration">
              عرض التسجيل الصيفي
            </Button>
          </Actions>
        </Card>
      )}
    </>
  );
}

function Choices({ data: d, onSaved }) {
  const saved = d.choices.map((c) => c.programId);
  const [ids, setIds] = useState(saved);
  const [dragged, setDragged] = useState(null);
  const [isSaved, setIsSaved] = useState(false);
  const { run, busy, error } = useAction();
  const name = (id) => d.programs.find((p) => p.programId === id).name;
  const isFull = ids.length >= d.maxChoices;
  const isChanged = ids.join() !== saved.join();

  const change = (next) => {
    setIds(next);
    setIsSaved(false);
  };
  const move = (from, to) => {
    const next = [...ids];
    next.splice(to, 0, ...next.splice(from, 1));
    change(next);
  };
  const save = async () => {
    const answer = await run(() => saveChoices(ids));
    if (!answer) return;
    onSaved(answer);
    setIsSaved(true);
  };

  return (
    <>
      <Alert type="success" icon={ShieldCheck} title="شرط التشعيب مستوفى">
        <p>
          تم اجتياز {d.passedCourses} مقررات ({creditsText(d.passedCredits)}) من المستوى الأول بدون متطلبات
          الجامعة. المطلوب {d.requiredCourses} مقررات أو {creditsText(d.requiredCredits)} على الأقل.
        </p>
      </Alert>
      <Numbers data={d} />
      <div className="split">
        <Card title="رغباتي بالترتيب" badge={{ text: `${ids.length} من ${d.maxChoices}` }}>
          <p className="muted">
            يمكن اختيار {d.maxChoices} رغبات بحد أقصى. الرغبة رقم 1 هي الأعلى أولوية، ويمكن السحب لتغيير
            الترتيب.
          </p>
          {ids.length === 0 && <p className="choices-empty">أضف رغبة من البرامج المتاحة</p>}
          <ol className="choices">
            {ids.map((id, i) => (
              <li
                key={id}
                draggable
                className={dragged === i ? "is-dragged" : ""}
                onDragStart={() => setDragged(i)}
                onDragEnd={() => setDragged(null)}
                onDragOver={(e) => e.preventDefault()}
                onDrop={() => dragged !== null && move(dragged, i)}
              >
                <i>{i + 1}</i>
                <strong>{name(id)}</strong>
                <button
                  type="button"
                  aria-label={`تقديم ${name(id)}`}
                  disabled={i === 0}
                  onClick={() => move(i, i - 1)}
                >
                  <ChevronUp size={18} />
                </button>
                <button
                  type="button"
                  aria-label={`تأخير ${name(id)}`}
                  disabled={i === ids.length - 1}
                  onClick={() => move(i, i + 1)}
                >
                  <ChevronDown size={18} />
                </button>
                <button
                  type="button"
                  className="text-link"
                  aria-label={`إزالة ${name(id)}`}
                  onClick={() => change(ids.filter((x) => x !== id))}
                >
                  إزالة
                </button>
              </li>
            ))}
          </ol>
        </Card>
        <Card
          title={`البرامج المتاحة لشعبة ${d.divisionName}`}
          note="البرامج المفعّلة في الكلية لهذه الشعبة فقط."
        >
          {isFull && (
            <p className="note-box">
              تم اختيار {d.maxChoices} رغبات، وهو الحد الأقصى. لإضافة برنامج آخر، يلزم إزالة رغبة مختارة
              أولًا.
            </p>
          )}
          <ul className="choices">
            {d.programs
              .filter((p) => !ids.includes(p.programId))
              .map((p) => (
                <li key={p.programId}>
                  <strong>{p.name}</strong>
                  <Button
                    small
                    disabled={isFull}
                    aria-label={`إضافة ${p.name}`}
                    onClick={() => change([...ids, p.programId])}
                  >
                    إضافة
                  </Button>
                </li>
              ))}
          </ul>
        </Card>
      </div>
      <Card title="كيف يتم التشعيب؟ (مادة 11)">
        <Steps
          steps={[
            { title: "1. الرغبة", note: "ترتيب الرغبات المسجلة", state: "current" },
            { title: "2. المعدل التراكمي", note: "المفاضلة بين الطلاب", state: "todo" },
            { title: "3. القدرة الاستيعابية", note: "للأقسام العلمية", state: "todo" },
          ]}
        />
        <p className="muted">
          يتم التشعيب بعد انتهاء الفصل الصيفي. إذا اكتملت سعة برنامج، ينتقل النظام إلى الرغبة التالية.
        </p>
      </Card>
      <ErrorAlert error={error} />
      {isSaved && <Alert type="success" title="تم حفظ الرغبات" />}
      <Actions>
        <Button disabled={!isChanged} busy={busy} onClick={() => change(saved)}>
          تراجع عن التغييرات
        </Button>
        <Button variant="accent" arrow disabled={!isChanged} busy={busy} onClick={save}>
          حفظ الرغبات
        </Button>
      </Actions>
      <p className="muted">يمكن تعديل الترتيب حتى صدور قرار التشعيب.</p>
    </>
  );
}

function Closed({ data: d }) {
  return (
    <Card title="رغباتك المسجلة" badge={{ text: "مغلقة" }}>
      <Details rows={d.choices.map((c) => [`الرغبة ${c.rank}`, c.name])} />
      <p className="muted">انتهت فترة تعديل الرغبات، والنتيجة لم تصدر بعد.</p>
    </Card>
  );
}

const VIEW = { Open: Choices, NotEligible, Decided: Result, Closed };

function Streaming() {
  const query = useApi(getMyStreaming);
  return (
    <Page
      title="رغبات التشعيب"
      subtitle={query.data && `شعبة ${query.data.divisionName} · تشعيب ${yearText(query.data.academicYear)}`}
    >
      <Loaded query={query}>
        {(data) => {
          const View = VIEW[data.state] ?? Closed;
          return <View data={data} onSaved={query.setData} />;
        }}
      </Loaded>
    </Page>
  );
}

export default Streaming;
