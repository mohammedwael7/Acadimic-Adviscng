import { useState } from "react";
import { CalendarDays, Plus, Search } from "lucide-react";
import MeetingDialog from "./MeetingDialog";
import { NUMBER, PROGRAM, STUDENT } from "../students/studentColumns";
import { Badge, Button, Card, Empty, Loaded, Page, Table, Tabs } from "../../../shared/ui";
import { useApi } from "../../../shared/hooks/useApi";
import { getMeetings } from "../../../shared/services/followUp";
import { dateText, timeText } from "../../../shared/utils/format";
import { MEETING_MODE, MEETING_STATUS } from "../../../shared/utils/labels";

const GROUPS = [
  { key: "upcoming", text: "القادمة", states: ["Scheduled"] },
  { key: "requests", text: "طلبات معلقة", states: ["Requested"] },
  { key: "done", text: "المكتملة", states: ["Completed", "NoShow"] },
  { key: "cancelled", text: "الملغاة", states: ["Cancelled"] },
];

const COLUMNS = [
  STUDENT,
  NUMBER,
  PROGRAM,
  { head: "الموضوع", cell: (m) => m.topic },
  {
    head: "التاريخ",
    cell: (m) => (m.scheduledAt ? dateText(m.scheduledAt) : `طُلب في ${dateText(m.requestedAt)}`),
  },
  { head: "الوقت", cell: (m) => timeText(m.scheduledAt) || "لم يُحدد" },
  { head: "نوع اللقاء", cell: (m) => MEETING_MODE[m.mode] ?? "—" },
  { head: "الحالة", cell: (m) => <Badge {...MEETING_STATUS[m.status]} /> },
  {
    head: "الإجراء",
    end: true,
    cell: (m) => (
      <Button small arrow to={`/advisor/meetings/${m.meetingId}`}>
        عرض اللقاء
      </Button>
    ),
  },
];

function AdvisorMeetings() {
  const query = useApi(getMeetings);
  const [tab, setTab] = useState("upcoming");
  const [words, setWords] = useState("");
  const [adding, setAdding] = useState(false);
  const requests = query.data?.filter((m) => m.status === "Requested").length ?? 0;
  const { states } = GROUPS.find((g) => g.key === tab);
  const text = words.trim();
  const shown =
    query.data?.filter(
      (m) =>
        states.includes(m.status) && (m.studentName.includes(text) || (m.studentNumber ?? "").includes(text)),
    ) ?? [];

  return (
    <Page
      title="اللقاءات والملاحظات"
      subtitle="إدارة مواعيد الإرشاد وتوثيق ملاحظات اللقاءات للطلاب المسندين."
      actions={
        <Button variant="accent" icon={Plus} onClick={() => setAdding(true)}>
          إضافة موعد
        </Button>
      }
    >
      <Card
        title="جدول اللقاءات الإرشادية"
        badge={query.data && { text: `${shown.length} مواعيد في العرض`, type: "info" }}
      >
        <Tabs
          label="اللقاءات"
          value={tab}
          onChange={setTab}
          items={GROUPS.map(({ key, text }) => ({
            key,
            text: key === "requests" ? `${text} (${requests})` : text,
          }))}
        />
        <div className="search-box">
          <Search size={18} />
          <input
            aria-label="ابحث باسم الطالب أو الرقم الجامعي"
            placeholder="ابحث باسم الطالب أو الرقم الجامعي..."
            value={words}
            onChange={(e) => setWords(e.target.value)}
          />
        </div>
        <Loaded query={query}>
          {() =>
            shown.length ? (
              <Table
                label="جدول اللقاءات الإرشادية"
                rows={shown}
                columns={COLUMNS}
                rowKey={(m) => m.meetingId}
              />
            ) : (
              <Empty icon={CalendarDays} title="لا توجد لقاءات هنا" />
            )
          }
        </Loaded>
      </Card>
      {adding && <MeetingDialog onClose={() => setAdding(false)} onDone={query.reload} />}
    </Page>
  );
}

export default AdvisorMeetings;
