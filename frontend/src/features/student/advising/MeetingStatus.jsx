import { useState } from "react";
import { useLocation, useParams } from "react-router-dom";
import CancelMeetingDialog from "../../../shared/components/CancelMeetingDialog";
import { Actions, Button, Card, Details, Loaded, Page } from "../../../shared/ui";
import { useApi } from "../../../shared/hooks/useApi";
import { getMeeting } from "../../../shared/services/followUp";
import { dateTimeText } from "../../../shared/utils/format";
import { MEETING_STATUS } from "../../../shared/utils/labels";

const NOTE = {
  Requested: "سيصلك إشعار عندما يحدد المرشد الموعد والمكان، أو إذا رفض الطلب مع ذكر السبب.",
  Cancelled: "يمكنك إرسال طلب جديد في أي وقت. اللقاء اختياري ولا يؤثر على توصياتك أو خطتك.",
};

/** One meeting of the student: just sent, waiting, arranged, or refused. */
function MeetingStatus() {
  const { id } = useParams();
  const { state } = useLocation();
  const query = useApi(() => getMeeting(id), id);
  const [cancelling, setCancelling] = useState(false);
  const isOpen = ["Requested", "Scheduled"].includes(query.data?.status);

  return (
    <Page
      title={state?.isNew ? "تم إرسال طلب الاجتماع" : "طلب الاجتماع"}
      subtitle="متابعة رد المرشد على طلبك"
    >
      <Loaded query={query}>
        {(m) => (
          <Card title={m.topic} badge={MEETING_STATUS[m.status]}>
            <Details
              rows={[
                ["المرشد", m.advisorName],
                [
                  "الموعد",
                  m.scheduledAt ? dateTimeText(m.scheduledAt) : m.status === "Requested" && "يحددهما المرشد",
                ],
                ["المكان", m.location],
                ["ملاحظاتك", m.studentNote],
                ["سبب الإلغاء أو الرفض", m.cancelReason],
                ["ملاحظة المرشد", m.advisorNote],
              ].filter(([, v]) => v)}
            />
            {NOTE[m.status] && <p className="muted">{NOTE[m.status]}</p>}
            <Actions>
              {isOpen && <Button onClick={() => setCancelling(true)}>إلغاء الاجتماع</Button>}
              {m.status === "Cancelled" && (
                <Button variant="accent" to="/advising/request">
                  طلب اجتماع جديد
                </Button>
              )}
              <Button to="/advising">العودة إلى المرشد الأكاديمي</Button>
            </Actions>
          </Card>
        )}
      </Loaded>
      {cancelling && (
        <CancelMeetingDialog
          meeting={query.data}
          title="إلغاء الاجتماع"
          text="يصل السبب إلى المرشد."
          label="سبب الإلغاء · إلزامي"
          confirmText="تأكيد الإلغاء"
          onClose={() => setCancelling(false)}
          onDone={query.setData}
          onStale={query.reload}
        />
      )}
    </Page>
  );
}

export default MeetingStatus;
