import { useState } from "react";
import { Bell, LogOut, ShieldCheck, User } from "lucide-react";
import { useOutletContext, useSearchParams } from "react-router-dom";
import LogoutModal from "../../../shared/components/LogoutModal";
import NotificationList from "../../../shared/components/NotificationList";
import NotificationPreferences from "../../../shared/components/NotificationPreferences";
import { studentLink } from "../../../shared/components/notificationLinks";
import SettingsLayout from "../../../shared/components/SettingsLayout";
import { Card, Details, Loaded, Page, Tabs } from "../../../shared/ui";
import { useStudent } from "../StudentContext";

function Account() {
  return (
    <Card
      title="الحساب الشخصي"
      note="راجع بيانات ملفك الجامعي ومعلومات التواصل."
      badge={{ text: "للقراءة فقط" }}
    >
      <Loaded query={useStudent()}>
        {(p) => (
          <Details
            rows={[
              ["الاسم الكامل", p.fullName],
              ["الرقم القومي", p.nationalId],
              ["البريد الجامعي", p.universityEmail],
              ["الكلية", p.faculty],
              ["القسم", p.department],
              ["البرنامج الدراسي", p.program ?? `شعبة ${p.division}`],
            ]}
          />
        )}
      </Loaded>
      <p className="muted">
        لتصحيح البيانات الجامعية المسجّلة، راجع شؤون الطلاب. رقم التواصل يُعدّل من الملف الأكاديمي.
      </p>
    </Card>
  );
}

function Security() {
  return (
    <Card title="الأمان وتسجيل الدخول">
      <p>تسجيل الدخول يتم بالرقم القومي وكود الطالب. لا يمكن تغيير الكود من هنا، فلا تشاركه مع أحد.</p>
    </Card>
  );
}

function Notifications() {
  const query = useOutletContext();
  const [tab, setTab] = useState("list");
  return (
    <Card title="الإشعارات" note="تابع إشعاراتك، واختر التنبيهات التي تصل إليك.">
      <Tabs
        label="الإشعارات"
        value={tab}
        onChange={setTab}
        items={[
          { key: "list", text: "مركز الإشعارات" },
          { key: "preferences", text: "تفضيلات الإشعارات" },
        ]}
      />
      {tab === "list" ? <NotificationList query={query} linkOf={studentLink} /> : <NotificationPreferences />}
    </Card>
  );
}

function Settings() {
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
          { key: "logout", label: "تسجيل الخروج", icon: LogOut, onClick: () => setLeaving(true) },
        ]}
      />
      {leaving && <LogoutModal onClose={() => setLeaving(false)} />}
    </Page>
  );
}

export default Settings;
