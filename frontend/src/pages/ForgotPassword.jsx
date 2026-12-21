import { useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { ArrowLeft, Eye, EyeOff, Lock, User } from "lucide-react";
import Footer from "../components/Footer";
import { forgotPassword, verifyResetCode, resetPassword } from "../services/authService";
import logo from "../assets/logo.jpg";
import "./ForgotPassword.css";

const CODE_LENGTH = 5;
const MIN_PASSWORD = 8;
const EMAIL_RE = /^\S+@\S+\.\S+$/;
const emptyCode = () => Array(CODE_LENGTH).fill("");

function PasswordField({ id, label, placeholder, value, shown, onToggle, onChange }) {
  return (
    <div className="fp-field">
      <label className="fp-label" htmlFor={id}>{label}</label>
      <div className="fp-box">
        <Lock size={18} className="fp-icon" />
        <input
          id={id}
          type={shown ? "text" : "password"}
          placeholder={placeholder}
          className="fp-input"
          value={value}
          onChange={onChange}
        />
        <button type="button" className="fp-toggle" onClick={onToggle} aria-label="إظهار أو إخفاء كلمة المرور">
          {shown ? <EyeOff size={18} /> : <Eye size={18} />}
        </button>
      </div>
    </div>
  );
}

function ForgotPassword() {
  const navigate = useNavigate();
  const [step, setStep] = useState("email"); // email | code | password
  const [email, setEmail] = useState("");
  const [digits, setDigits] = useState(emptyCode());
  const [passwords, setPasswords] = useState({ password: "", confirm: "" });
  const [show, setShow] = useState({ password: false, confirm: false });
  const [error, setError] = useState("");
  const [info, setInfo] = useState("");
  const [loading, setLoading] = useState(false);
  const [done, setDone] = useState(false);
  const inputsRef = useRef([]);
  const redirectRef = useRef(null);

  useEffect(() => () => clearTimeout(redirectRef.current), []);

  useEffect(() => {
    if (step === "code") inputsRef.current[0]?.focus();
  }, [step]);

  const run = async (fn) => {
    try {
      setLoading(true);
      setError("");
      setInfo("");
      await fn();
    } catch (err) {
      setError(err.response?.data?.message || "حدث خطأ، حاول مرة أخرى");
    } finally {
      setLoading(false);
    }
  };

  const goBack = () => {
    setError("");
    setInfo("");
    if (step === "password") setStep("code");
    else if (step === "code") setStep("email");
    else navigate("/advisor-login");
  };

  /* ---------- الخطوة 1: البريد ---------- */
  const submitEmail = (e) => {
    e.preventDefault();
    const value = email.trim();
    if (!EMAIL_RE.test(value)) return setError("من فضلك أدخل بريدًا إلكترونيًا صحيحًا");
    run(async () => {
      await forgotPassword({ email: value });
      setDigits(emptyCode());
      setStep("code");
    });
  };

  /* ---------- الخطوة 2: الكود ---------- */
  const handleDigit = (i, value) => {
    const d = value.replace(/\D/g, "").slice(-1);
    const next = [...digits];
    next[i] = d;
    setDigits(next);
    setError("");
    if (d && i < CODE_LENGTH - 1) inputsRef.current[i + 1]?.focus();
  };

  const handleKeyDown = (i, e) => {
    if (e.key === "Backspace" && !digits[i] && i > 0) inputsRef.current[i - 1]?.focus();
  };

  const handlePaste = (e) => {
    const text = e.clipboardData.getData("text").replace(/\D/g, "").slice(0, CODE_LENGTH);
    if (!text) return;
    e.preventDefault();
    const next = emptyCode();
    [...text].forEach((c, i) => (next[i] = c));
    setDigits(next);
    inputsRef.current[Math.min(text.length, CODE_LENGTH) - 1]?.focus();
  };

  const submitCode = (e) => {
    e.preventDefault();
    const code = digits.join("");
    if (code.length < CODE_LENGTH) return setError("من فضلك أدخل الكود كاملًا");
    run(async () => {
      await verifyResetCode({ email: email.trim(), code });
      setStep("password");
    });
  };

  const resendCode = () =>
    run(async () => {
      await forgotPassword({ email: email.trim() });
      setDigits(emptyCode());
      setInfo("تم إرسال كود جديد إلى بريدك الإلكتروني");
      inputsRef.current[0]?.focus();
    });

  /* ---------- الخطوة 3: كلمة المرور الجديدة ---------- */
  const submitPassword = (e) => {
    e.preventDefault();
    if (passwords.password.length < MIN_PASSWORD)
      return setError(`كلمة المرور يجب ألا تقل عن ${MIN_PASSWORD} أحرف`);
    if (passwords.password !== passwords.confirm) return setError("كلمتا المرور غير متطابقتين");
    run(async () => {
      await resetPassword({
        email: email.trim(),
        code: digits.join(""),
        newPassword: passwords.password,
      });
      setDone(true);
      redirectRef.current = setTimeout(() => navigate("/advisor-login"), 1800);
    });
  };

  const titles = {
    email: "نسيت كلمة السر ؟",
    code: "كود التأكيد",
    password: "تعيين كلمة مرور جديدة",
  };

  return (
    <div className="fp-page">
      <header className="fp-header">
        <img src={logo} alt="جامعة الزقازيق" className="fp-logo" />
      </header>

      <main className="fp-main">
        <div className="fp-card">
          {!done && (
            <button type="button" className="fp-back" onClick={goBack} aria-label="رجوع">
              <ArrowLeft size={18} />
            </button>
          )}

          <h3 className="fp-title">{done ? "تم بنجاح" : titles[step]}</h3>

          {error && <div className="fp-alert fp-alert-error">{error}</div>}
          {info && <div className="fp-alert fp-alert-info">{info}</div>}

          {done && (
            <div className="fp-alert fp-alert-success">
              تم تغيير كلمة المرور بنجاح، جاري تحويلك لتسجيل الدخول...
            </div>
          )}

          {!done && step === "email" && (
            <form onSubmit={submitEmail} noValidate>
              <div className="fp-field">
                <label className="fp-label" htmlFor="fp-email">البريد الالكتروني الجامعي</label>
                <div className="fp-box">
                  <User size={18} className="fp-icon" />
                  <input
                    id="fp-email"
                    type="email"
                    placeholder="ادخل البريد الالكتروني"
                    className="fp-input"
                    value={email}
                    onChange={(e) => { setEmail(e.target.value); setError(""); }}
                  />
                </div>
              </div>
              <button type="submit" className="fp-btn" disabled={loading}>
                {loading ? "جاري الإرسال..." : "ارسال كود التأكيد"}
              </button>
            </form>
          )}

          {!done && step === "code" && (
            <form onSubmit={submitCode} noValidate>
              <div className="fp-code" dir="ltr" onPaste={handlePaste}>
                {digits.map((d, i) => (
                  <input
                    key={i}
                    ref={(el) => (inputsRef.current[i] = el)}
                    className="fp-code-input"
                    type="text"
                    inputMode="numeric"
                    autoComplete={i === 0 ? "one-time-code" : "off"}
                    maxLength={1}
                    value={d}
                    onChange={(e) => handleDigit(i, e.target.value)}
                    onKeyDown={(e) => handleKeyDown(i, e)}
                    aria-label={`الرقم ${i + 1}`}
                  />
                ))}
              </div>
              <button type="submit" className="fp-btn" disabled={loading}>
                {loading ? "جاري التأكيد..." : "تأكيد"}
              </button>
              <button type="button" className="fp-resend" onClick={resendCode} disabled={loading}>
                اعادة ارسال الكود
              </button>
            </form>
          )}

          {!done && step === "password" && (
            <form onSubmit={submitPassword} noValidate>
              <PasswordField
                id="fp-password"
                label="كلمة المرور الجديدة"
                placeholder="ادخل كلمة المرور"
                value={passwords.password}
                shown={show.password}
                onToggle={() => setShow({ ...show, password: !show.password })}
                onChange={(e) => { setPasswords({ ...passwords, password: e.target.value }); setError(""); }}
              />
              <PasswordField
                id="fp-confirm"
                label="تأكيد كلمة المرور"
                placeholder="ادخل كلمة المرور"
                value={passwords.confirm}
                shown={show.confirm}
                onToggle={() => setShow({ ...show, confirm: !show.confirm })}
                onChange={(e) => { setPasswords({ ...passwords, confirm: e.target.value }); setError(""); }}
              />
              <button type="submit" className="fp-btn" disabled={loading}>
                {loading ? "جاري الحفظ..." : "حفظ"}
              </button>
            </form>
          )}
        </div>
      </main>

      <Footer />
    </div>
  );
}

export default ForgotPassword;