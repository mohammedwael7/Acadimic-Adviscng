import { useState } from "react";
import { Bell, LogOut, ShieldCheck, SlidersHorizontal, User } from "lucide-react";
import { useOutletContext, useSearchParams } from "react-router-dom";
import ChangePasswordForm from "../../../shared/components/ChangePasswordForm";
import LogoutModal from "../../../shared/components/LogoutModal";
import NotificationList from "../../../shared/components/NotificationList";
import NotificationPreferences from "../../../shared/components/NotificationPreferences";
import { advisorLink } from "../../../shared/components/notificationLinks";
import SettingsLayout from "../../../shared/components/SettingsLayout";
import DisplayPreferences from "../../../shared/display/DisplayPreferences";
import { Actions, Alert, Button, Card, Details, ErrorAlert, Field, Loaded, Page, Tabs } from "../../../shared/ui";
import StreamingNoticeDialog from "../dashboard/StreamingNoticeDialog";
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

/** The notification centre and the preferences, together. A streaming case opens here, in a dialog. */
function Notifications() {
  const query = useOutletContext();
  const [view, setView] = useState("list");
  const [filter, setFilter] = useState("all");
  const [streaming, setStreaming] = useState(null);
  const unread = query.data?.unreadCount ?? 0;
  const openHere = (n) => {
    if (n.category !== "Streaming" || !n.studentId) return false;
    setStreaming(n.studentId);
    return true;
  };
  return (
    <Card>
      <Tabs
        label="أقسام الإشعارات"
        value={view}
        onChange={setView}
        items={[
          { key: "list", text: unread ? `مركز الإشعارات · ${unread}` : "مركز الإشعارات" },
          { key: "preferences", text: "تفضيلات الإشعارات" },
        ]}
      />
      {view === "list" ? (
        <>
          <div>
            <h2>الإشعارات</h2>
            <p className="muted">تصلك تنبيهات الإرشاد الأكاديمي هنا وتبقى محفوظة داخل النظام.</p>
          </div>
          <Tabs
            label="الإشعارات"
            value={filter}
            onChange={setFilter}
            items={[
              { key: "all", text: "الكل" },
              { key: "unread", text: "غير المقروءة" },
            ]}
          />
          <NotificationList
            query={query}
            linkOf={advisorLink}
            onlyUnread={filter === "unread"}
            openHere={openHere}
          />
        </>
      ) : (
        <NotificationPreferences />
      )}
      {streaming && (
        <StreamingNoticeDialog
          studentId={streaming}
          onClose={() => setStreaming(null)}
          onSent={() => query.reload()}
        />
      )}
    </Card>
  );
}

function Preferences() {
  const query = useApi(getAdvisorProfile);
  return (
    <Card title="التفضيلات" note="خصّص طريقة عرض النظام بما يناسب راحتك.">
      <DisplayPreferences
        greeting={`مرحبًا ${query.data?.fullName ?? ""}، طلابك ولقاءاتك في مكان واحد.`.replace(" ،", "،")}
      />
    </Card>
  );
}

function AdvisorSettings() {
  const [params, setParams] = useSearchParams();
  const [leaving, setLeaving] = useState(false);
  return (
    <Page title="الإعدادات" subtitle="إدارة حسابك وإشعاراتك وتفضيلات استخدام النظام">
      <SettingsLayout
        value={params.get("section")}
        onChange={(section) => setParams({ section })}
        sections={[
          { key: "account", label: "الحساب الشخصي", icon: User, content: <Account /> },
          { key: "security", label: "الأمان وتسجيل الدخول", icon: ShieldCheck, content: <Security /> },
          { key: "notifications", label: "الإشعارات", icon: Bell, content: <Notifications /> },
          { key: "preferences", label: "التفضيلات", icon: SlidersHorizontal, content: <Preferences /> },
          { key: "logout", label: "تسجيل الخروج", icon: LogOut, danger: true, onClick: () => setLeaving(true) },
        ]}
      />
      {leaving && <LogoutModal text="هل تريد إنهاء الجلسة؟" onClose={() => setLeaving(false)} />}
    </Page>
  );
}

export default AdvisorSettings;
