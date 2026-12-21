import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { Eye, EyeOff, Lock, User } from "lucide-react";
import Footer from "../components/Footer";
import { login } from "../services/authService";
import { useAuth } from "../context/AuthContext";
import logo from "../assets/logo.jpg";
import background from "../assets/background.jpg";
import "./Login.css";

function Login() {
  const navigate = useNavigate();
  const { loginUser } = useAuth();
  const [form, setForm] = useState({ nationalId: "", studentCode: "" });
  const [errors, setErrors] = useState({});
  const [showId, setShowId] = useState(false);
  const [loading, setLoading] = useState(false);
  const [serverError, setServerError] = useState("");

  const handleChange = (e) => {
    const { name, value } = e.target;
    // الرقم القومي: أرقام فقط (14 بالكتير) | كود الطالب: أي حروف وأرقام
    const clean = name === "nationalId" ? value.replace(/\D/g, "").slice(0, 14) : value;
    setForm({ ...form, [name]: clean });
    setErrors({ ...errors, [name]: "" });
    setServerError("");
  };

  const handleSubmit = async (e) => {
    e.preventDefault();

    const newErrors = {};
    if (!/^\d{14}$/.test(form.nationalId)) newErrors.nationalId = "الرقم القومي يجب أن يتكون من 14 رقمًا";
    if (!form.studentCode.trim()) newErrors.studentCode = "من فضلك أدخل كود الطالب";
    setErrors(newErrors);
    if (Object.keys(newErrors).length) return;

    try {
      setLoading(true);
      const data = await login(form);
      loginUser(data.token, data.student, "student");
      navigate("/dashboard");
    } catch (err) {
      setServerError(err.response?.data?.message || "بيانات الدخول غير صحيحة");
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="auth-page">
      <div className="login-main">
        <div className="login-image" style={{ backgroundImage: `url(${background})` }}>
          <img src={logo} alt="جامعة الزقازيق" className="login-logo" />
        </div>

        <div className="login-form-side">
          <form className="login-form" onSubmit={handleSubmit} noValidate>
            <h3 className="login-title">تسجيل دخول الطالب</h3>

            {serverError && <div className="alert-error">{serverError}</div>}

            <div className="field">
              <label className="field-label" htmlFor="nationalId">الرقم القومي</label>
              <div className="field-box">
                <Lock size={18} className="field-icon" />
                <input
                  id="nationalId"
                  name="nationalId"
                  type={showId ? "text" : "password"}
                  inputMode="numeric"
                  placeholder="ادخل الرقم القومي"
                  className={`field-input ${errors.nationalId ? "has-error" : ""}`}
                  value={form.nationalId}
                  onChange={handleChange}
                />
                <button
                  type="button"
                  className="field-toggle"
                  onClick={() => setShowId(!showId)}
                  aria-label="إظهار أو إخفاء الرقم القومي"
                >
                  {showId ? <EyeOff size={18} /> : <Eye size={18} />}
                </button>
              </div>
              {errors.nationalId && <span className="field-error">{errors.nationalId}</span>}
            </div>

            <div className="field">
              <label className="field-label" htmlFor="studentCode">كود الطالب</label>
              <div className="field-box">
                <User size={18} className="field-icon" />
                <input
                  id="studentCode"
                  name="studentCode"
                  type="text"
                  placeholder="ادخل الكود الجامعي"
                  className={`field-input ${errors.studentCode ? "has-error" : ""}`}
                  value={form.studentCode}
                  onChange={handleChange}
                />
              </div>
              {errors.studentCode && <span className="field-error">{errors.studentCode}</span>}
            </div>

            <Link to="/get-code" className="login-link">الحصول على الكود</Link>

            <button type="submit" className="app-btn app-btn-dark login-submit" disabled={loading}>
              {loading ? "جاري الدخول..." : "تسجيل الدخول"}
            </button>

            <button
              type="button"
              className="app-btn app-btn-outline login-submit"
              onClick={() => navigate("/advisor-login")}
            >
              تسجيل الدخول كمرشد
            </button>
          </form>
        </div>
      </div>
      <Footer />
    </div>
  );
}

export default Login;