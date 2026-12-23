import { useNavigate } from "react-router-dom";
import ChangePasswordForm from "../components/common/ChangePasswordForm";
import { Button } from "../components/ui";
import { useAuth } from "../context/AuthContext";
import { homeOf } from "../routes/portals";
import "./ForgotPassword.css";

/** The first sign-in with a temporary password stops here until it is changed. */
function ChangePassword() {
  const navigate = useNavigate();
  const { signOut } = useAuth();
  return (
    <main className="auth-page fp-body">
      <div className="fp-card">
        <h1 className="fp-title">تغيير كلمة المرور</h1>
        <p className="fp-text">كلمة المرور الحالية مؤقتة. اختر كلمة مرور جديدة للمتابعة.</p>
        <ChangePasswordForm onDone={({ user }) => navigate(homeOf(user.role), { replace: true })} />
        <Button onClick={signOut}>تسجيل الخروج</Button>
      </div>
    </main>
  );
}

export default ChangePassword;
