import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { Bell, ChevronDown, ChevronLeft } from "lucide-react";
import { Badge } from "../../../shared/components/Shared";
import { getNotifications, markAllRead } from "./notificationsService";
import "../../../shared/styles/Dashboard.css";
import "./Notifications.css";

const FILTERS = [
  { key: "all", label: "الكل" },
  { key: "unread", label: "غير المقروء" },
  { key: "read", label: "المقروء" },
];

function Notifications() {
  const [items, setItems] = useState([]);
  const [filter, setFilter] = useState("all");

  const load = () =>
    getNotifications()
      .then((d) => setItems(Array.isArray(d) ? d : []))
      .catch(() => setItems([]));

  useEffect(() => {
    load();
  }, []);

  const handleMarkAll = async () => {
    try {
      await markAllRead();
      setItems(items.map((n) => ({ ...n, isRead: true })));
    } catch {
      /* هنضيف رسالة خطأ لما الباك يجهز */
    }
  };

  const visible = items.filter((n) =>
    filter === "all" ? true : filter === "unread" ? !n.isRead : n.isRead
  );

  return (
    <div className="dash">
      <div>
        <h1 className="dash-title">مركز الإشعارات</h1>
        <p className="dash-sub">اخر التحديثات والرسائل الأكاديمية</p>
      </div>

      <div className="notif-toolbar">
        <div className="notif-select">
          <select value={filter} onChange={(e) => setFilter(e.target.value)}>
            {FILTERS.map((f) => (
              <option key={f.key} value={f.key}>
                {f.label} · {items.length}
              </option>
            ))}
          </select>
          <ChevronDown size={14} />
        </div>
        <button className="notif-markall" onClick={handleMarkAll}>
          تحديد الكل كمقروء
        </button>
      </div>

      {visible.length === 0 ? (
        <div className="empty-box notif-empty">
          <span className="empty-icon"><Bell size={22} /></span>
          <strong>لا توجد إشعارات حاليًا</strong>
          <p>ستظهر هنا رسائل المرشد وتحديثات التسجيل.</p>
          <button className="app-btn app-btn-outline" onClick={load}>
            العودة للإشعارات <ChevronLeft size={14} />
          </button>
        </div>
      ) : (
        visible.map((n) => (
          <section className="card notif-card" key={n.id}>
            <h3 className="notif-title">{n.title}</h3>
            <div>
              <Badge type={n.isRead ? "muted" : "info"}>
                {n.isRead ? "مقروء" : "جديد"}
              </Badge>
            </div>
            <p className="notif-body">{n.body}</p>
            <small className="notif-meta">
              {[n.source, n.time].filter(Boolean).join(" · ")}
            </small>
            <div className="notif-actions">
              <Link to={n.link ?? "/notifications"} className="app-btn app-btn-outline">
                عرض التفاصيل <ChevronLeft size={14} />
              </Link>
            </div>
          </section>
        ))
      )}

      <p className="dash-footer">جامعة الزقازيق · نظام الإرشاد الأكاديمي</p>
    </div>
  );
}

export default Notifications;