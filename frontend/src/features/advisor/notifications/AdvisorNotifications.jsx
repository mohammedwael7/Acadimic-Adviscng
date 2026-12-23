import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { Bell, CalendarPlus, PenLine } from "lucide-react";
import {
  getAdvisorNotifications,
  markAdvisorNotificationsRead,
} from "./advisorNotificationsService";
import "../../../shared/styles/Dashboard.css";
import "./AdvisorNotifications.css";

/* شكل البيانات المتوقعة من الباك (أسماء افتراضية):
[{ id, type: "registration" | "meeting", category, title, body, time, isRead, link }]
time: نص جاهز زي "7 ديسمبر · 11:00"
*/

const ICONS = { registration: PenLine, meeting: CalendarPlus };

const TABS = [
  { key: "all", label: "الكل" },
  { key: "unread", label: "غير المقروءة" },
];

function AdvisorNotifications() {
  const [items, setItems] = useState(null);
  const [tab, setTab] = useState("all");

  const load = () =>
    getAdvisorNotifications()
      .then((d) => setItems(Array.isArray(d) ? d : []))
      .catch(() => setItems(null));

  useEffect(() => {
    load();
  }, []);

  const list = items ?? [];
  const unread = list.filter((n) => !n.isRead).length;
  const visible = list.filter((n) => (tab === "all" ? true : !n.isRead));

  const markAll = async () => {
    try {
      await markAdvisorNotificationsRead();
      setItems(list.map((n) => ({ ...n, isRead: true })));
    } catch {
      /* هنضيف رسالة خطأ لما الباك يجهز */
    }
  };

  return (
    <div className="dash">
      <div>
        <h1 className="dash-title">الإشعارات</h1>
        <p className="dash-sub">تنبيهات الإرشاد والمقررات تبقى متاحة داخل النظام.</p>
      </div>

      <section className="card">
        <div className="an-head">
          <div>
            <h3>مركز الإشعارات</h3>
            <p className="an-sub">تُحفظ الإشعارات داخل النظام بصرف النظر عن تفضيلات البريد الإلكتروني.</p>
            <strong className="an-unread">{items ? `${unread} غير مقروءة` : ""}</strong>
          </div>
          <button className="app-btn app-btn-outline an-markall" onClick={markAll} disabled={!items}>
            تعيين الكل كمقروء
          </button>
        </div>

        <div className="an-tabs" role="tablist">
          {TABS.map((t) => (
            <button
              key={t.key}
              role="tab"
              aria-selected={tab === t.key}
              className={tab === t.key ? "active" : ""}
              onClick={() => setTab(t.key)}
            >
              {t.label}
            </button>
          ))}
        </div>

        <div className="an-list">
          {visible.map((n) => {
            const Icon = ICONS[n.type] ?? Bell;
            return (
              <article className="an-item" key={n.id}>
                <span className="an-icon"><Icon size={18} /></span>
                <div className="an-body">
                  <div className="an-tags">
                    {n.category && <span className="an-cat">{n.category}</span>}
                    <span className={`an-state ${n.isRead ? "" : "new"}`}>{n.isRead ? "مقروء" : "جديد"}</span>
                  </div>
                  <h4>{n.title}</h4>
                  <p>{n.body}</p>
                  <small>{n.time}</small>
                </div>
                <Link to={n.link ?? "/advisor/notifications"} className="an-view">
                  عرض
                </Link>
              </article>
            );
          })}

          {items && visible.length === 0 && <p className="an-empty">لا توجد إشعارات.</p>}
        </div>
      </section>
    </div>
  );
}

export default AdvisorNotifications;