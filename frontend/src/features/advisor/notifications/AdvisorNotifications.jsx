import { useState } from "react";
import { useOutletContext } from "react-router-dom";
import NotificationList from "../../../shared/components/NotificationList";
import { advisorLink } from "../../../shared/components/notificationLinks";
import { Card, Page, Tabs } from "../../../shared/ui";

function AdvisorNotifications() {
  const query = useOutletContext();
  const [tab, setTab] = useState("all");
  return (
    <Page title="الإشعارات" subtitle="تنبيهات الإرشاد الأكاديمي تبقى متاحة داخل النظام.">
      <Card
        title="مركز الإشعارات"
        note="تُحفظ الإشعارات داخل النظام بصرف النظر عن تفضيلات البريد الإلكتروني."
      >
        <Tabs
          label="الإشعارات"
          value={tab}
          onChange={setTab}
          items={[
            { key: "all", text: "الكل" },
            { key: "unread", text: "غير المقروءة" },
          ]}
        />
        <NotificationList query={query} linkOf={advisorLink} onlyUnread={tab === "unread"} />
      </Card>
    </Page>
  );
}

export default AdvisorNotifications;
