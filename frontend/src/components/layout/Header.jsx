import { useLocation } from "react-router-dom";
import { Bell, Search, Menu, User } from "lucide-react";
import { useAuth } from "../../context/AuthContext";
import { NAV_ITEMS } from "./navItems";
import "./Header.css";

function Header({ onMenuClick }) {
  const { student } = useAuth();
  const { pathname } = useLocation();
  const pageTitle = NAV_ITEMS.find((i) => pathname.startsWith(i.path))?.label ?? "";

  const name = student?.name ?? "";
  const nationalId = student?.nationalId ?? "";
  const hasUnread = student?.hasUnreadNotifications ?? false;

    return (
    <header className="header">
      <div className="header-right">
        <button className="header-menu" onClick={onMenuClick} aria-label="القائمة">
          <Menu size={22} />
        </button>
        <div>
          <h3>بوابة الطالب</h3>
          <p>جامعة الزقازيق · {pageTitle}</p>
        </div>
      </div>

            <div className="header-left">
        <div className="header-search">
          <Search size={16} />
          <input type="text" placeholder="ابحث في المقررات أو الإشعارات..." />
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
            <strong>{name || "اسم الطالب"}</strong>
            <span>{nationalId}</span>
          </div>
        </div>
      </div>
    </header>
  );
}

export default Header;