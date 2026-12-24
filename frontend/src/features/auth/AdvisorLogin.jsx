import { useState } from "react";
import { Link } from "react-router-dom";
import { User } from "lucide-react";
import Footer from "../../shared/components/Footer";
import PasswordInput from "../../shared/components/PasswordInput";
import { useSignIn } from "./useSignIn";
import { loginStaff } from "./authService";
import logo from "../../assets/logo.jpg";
import background from "../../assets/background.jpg";
import "./Login.css";

function AdvisorLogin() {
  const { submit, busy, error, clearError } = useSignIn(loginStaff);
  const [form, setForm] = useState({ email: "", password: "" });
  const [errors, setErrors] = useState({});

  const handleChange = (e) => {
    const { name, value } = e.target;
    setForm({ ...form, [name]: value });
    setErrors({ ...errors, [name]: "" });
    clearError();
  };

  const handleSubmit = (e) => {
    e.preventDefault();

    const newErrors = {};
    if (!/^\S+@\S+\.\S+$/.test(form.email.trim())) newErrors.email = "أدخل بريدًا إلكترونيًا صحيحًا";
    if (!form.password) newErrors.password = "أدخل كلمة المرور";
    setErrors(newErrors);
    if (!Object.keys(newErrors).length) submit({ ...form, email: form.email.trim() });
  };

  return (
    <div className="auth-page">
      <div className="login-main">
        <div className="login-image" style={{ backgroundImage: `url(${background})` }}>
          <img src={logo} alt="جامعة الزقازيق" className="login-logo" />
        </div>

        <div className="login-form-side">
          <form className="login-form" onSubmit={handleSubmit} noValidate>
            <h1 className="login-title">تسجيل دخول المرشد</h1>

            {error && (
              <div className="alert-error" role="alert">
                {error.message}
              </div>
            )}

            <div className="field">
              <label className="field-label" htmlFor="email">
                البريد الالكتروني الجامعي
              </label>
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
              <label className="field-label" htmlFor="password">
                كلمة المرور
              </label>
              <PasswordInput
                id="password"
                name="password"
                value={form.password}
                onChange={handleChange}
                hasError={!!errors.password}
              />
              {errors.password && <span className="field-error">{errors.password}</span>}
            </div>

            <Link to="/forgot-password" className="login-link">
              نسيت كلمة المرور ؟
            </Link>

            <button type="submit" className="btn btn-dark login-submit" disabled={busy}>
              {busy ? "جاري الدخول..." : "تسجيل الدخول"}
            </button>

            <Link to="/login" className="btn btn-outline login-submit login-alt">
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
