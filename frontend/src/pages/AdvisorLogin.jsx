import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { User } from "lucide-react";
import Footer from "../components/Footer";
import PasswordInput from "../components/common/PasswordInput";
import { advisorLogin } from "../services/advisorAuthService";
import { useAuth } from "../context/AuthContext";
import logo from "../assets/logo.jpg";
import background from "../assets/background.jpg";
import "./Login.css";

function AdvisorLogin() {
  const navigate = useNavigate();
  const { loginUser } = useAuth();
  const [form, setForm] = useState({ email: "", password: "" });
  const [errors, setErrors] = useState({});
  const [loading, setLoading] = useState(false);
  const [serverError, setServerError] = useState("");

  const handleChange = (e) => {
    const { name, value } = e.target;
    setForm({ ...form, [name]: value });
    setErrors({ ...errors, [name]: "" });
    setServerError("");
  };

  const handleSubmit = async (e) => {
    e.preventDefault();

    const newErrors = {};
    if (!/^\S+@\S+\.\S+$/.test(form.email.trim())) newErrors.email = "أدخل بريدًا إلكترونيًا صحيحًا";
    if (!form.password) newErrors.password = "أدخل كلمة المرور";
    setErrors(newErrors);
    if (Object.keys(newErrors).length) return;

    try {
      setLoading(true);
      const data = await advisorLogin(form);
      loginUser(data.token, data.user, "advisor");
      navigate("/advisor/dashboard");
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
            <h3 className="login-title">تسجيل دخول المرشد</h3>

            {serverError && <div className="alert-error">{serverError}</div>}

            <div className="field">
              <label className="field-label" htmlFor="email">البريد الالكتروني الجامعي</label>
              <div className="field-box">
                <User size={18} className="field-icon" />
                <input
                  id="email"
                  name="email"
                  type="email"
                  placeholder="ادخل البريد الالكتروني"
                  className={`field-input ${errors.email ? "has-error" : ""}`}
                  value={form.email}
                  onChange={handleChange}
                />
              </div>
              {errors.email && <span className="field-error">{errors.email}</span>}
            </div>

            <div className="field">
              <label className="field-label" htmlFor="password">كلمة المرور</label>
              <PasswordInput
                id="password"
                name="password"
                value={form.password}
                onChange={handleChange}
                hasError={!!errors.password}
              />
              {errors.password && <span className="field-error">{errors.password}</span>}
            </div>

            <Link to="/forgot-password" className="login-link">نسيت كلمة المرور ؟</Link>

            <button type="submit" className="app-btn app-btn-dark login-submit" disabled={loading}>
              {loading ? "جاري الدخول..." : "تسجيل الدخول"}
            </button>

            <Link to="/" className="app-btn app-btn-outline login-submit login-alt">
              تسجيل الدخول كطالب
            </Link>
          </form>
        </div>
      </div>
      <Footer />
    </div>
  );
}

export default AdvisorLogin;