import { useState } from "react";
import { LogOut } from "lucide-react";
import { NavLink } from "react-router-dom";
import logo from "../../assets/logo2.png";
import LogoutModal from "../components/LogoutModal";
import "./Sidebar.css";

/** The student signs out from the settings, and the advisor from here. */
function Sidebar({ isOpen, onClose, items, withLogout }) {
  const [confirming, setConfirming] = useState(false);

  return (
    <>
      {isOpen && <div className="sidebar-overlay" onClick={onClose} />}
      <aside className={`sidebar ${isOpen ? "open" : ""}`}>
        <div className="sidebar-brand">
          <img src={logo} alt="" className="sidebar-logo" />
          <div>
            <strong>جامعة الزقازيق</strong>
            <p>نظام الإرشاد الأكاديمي</p>
          </div>
        </div>
        <nav className="sidebar-nav" aria-label="القائمة الرئيسية">
          {items.map(({ label, path, icon: Icon }) => (
            <NavLink key={path} to={path} onClick={onClose} className="sidebar-link">
              <Icon size={20} />
              <span>{label}</span>
            </NavLink>
          ))}
          {withLogout && (
            <button type="button" className="sidebar-link" onClick={() => setConfirming(true)}>
              <LogOut size={20} />
              <span>تسجيل الخروج</span>
            </button>
          )}
        </nav>
      </aside>
      {confirming && <LogoutModal text="هل تريد إنهاء الجلسة؟" onClose={() => setConfirming(false)} />}
    </>
  );
}

export default Sidebar;
