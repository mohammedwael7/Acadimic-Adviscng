import { useState } from "react";
import { NavLink } from "react-router-dom";
import { LogOut } from "lucide-react";
import { useAuth } from "../../features/auth/AuthContext";
import { NAV_ITEMS } from "./navItems";
import LogoutModal from "../components/LogoutModal";
import logo from "../../assets/logo2.png";
import "./Sidebar.css";

function Sidebar({ isOpen, onClose, items = NAV_ITEMS, logoutMessage }) {
  const { logout } = useAuth();
  const [confirmOpen, setConfirmOpen] = useState(false);

  return (
    <>
      {isOpen && <div className="sidebar-overlay" onClick={onClose} />}
      <aside className={`sidebar ${isOpen ? "open" : ""}`}>
        <div className="sidebar-brand">
          <img src={logo} alt="" className="sidebar-logo" />
          <div>
            <h2>جامعة الزقازيق</h2>
            <p>نظام الإرشاد الأكاديمي</p>
          </div>
        </div>

        <nav className="sidebar-nav">
          {items.map(({ label, path, icon: Icon }) => (
            <NavLink
              key={path}
              to={path}
              onClick={onClose}
              className={({ isActive }) => `sidebar-link ${isActive ? "active" : ""}`}
            >
              <Icon size={18} />
              <span>{label}</span>
            </NavLink>
          ))}

          <button className="sidebar-link sidebar-logout" onClick={() => setConfirmOpen(true)}>
            <LogOut size={18} />
            <span>تسجيل الخروج</span>
          </button>
        </nav>
      </aside>

      {confirmOpen && (
        <LogoutModal
          message={logoutMessage}
          onConfirm={() => {
            setConfirmOpen(false);
            logout();
          }}
          onCancel={() => setConfirmOpen(false)}
        />
      )}
    </>
  );
}

export default Sidebar;