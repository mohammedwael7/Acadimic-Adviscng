import { Button } from "../ui";
import { useAuth } from "../../features/auth/AuthContext";
import { homeOf } from "../../app/routes/portals";
import "../../features/auth/ForgotPassword.css";

/** A page with one sentence: an unknown address, or a role whose screens come later. */
function Message({ title, text, signOut: showSignOut }) {
  const { user, signOut } = useAuth();
  return (
    <main className="auth-page fp-body">
      <div className="fp-card">
        <h1 className="fp-title">{title}</h1>
        <p className="fp-text">{text}</p>
        {showSignOut ? (
          <Button variant="dark" onClick={signOut}>
            تسجيل الخروج
          </Button>
        ) : (
          <Button variant="dark" to={user ? homeOf(user.role) : "/"}>
            العودة إلى الرئيسية
          </Button>
        )}
      </div>
    </main>
  );
}

export default Message;
