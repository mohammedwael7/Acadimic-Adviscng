import { Bell, CalendarPlus, ClipboardList, FileText, PenLine, Target, TriangleAlert } from "lucide-react";
import { useNavigate } from "react-router-dom";
import { useAction } from "../hooks/useAction";
import { markAllRead, markRead } from "../services/notifications";
import { dateTimeText } from "../utils/format";
import { Badge, Button, Empty, ErrorAlert, Loaded } from "../ui";
import "./NotificationList.css";

const ICON = {
  Registration: PenLine,
  Meeting: CalendarPlus,
  Streaming: Target,
  Results: FileText,
  ImprovementPlan: ClipboardList,
  Risk: TriangleAlert,
  Warning: TriangleAlert,
};

/**
 * `query` is the layout's own, so the dot on the bell follows what is read here. `openHere(n)` shows a notification in
 * a dialog on this page and returns true; otherwise the notification opens its page.
 */
function NotificationList({ query, linkOf, onlyUnread, openHere }) {
  const navigate = useNavigate();
  const { run, busy, error } = useAction();

  const open = (n) =>
    run(async () => {
      if (!n.isRead) {
        await markRead(n.notificationId);
        query.reload();
      }
      if (openHere?.(n)) return;
      const link = linkOf(n);
      if (link) navigate(link);
    });
  const readAll = () =>
    run(async () => {
      await markAllRead();
      query.reload();
    });

  return (
    <Loaded query={query}>
      {({ items, unreadCount }) => {
        const shown = onlyUnread ? items.filter((n) => !n.isRead) : items;
        return (
          <>
            <div className="card-head">
              <strong>{unreadCount} غير مقروءة</strong>
              <Button small busy={busy} disabled={!unreadCount} onClick={readAll}>
                تحديد الكل كمقروء
              </Button>
            </div>
            <ErrorAlert error={error} />
            {!shown.length && (
              <Empty icon={Bell} title="لا توجد إشعارات حاليًا" text="تظهر هنا التحديثات الجديدة." />
            )}
            <ul className="notices">
              {shown.map((n) => {
                const Icon = ICON[n.category] ?? Bell;
                return (
                  <li key={n.notificationId}>
                    <span className="tile-icon">
                      <Icon size={18} />
                    </span>
                    <div>
                      <Badge {...(n.isRead ? { text: "مقروء" } : { text: "جديد", type: "info" })} />
                      <h3>{n.title}</h3>
                      <p>{n.body}</p>
                      <small className="sub">{dateTimeText(n.createdAt)}</small>
                    </div>
                    <Button small arrow busy={busy} onClick={() => open(n)}>
                      عرض التفاصيل
                    </Button>
                  </li>
                );
              })}
            </ul>
          </>
        );
      }}
    </Loaded>
  );
}

export default NotificationList;
