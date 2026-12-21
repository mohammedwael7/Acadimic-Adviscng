import { NavLink } from "react-router-dom";
import { LogOut } from "lucide-react";
import { useAuth } from "../../context/AuthContext";
import { NAV_ITEMS } from "./navItems";
import logo from "../../assets/logo2.png";
import "./Sidebar.css";
import { useState } from "react";
import LogoutModal from "../common/LogoutModal";


function Sidebar({ isOpen, onClose }) {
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
          {NAV_ITEMS.map(({ label, path, icon: Icon }) => (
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
          onConfirm={() => { setConfirmOpen(false); logout(); }}
           onCancel={() => setConfirmOpen(false)}
           />
        )}
       </>
  );
}

export default Sidebar;