import { useState } from "react";
import { Bell, ShieldCheck, User } from "lucide-react";
import { useSearchParams } from "react-router-dom";
import ChangePasswordForm from "../../../shared/components/ChangePasswordForm";
import NotificationPreferences from "../../../shared/components/NotificationPreferences";
import SettingsLayout from "../../../shared/components/SettingsLayout";
import { Actions, Alert, Button, Card, Details, ErrorAlert, Field, Loaded, Page } from "../../../shared/ui";
import { useAction } from "../../../shared/hooks/useAction";
import { useApi } from "../../../shared/hooks/useApi";
import { getAdvisorProfile, saveAdvisorProfile } from "../advisorService";

function ContactForm({ profile, onSaved }) {
  const saved = profile.phoneNumber ?? "";
  const [phoneNumber, setPhoneNumber] = useState(saved);
  const [isSaved, setIsSaved] = useState(false);
  const { run, busy, error } = useAction();

  const submit = async (e) => {
    e.preventDefault();
    const answer = await run(() => saveAdvisorProfile({ phoneNumber }));
    if (!answer) return;
    onSaved(answer);
    setIsSaved(true);
  };

  return (
    <form className="stack" onSubmit={submit}>
      <h3>معلومات التواصل</h3>
      <ErrorAlert error={error} />
      <Field
        label="رقم التواصل"
        type="text"
        inputMode="tel"
        placeholder="أدخل رقم الهاتف"
        value={phoneNumber}
        hint={saved ? "اختياري." : "اختياري. لم تتم إضافة رقم تواصل بعد."}
        onChange={(e) => {
          setPhoneNumber(e.target.value.replace(/[^\d+]/g, ""));
          setIsSaved(false);
        }}
      />
      {isSaved && <Alert type="success" title="تم حفظ التغييرات" />}
      <Actions>
        <Button busy={busy} disabled={phoneNumber === saved} onClick={() => setPhoneNumber(saved)}>
          إلغاء
        </Button>
        <Button type="submit" variant="accent" busy={busy} disabled={phoneNumber === saved}>
          حفظ التغييرات
        </Button>
      </Actions>
    </form>
  );
}

function Account() {
  const query = useApi(getAdvisorProfile);
  return (
    <Card title="الحساب الشخصي" note="راجع بيانات ملفك الجامعي ومعلومات التواصل.">
      <Loaded query={query}>
        {(p) => (
          <>
            <h3>البيانات الجامعية · للقراءة فقط</h3>
            <Details
              rows={[
                ["الاسم الكامل", p.fullName],
                ["الدرجة الأكاديمية", p.title],
                ["الكلية", p.faculty],
                ["القسم", p.department],
                ["البريد الجامعي", p.email],
              ]}
            />
            <ContactForm profile={p} onSaved={query.setData} />
          </>
        )}
      </Loaded>
    </Card>
  );
}

function Security() {
  const [isDone, setIsDone] = useState(false);
  return (
    <Card title="الأمان وتسجيل الدخول" note="بعد التغيير تنتهي الجلسات المفتوحة على الأجهزة الأخرى.">
      {isDone && <Alert type="success" title="تم تغيير كلمة المرور" />}
      <ChangePasswordForm onDone={() => setIsDone(true)} />
    </Card>
  );
}

function AdvisorSettings() {
  const [params, setParams] = useSearchParams();
  return (
    <Page title="الإعدادات" subtitle="إدارة حسابك وتفضيلات استخدام النظام">
      <SettingsLayout
        value={params.get("section")}
        onChange={(section) => setParams({ section })}
        sections={[
          { key: "account", label: "الحساب الشخصي", icon: User, content: <Account /> },
          { key: "security", label: "الأمان وتسجيل الدخول", icon: ShieldCheck, content: <Security /> },
          {
            key: "notifications",
            label: "الإشعارات",
            icon: Bell,
            content: (
              <Card title="تفضيلات الإشعارات">
                <NotificationPreferences />
              </Card>
            ),
          },
        ]}
      />
    </Page>
  );
}

export default AdvisorSettings;
