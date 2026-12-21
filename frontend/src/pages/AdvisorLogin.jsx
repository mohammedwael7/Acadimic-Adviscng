import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { Eye, EyeOff, Lock, User } from "lucide-react";
import Footer from "../components/Footer";
import { advisorLogin } from "../services/authService";
import { useAuth } from "../context/AuthContext";
import logo from "../assets/logo.jpg";
import background from "../assets/background.jpg";
import "./Login.css";

function AdvisorLogin() {
  const navigate = useNavigate();
  const { loginUser } = useAuth();
  const [form, setForm] = useState({ email: "", password: "" });
  const [errors, setErrors] = useState({});
  const [showPassword, setShowPassword] = useState(false);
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
    if (!/^\S+@\S+\.\S+$/.test(form.email.trim())) newErrors.email = "من فضلك أدخل بريدًا إلكترونيًا صحيحًا";
    if (!form.password) newErrors.password = "من فضلك أدخل كلمة المرور";
    setErrors(newErrors);
    if (Object.keys(newErrors).length) return;

    try {
      setLoading(true);
      const data = await advisorLogin({ email: form.email.trim(), password: form.password });
      loginUser(data.token, data.advisor, "advisor");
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
              <div className="field-box">
                <Lock size={18} className="field-icon" />
                <input
                  id="password"
                  name="password"
                  type={showPassword ? "text" : "password"}
                  placeholder="ادخل كلمة المرور"
                  className={`field-input ${errors.password ? "has-error" : ""}`}
                  value={form.password}
                  onChange={handleChange}
                />
                <button
                  type="button"
                  className="field-toggle"
                  onClick={() => setShowPassword(!showPassword)}
                  aria-label="إظهار أو إخفاء كلمة المرور"
                >
                  {showPassword ? <EyeOff size={18} /> : <Eye size={18} />}
                </button>
              </div>
              {errors.password && <span className="field-error">{errors.password}</span>}
            </div>

            <Link to="/forgot-password" className="login-link">نسيت كلمة المرور ؟</Link>

            <button type="submit" className="app-btn app-btn-dark login-submit" disabled={loading}>
              {loading ? "جاري الدخول..." : "تسجيل الدخول"}
            </button>

            <button
              type="button"
              className="app-btn app-btn-outline login-submit"
              onClick={() => navigate("/")}
            >
              تسجيل الدخول كطالب
            </button>
          </form>
        </div>
      </div>
      <Footer />
    </div>
  );
}

export default AdvisorLogin;