import { useState } from "react";
import { User } from "lucide-react";
import {
  Actions,
  Button,
  Card,
  Details,
  ErrorAlert,
  Field,
  Loaded,
  Page,
  Progress,
  Tiles,
} from "../../../shared/ui";
import { useStudent } from "../StudentContext";
import { useAction } from "../../../shared/hooks/useAction";
import { useApi } from "../../../shared/hooks/useApi";
import { getProgress, updateContact } from "../../../shared/services/students";
import { creditsText, gpaText, levelName, outOfFive, termName } from "../../../shared/utils/format";
import { CATEGORY_NAME, STANDING } from "../../../shared/utils/labels";

function PersonalData({ profile: p, onSaved }) {
  const [form, setForm] = useState(null); // null when not editing
  const [emailError, setEmailError] = useState();
  const { run, busy, error, clearError } = useAction();

  const stop = () => {
    setForm(null);
    setEmailError();
    clearError();
  };
  const save = async (e) => {
    e.preventDefault();
    if (form.alternateEmail && !/^\S+@\S+\.\S+$/.test(form.alternateEmail))
      return setEmailError("أدخل بريدًا إلكترونيًا صحيحًا");
    const saved = await run(async () => {
      await updateContact(form);
      return true;
    });
    if (!saved) return;
    onSaved({ ...p, ...form });
    stop();
  };

  return (
    <Card title="البيانات الشخصية">
      <div className="person">
        <span className="tile-icon">
          <User size={24} />
        </span>
        <h3>{p.fullName}</h3>
      </div>
      <Details
        rows={[
          ["الاسم", p.fullName],
          ["الرقم القومي", p.nationalId],
          ["البريد الجامعي", p.universityEmail],
          ...(form
            ? []
            : [
                ["رقم التواصل", p.phoneNumber ?? "لم تتم إضافته"],
                ["البريد البديل", p.alternateEmail ?? "لم تتم إضافته"],
              ]),
        ]}
      />
      <p className="muted">
        يسمح بتعديل رقم التواصل والبريد البديل فقط. البيانات الأكاديمية تُحدّث بواسطة شؤون الطلاب.
      </p>
      {form ? (
        <form className="stack" onSubmit={save} noValidate>
          <ErrorAlert error={error} />
          <div className="form-grid">
            <Field
              label="رقم التواصل"
              type="text"
              inputMode="tel"
              value={form.phoneNumber}
              onChange={(e) => setForm({ ...form, phoneNumber: e.target.value.replace(/[^\d+]/g, "") })}
            />
            <Field
              label="البريد البديل"
              type="email"
              value={form.alternateEmail}
              error={emailError}
              onChange={(e) => {
                setForm({ ...form, alternateEmail: e.target.value.trim() });
                setEmailError();
              }}
            />
          </div>
          <Actions>
            <Button onClick={stop} busy={busy}>
              إلغاء
            </Button>
            <Button type="submit" variant="accent" busy={busy}>
              حفظ
            </Button>
          </Actions>
        </form>
      ) : (
        <Actions>
          <Button
            arrow
            onClick={() =>
              setForm({ phoneNumber: p.phoneNumber ?? "", alternateEmail: p.alternateEmail ?? "" })
            }
          >
            تعديل بيانات التواصل
          </Button>
        </Actions>
      )}
    </Card>
  );
}

function Graduation({ progress: g }) {
  return (
    <>
      <Card
        title="التقدم نحو التخرج"
        badge={
          g.eligibleToGraduate
            ? { text: "مؤهل للتخرج", type: "success" }
            : { text: "قيد التقدم", type: "info" }
        }
      >
        <p className="big-line">
          {g.totalEarned} من {g.totalRequired} ساعة معتمدة · {Math.round(g.percent)}%
        </p>
        <Tiles
          items={[
            { label: "المكتسب", value: creditsText(g.totalEarned), color: "var(--success)" },
            { label: "المتبقي", value: creditsText(g.totalRequired - g.totalEarned), color: "var(--accent)" },
          ]}
        />
        {g.categories.map((c) => (
          <div key={c.code}>
            <Progress label={CATEGORY_NAME[c.code]} percent={(c.earned / c.required) * 100} />
            <small className="sub">
              {c.earned} / {c.required} ساعة ·{" "}
              {c.earned >= c.required ? "مكتمل" : `متبقي ${c.required - c.earned}`}
            </small>
          </div>
        ))}
      </Card>
      <Card title="تفصيل متطلبات التخرج">
        <Details
          rows={[
            [
              "التدريب",
              g.training &&
                (g.training.completed
                  ? "مكتمل"
                  : `${g.training.weeks} أسابيع، يبدأ بعد اجتياز ${g.training.requiredCredits} ساعة معتمدة`),
            ],
            [
              "بحث ومقال",
              g.research && `${g.research.earned} من ${g.research.required} · في فصلي المستوى الرابع`,
            ],
            ["المعدل التراكمي", `${gpaText(g.cgpa)} · الحد الأدنى للتخرج ${gpaText(g.minCgpa)}`],
          ]}
        />
        <p className="muted">متطلبات التخرج وفقًا للمادة 9 من اللائحة.</p>
      </Card>
    </>
  );
}

function AcademicProfile() {
  const profile = useStudent();
  const progress = useApi(getProgress);
  return (
    <Page title="الملف الأكاديمي" subtitle="بياناتك الجامعية وتقدمك نحو التخرج">
      <Loaded query={[profile, progress]}>
        {(p, g) => (
          <>
            <PersonalData profile={p} onSaved={profile.setData} />
            <Card title="البيانات الأكاديمية" badge={STANDING[p.standing]}>
              <Details
                rows={[
                  ["الكلية", p.faculty],
                  ["القسم", p.department],
                  ["الشعبة", !p.program && p.division],
                  ["البرنامج", p.program],
                  ["المستوى", `المستوى ${levelName(p.level)} (${termName(p.semester.term)})`],
                  ["المرشد الأكاديمي", p.advisorName],
                  ["المعدل التراكمي", outOfFive(p.cgpa)],
                  ["الساعات المكتسبة", `${p.earnedCredits} من ${p.totalCredits} ساعة`],
                ].filter(([, v]) => v)}
              />
              <Actions>
                <Button variant="accent" arrow to="/advising">
                  التواصل مع المرشد
                </Button>
              </Actions>
            </Card>
            <Graduation progress={g} />
          </>
        )}
      </Loaded>
    </Page>
  );
}

export default AcademicProfile;
