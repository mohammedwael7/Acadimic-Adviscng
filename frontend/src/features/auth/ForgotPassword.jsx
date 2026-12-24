import { useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { ArrowLeft, User } from "lucide-react";
import Footer from "../../shared/components/Footer";
import PasswordInput from "../../shared/components/PasswordInput";
import { requestResetCode, verifyResetCode, resetPassword } from "./authService";
import logo from "../../assets/logo.jpg";
import "./ForgotPassword.css";

function ForgotPassword() {
  const navigate = useNavigate();
  const [step, setStep] = useState("email"); // email | code | reset
  const [email, setEmail] = useState("");
  const [digits, setDigits] = useState(["", "", "", "", ""]);
  const [pw, setPw] = useState({ next: "", confirm: "" });
  const [error, setError] = useState("");
  const [info, setInfo] = useState("");
  const [loading, setLoading] = useState(false);
  const inputs = useRef([]);

  const code = digits.join("");

  const run = async (fn) => {
    try {
      setLoading(true);
      setError("");
      setInfo("");
      await fn();
    } catch (err) {
      // The server names the field that is wrong, which says more than the title of the refusal.
      setError(Object.values(err.fields)[0] ?? err.message);
    } finally {
      setLoading(false);
    }
  };

  const goBack = () => {
    setError("");
    setInfo("");
    if (step === "email") navigate("/advisor/login");
    else if (step === "code") setStep("email");
    else setStep("code");
  };

  /* 1) البريد */
  const submitEmail = (e) => {
    e.preventDefault();
    if (!/^\S+@\S+\.\S+$/.test(email.trim())) return setError("أدخل بريدًا إلكترونيًا صحيحًا");
    run(async () => {
      await requestResetCode(email.trim());
      setStep("code");
    });
  };

  /* 2) الكود */
  const onDigit = (i, v) => {
    const d = v.replace(/\D/g, "").slice(-1);
    const next = [...digits];
    next[i] = d;
    setDigits(next);
    setError("");
    if (d && i < 4) inputs.current[i + 1]?.focus();
  };
  const onKey = (i, e) => {
    if (e.key === "Backspace" && !digits[i] && i > 0) inputs.current[i - 1]?.focus();
  };
  const onPaste = (e) => {
    const t = e.clipboardData.getData("text").replace(/\D/g, "").slice(0, 5);
    if (!t) return;
    e.preventDefault();
    setDigits(Array.from({ length: 5 }, (_, i) => t[i] ?? ""));
  };

  const submitCode = (e) => {
    e.preventDefault();
    if (code.length < 5) return setError("أدخل الكود المكوّن من 5 أرقام");
    run(async () => {
      await verifyResetCode({ email: email.trim(), code });
      setStep("reset");
    });
  };

  const resend = () =>
    run(async () => {
      await requestResetCode(email.trim());
      setInfo("تم إعادة إرسال الكود.");
    });

  /* 3) كلمة المرور الجديدة */
  const submitReset = (e) => {
    e.preventDefault();
    if (pw.next.length < 8) return setError("كلمة المرور يجب ألا تقل عن 8 أحرف");
    if (pw.next !== pw.confirm) return setError("كلمتا المرور غير متطابقتين");
    run(async () => {
      await resetPassword({ email: email.trim(), code, newPassword: pw.next });
      navigate("/advisor/login");
    });
  };

  return (
    <div className="auth-page">
      <div className="fp-main">
        <header className="fp-header">
          <img src={logo} alt="جامعة الزقازيق" className="fp-logo" />
        </header>

        <div className="fp-body">
          <div className="fp-card">
            <button type="button" className="fp-back" onClick={goBack} aria-label="رجوع">
              <ArrowLeft size={18} />
            </button>

            {error && <div className="alert-error">{error}</div>}
            {info && <div className="alert-success">{info}</div>}

            {step === "email" && (
              <form onSubmit={submitEmail} noValidate>
                <h3 className="fp-title">نسيت كلمة السر ؟</h3>
                <div className="field">
                  <label className="field-label" htmlFor="fp-email">
                    البريد الالكتروني الجامعي
                  </label>
                  <div className="field-box">
                    <User size={18} className="field-icon" />
                    <input
                      id="fp-email"
                      type="email"
                      placeholder="ادخل البريد الالكتروني"
                      className="field-input"
                      value={email}
                      onChange={(e) => {
                        setEmail(e.target.value);
                        setError("");
                      }}
                    />
                  </div>
                </div>
                <button type="submit" className="btn btn-dark fp-submit" disabled={loading}>
                  {loading ? "جاري الإرسال..." : "ارسال كود التأكيد"}
                </button>
              </form>
            )}

            {step === "code" && (
              <form onSubmit={submitCode} noValidate>
                <h3 className="fp-title">كود التأكيد</h3>
                <div className="fp-otp" onPaste={onPaste}>
                  {digits.map((d, i) => (
                    <input
                      key={i}
                      ref={(el) => (inputs.current[i] = el)}
                      inputMode="numeric"
                      maxLength={1}
                      value={d}
                      onChange={(e) => onDigit(i, e.target.value)}
                      onKeyDown={(e) => onKey(i, e)}
                      aria-label={`الرقم ${i + 1}`}
                    />
                  ))}
                </div>
                <button type="submit" className="btn btn-dark fp-submit" disabled={loading}>
                  {loading ? "جاري التحقق..." : "تأكيد"}
                </button>
                <button type="button" className="fp-resend" onClick={resend} disabled={loading}>
                  اعادة ارسال الكود
                </button>
              </form>
            )}

            {step === "reset" && (
              <form onSubmit={submitReset} noValidate>
                <h3 className="fp-title">تعيين كلمة مرور جديدة</h3>
                <div className="field">
                  <label className="field-label" htmlFor="fp-new">
                    كلمة المرور الجديدة
                  </label>
                  <PasswordInput
                    id="fp-new"
                    value={pw.next}
                    onChange={(e) => {
                      setPw({ ...pw, next: e.target.value });
                      setError("");
                    }}
                  />
                </div>
                <div className="field">
                  <label className="field-label" htmlFor="fp-confirm">
                    تأكيد كلمة المرور
                  </label>
                  <PasswordInput
                    id="fp-confirm"
                    value={pw.confirm}
                    onChange={(e) => {
                      setPw({ ...pw, confirm: e.target.value });
                      setError("");
                    }}
                  />
                </div>
                <button type="submit" className="btn btn-dark fp-submit" disabled={loading}>
                  {loading ? "جاري الحفظ..." : "حفظ"}
                </button>
              </form>
            )}
          </div>
        </div>
      </div>
      <Footer />
    </div>
  );
}

export default ForgotPassword;
