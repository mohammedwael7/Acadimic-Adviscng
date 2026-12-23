import { useEffect, useState } from "react";
import { Outlet, useLocation } from "react-router-dom";
import Header from "../components/layout/Header";
import Sidebar from "../components/layout/Sidebar";
import { useApi } from "../hooks/useApi";
import { getNotifications } from "../services/notifications";
import "./PortalLayout.css";

/** The frame both portals share. Pages reach the notifications with `useOutletContext()`. */
function PortalLayout({ items, pages = items, notificationsPath, withLogout, tone = "", ...header }) {
  const [menuOpen, setMenuOpen] = useState(false);
  const { pathname } = useLocation();
  const notifications = useApi(getNotifications);

  useEffect(() => {
    window.scrollTo(0, 0);
  }, [pathname]);

  return (
    <div className={`portal ${tone}`}>
      <Sidebar isOpen={menuOpen} onClose={() => setMenuOpen(false)} items={items} withLogout={withLogout} />
      <div className="portal-content">
        <Header
          {...header}
          pages={pages}
          onMenuClick={() => setMenuOpen(true)}
          bell={{ path: notificationsPath, unread: notifications.data?.unreadCount ?? 0 }}
        />
        <main className="portal-page">
          <Outlet context={notifications} />
        </main>
      </div>
    </div>
  );
}

export default PortalLayout;
