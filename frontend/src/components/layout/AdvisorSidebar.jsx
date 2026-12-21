import { useState } from "react";
import { NavLink } from "react-router-dom";
import { LogOut } from "lucide-react";
import { useAuth } from "../../context/AuthContext";
import { ADVISOR_NAV_ITEMS } from "./advisorNavItems";
import logo from "../../assets/logo2.png";
import LogoutModal from "../common/LogoutModal";
import "./AdvisorSidebar.css";

function AdvisorSidebar({ isOpen, onClose }) {
  const { logout } = useAuth();
  const [confirmOpen, setConfirmOpen] = useState(false);

  return (
    <>
      {isOpen && <div className="advisor-sidebar-overlay" onClick={onClose} />}
      <aside className={`advisor-sidebar ${isOpen ? "open" : ""}`}>
        <div className="advisor-sidebar-brand">
          <img src={logo} alt="" className="advisor-sidebar-logo" />
          <div>
            <h2>جامعة الزقازيق</h2>
            <p>نظام الإرشاد الأكاديمي</p>
          </div>
        </div>

        <nav className="advisor-sidebar-nav">
          {ADVISOR_NAV_ITEMS.map(({ label, path, icon: Icon }) => (
            <NavLink
              key={path}
              to={path}
              onClick={onClose}
              className={({ isActive }) =>
                `advisor-sidebar-link ${isActive ? "active" : ""}`
              }
            >
              <Icon size={18} />
              <span>{label}</span>
            </NavLink>
          ))}

          <button
            className="advisor-sidebar-link advisor-sidebar-logout"
            onClick={() => setConfirmOpen(true)}
          >
            <LogOut size={18} />
            <span>تسجيل الخروج</span>
          </button>
        </nav>
      </aside>

      {confirmOpen && (
        <LogoutModal
          onConfirm={() => { setConfirmOpen(false); logout(); }}
          onCancel={() => setConfirmOpen(false)}
        />
      )}
    </>
  );
}

export default AdvisorSidebar;