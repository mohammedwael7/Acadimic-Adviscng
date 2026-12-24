import { CalendarDays } from "lucide-react";
import { Actions, Button, Card, Details, Empty, Loaded, Page } from "../../../shared/ui";
import { useApi } from "../../../shared/hooks/useApi";
import { getMeetings } from "../../../shared/services/followUp";
import { getMyAdvisor } from "../../../shared/services/students";
import { dateText, timeText } from "../../../shared/utils/format";
import { MEETING_MODE, MEETING_STATUS } from "../../../shared/utils/labels";

function Meeting({ meeting: m }) {
  return (
    <article className="stack">
      <div className="card-head">
        <h3>{m.topic}</h3>
        <Button small arrow to={`/advising/${m.meetingId}`}>
          عرض
        </Button>
      </div>
      <Details
        rows={[
          ["الحالة", MEETING_STATUS[m.status].text],
          ["التاريخ", dateText(m.scheduledAt)],
          ["الوقت", timeText(m.scheduledAt)],
          ["المكان", m.location && `${MEETING_MODE[m.mode]} · ${m.location}`],
          ["ملاحظة المرشد", m.advisorNote],
          ["السبب", m.cancelReason],
        ]}
      />
    </article>
  );
}

const Group = ({ title, meetings }) =>
  meetings.length > 0 && (
    <Card title={title}>
      {meetings.map((m) => (
        <Meeting key={m.meetingId} meeting={m} />
      ))}
    </Card>
  );

function Advising() {
  const advisor = useApi(getMyAdvisor);
  const meetings = useApi(getMeetings);
  return (
    <Page title="المرشد الأكاديمي" subtitle="تواصل مع مرشدك وخطط لخطواتك القادمة">
      <Loaded query={[advisor, meetings]}>
        {(a, all) => {
          const of = (...states) => all.filter((m) => states.includes(m.status));
          return (
            <>
              <Card title="مرشدك الأكاديمي">
                <p className="big-line">{a.fullName}</p>
                <Details
                  rows={[
                    ["الدرجة العلمية", a.academicTitle],
                    ["القسم", a.department],
                    ["البريد الجامعي", a.email],
                    ["الساعات المكتبية", a.officeHours],
                    ["المكتب", a.officeLocation],
                  ]}
                />
                <Actions>
                  <Button variant="accent" arrow to="/advising/request">
                    طلب اجتماع إرشادي
                  </Button>
                </Actions>
              </Card>
              {of("Scheduled", "Requested").length === 0 && (
                <Empty
                  icon={CalendarDays}
                  title="لا توجد اجتماعات مجدولة"
                  text="يمكنك طلب اجتماع مع مرشدك الأكاديمي."
                />
              )}
              <Group title="الاجتماعات القادمة" meetings={of("Scheduled")} />
              <Group title="طلبات بانتظار رد المرشد" meetings={of("Requested")} />
              <Group title="الاجتماعات السابقة" meetings={of("Completed", "NoShow", "Cancelled")} />
            </>
          );
        }}
      </Loaded>
    </Page>
  );
}

export default Advising;
