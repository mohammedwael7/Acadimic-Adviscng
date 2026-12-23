import { useLocation } from "react-router-dom";
import { Bell, Search, Menu, User } from "lucide-react";
import { useAuth } from "../../features/auth/AuthContext";
import { NAV_ITEMS } from "./navItems";
import "./Header.css";

function Header({
  onMenuClick,
  items = NAV_ITEMS,
  portal = "بوابة الطالب",
  fallbackName = "اسم الطالب",
  searchPlaceholder = "ابحث في المقررات أو الإشعارات...",
}) {
  const { student } = useAuth();
  const { pathname } = useLocation();
  const pageTitle = items.find((i) => pathname.startsWith(i.path))?.label ?? "";

  const name = student?.name ?? "";
  const sub = student?.nationalId ?? student?.email ?? "";
  const hasUnread = student?.hasUnreadNotifications ?? false;

  return (
    <header className="header">
      <div className="header-right">
        <button className="header-menu" onClick={onMenuClick} aria-label="القائمة">
          <Menu size={22} />
        </button>
        <div>
          <h3>{portal}</h3>
          <p>جامعة الزقازيق · {pageTitle}</p>
        </div>
      </div>

      <div className="header-left">
        <div className="header-search">
          <Search size={16} />
          <input type="text" placeholder={searchPlaceholder} />
        </div>

        <button className="header-bell" aria-label="الإشعارات">
          <Bell size={18} />
          {hasUnread && <span className="header-bell-dot" />}
        </button>

        <div className="header-user">
          <div className="header-avatar header-avatar-fallback">
            <User size={20} />
          </div>
          <div className="header-user-text">
            <strong>{name || fallbackName}</strong>
            <span>{sub}</span>
          </div>
        </div>
      </div>
    </header>
  );
}

export default Header;