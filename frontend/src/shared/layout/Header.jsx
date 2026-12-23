import { useState } from "react";
import { Bell, Menu, Search, User } from "lucide-react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { useAuth } from "../../features/auth/AuthContext";
import "./Header.css";

/** `search`: { placeholder, path }. The words go to that page as `?search=`. */
function Header({ onMenuClick, portal, pages, sub, search, bell }) {
  const { user } = useAuth();
  const { pathname } = useLocation();
  const navigate = useNavigate();
  const [words, setWords] = useState("");
  const here = pages.find((p) => pathname.startsWith(p.path))?.label;

  const submit = (e) => {
    e.preventDefault();
    navigate(`${search.path}?search=${encodeURIComponent(words.trim())}`);
  };

  return (
    <header className="header">
      <div className="header-right">
        <button type="button" className="header-menu" onClick={onMenuClick} aria-label="القائمة">
          <Menu size={22} />
        </button>
        <div>
          <strong>{portal}</strong>
          <p>جامعة الزقازيق{here && ` · ${here}`}</p>
        </div>
      </div>
      <form className="header-search" role="search" onSubmit={submit}>
        <Search size={18} />
        <input
          type="search"
          aria-label={search.placeholder}
          placeholder={search.placeholder}
          value={words}
          onChange={(e) => setWords(e.target.value)}
        />
      </form>
      <div className="header-left">
        <Link
          to={bell.path}
          className="header-bell"
          aria-label={bell.unread ? `الإشعارات، ${bell.unread} غير مقروءة` : "الإشعارات"}
        >
          <Bell size={20} />
          {bell.unread > 0 && <span className="header-bell-dot" />}
        </Link>
        <span className="header-avatar">
          <User size={22} />
        </span>
        <div className="header-user-text">
          <strong>{user.fullName}</strong>
          <span>{sub}</span>
        </div>
      </div>
    </header>
  );
}

export default Header;
