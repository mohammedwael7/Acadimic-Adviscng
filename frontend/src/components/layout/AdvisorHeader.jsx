import { useLocation } from "react-router-dom";
import { Bell, Search, Menu, User } from "lucide-react";
import { useAuth } from "../../context/AuthContext";
import { ADVISOR_NAV_ITEMS } from "./advisorNavItems";
import "./AdvisorHeader.css";

function AdvisorHeader({ onMenuClick }) {
  // لو الـ AuthContext لسه مفيهوش advisor، بيظهر الاسم الافتراضي
  const { advisor } = useAuth();
  const { pathname } = useLocation();
  const pageTitle =
    ADVISOR_NAV_ITEMS.find((i) => pathname.startsWith(i.path))?.label ?? "";

  const name = advisor?.name ?? "د. أحمد حسن";
  const email = advisor?.email ?? "";
  const hasUnread = advisor?.hasUnreadNotifications ?? false;

  return (
    <header className="advisor-header">
      <div className="advisor-header-right">
        <button className="advisor-header-menu" onClick={onMenuClick} aria-label="القائمة">
          <Menu size={22} />
        </button>
        <div>
          <h3>بوابة المرشد</h3>
          <p>جامعة الزقازيق · {pageTitle}</p>
        </div>
      </div>

      <div className="advisor-header-left">
        <div className="advisor-header-search">
          <Search size={16} />
          <input type="text" placeholder="ابحث..." />
        </div>

        <button className="advisor-header-bell" aria-label="الإشعارات">
          <Bell size={18} />
          {hasUnread && <span className="advisor-header-bell-dot" />}
        </button>

        <div className="advisor-header-user">
          <div className="advisor-header-avatar advisor-header-avatar-fallback">
            <User size={20} />
          </div>
          <div className="advisor-header-user-text">
            <strong>{name}</strong>
            <span>{email}</span>
          </div>
        </div>
      </div>
    </header>
  );
}

export default AdvisorHeader;