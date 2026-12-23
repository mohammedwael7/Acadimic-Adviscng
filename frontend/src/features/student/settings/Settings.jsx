import { useRef, useState } from "react";
import { User, ShieldCheck, Bell, SlidersHorizontal, LifeBuoy } from "lucide-react";
import { changePassword } from "./settingsService";
import "../../../shared/styles/Dashboard.css";
import "../../../shared/components/LogoutModal.css"; // أنماط النوافذ
import "./Settings.css";

const SECTIONS = [
  { key: "account", label: "إعدادات الحساب", icon: User },
  { key: "security", label: "الأمان وكلمة المرور", icon: ShieldCheck },
  { key: "notifications", label: "إعدادات الإشعارات", icon: Bell },
  { key: "appearance", label: "المظهر والعرض", icon: SlidersHorizontal },
  { key: "help", label: "المساعدة والدعم", icon: LifeBuoy },
];

const STRONG = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$/;

function PasswordField({ id, label, value, onChange }) {
  const [show, setShow] = useState(false);
  return (
    <div className="st-field">
      <label htmlFor={id}>{label}</label>
      <div className="st-input-row">
        <input
          id={id}
          type={show ? "text" : "password"}
          value={value}
          onChange={onChange}
          autoComplete="off"
        />
        <button type="button" className="st-toggle" onClick={() => setShow(!show)}>
          إظهار / إخفاء
        </button>
      </div>
    </div>
  );
}

function Dialog({ title, children, actions, onClose }) {
  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className="modal-box st-dialog" onClick={(e) => e.stopPropagation()}>
        <h3>{title}</h3>
        {children}
        <div className="modal-actions">{actions}</div>
      </div>
    </div>
  );
}

function Settings() {
  const refs = useRef({});
  const [active, setActive] = useState("account");

  const [form, setForm] = useState({ current: "", next: "", confirm: "" });
  const [msg, setMsg] = useState(null);
  const [saving, setSaving] = useState(false);

  const [dialog, setDialog] = useState(null); // faq | support | report
  const [report, setReport] = useState("");
  const [reportSent, setReportSent] = useState(false);

  const goTo = (key) => {
    setActive(key);
    refs.current[key]?.scrollIntoView({ behavior: "smooth", block: "start" });
  };

  const set = (k) => (e) => {
    setForm({ ...form, [k]: e.target.value });
    setMsg(null);
  };

  const checkMatch = () => {
    if (!form.next || !form.confirm) {
      setMsg({ type: "error", text: "أدخل كلمة المرور الجديدة وتأكيدها." });
    } else if (form.next !== form.confirm) {
      setMsg({ type: "error", text: "كلمتا المرور غير متطابقتين." });
    } else {
      setMsg({ type: "success", text: "كلمتا المرور متطابقتان." });
    }
  };

  const submit = async (e) => {
    e.preventDefault();
    if (!form.current) return setMsg({ type: "error", text: "أدخل كلمة المرور الحالية." });
    if (!STRONG.test(form.next))
      return setMsg({
        type: "error",
        text: "كلمة المرور الجديدة يجب أن تكون 8 أحرف على الأقل، مع حروف كبيرة وصغيرة وأرقام ورمز.",
      });
    if (form.next !== form.confirm) return setMsg({ type: "error", text: "كلمتا المرور غير متطابقتين." });

    try {
      setSaving(true);
      await changePassword({ currentPassword: form.current, newPassword: form.next });
      setForm({ current: "", next: "", confirm: "" });
      setMsg({ type: "success", text: "تم تغيير كلمة المرور بنجاح." });
    } catch (err) {
      setMsg({ type: "error", text: err.response?.data?.message || "تعذر تغيير كلمة المرور." });
    } finally {
      setSaving(false);
    }
  };

  const closeDialog = () => {
    setDialog(null);
    setReport("");
    setReportSent(false);
  };

  const closeBtn = (
    <button className="app-btn app-btn-outline" onClick={closeDialog}>إغلاق</button>
  );

  return (
    <div className="dash">
      <div>
        <h1 className="dash-title">الإعدادات</h1>
        <p className="dash-sub">إدارة إعدادات حسابك وتفضيلات استخدام النظام</p>
      </div>

      <div className="st-layout">
        {/* القايمة الجانبية */}
        <aside className="card st-side">
          <h4>إعداداتك</h4>
          <nav className="st-nav">
            {SECTIONS.map(({ key, label, icon: Icon }) => (
              <button
                key={key}
                className={active === key ? "active" : ""}
                onClick={() => goTo(key)}
              >
                <Icon size={16} /> {label}
              </button>
            ))}
          </nav>
          <p className="st-side-note">تفضيلاتك مرتبطة بحسابك على بوابة الطالب.</p>
        </aside>

        {/* المحتوى */}
        <div className="st-content">
          <section className="card st-scroll" ref={(el) => (refs.current.account = el)}>
            <h2 className="st-title">إعدادات الحساب</h2>
            <p className="note">حدّث بيانات التواصل، وراجع بياناتك الجامعية الرسمية.</p>
          </section>

          <section className="card st-scroll" ref={(el) => (refs.current.security = el)}>
            <h2 className="st-title">الأمان وكلمة المرور</h2>
            <p className="note">استخدم كلمة مرور قوية لا تستخدمها في حساب آخر.</p>

            <form onSubmit={submit} noValidate>
              <PasswordField id="pw-current" label="كلمة المرور الحالية" value={form.current} onChange={set("current")} />
              <PasswordField id="pw-new" label="كلمة المرور الجديدة" value={form.next} onChange={set("next")} />
              <PasswordField id="pw-confirm" label="تأكيد كلمة المرور الجديدة" value={form.confirm} onChange={set("confirm")} />

              <p className="note">8 أحرف على الأقل، مع حروف كبيرة وصغيرة وأرقام ورمز.</p>

              {msg && <div className={msg.type === "error" ? "alert-error" : "alert-success"}>{msg.text}</div>}

              <div className="st-actions">
                <button type="submit" className="app-btn app-btn-accent" disabled={saving}>
                  {saving ? "جاري الحفظ..." : "تغيير كلمة المرور"}
                </button>
                <button type="button" className="app-btn app-btn-outline" onClick={checkMatch}>
                  تأكيد التطابق
                </button>
              </div>
            </form>
          </section>

          <section className="card st-scroll" ref={(el) => (refs.current.notifications = el)}>
            <h2 className="st-title">إعدادات الإشعارات</h2>
          </section>

          <section className="card st-scroll" ref={(el) => (refs.current.appearance = el)}>
            <h2 className="st-title">المظهر والعرض</h2>
          </section>

          <section className="card st-scroll" ref={(el) => (refs.current.help = el)}>
            <h2 className="st-title">المساعدة والدعم</h2>
            <div className="st-actions st-help">
              <button className="app-btn app-btn-outline" onClick={() => setDialog("faq")}>الأسئلة الشائعة</button>
              <button className="app-btn app-btn-outline" onClick={() => setDialog("support")}>التواصل مع الدعم الفني</button>
              <button className="app-btn app-btn-outline" onClick={() => setDialog("report")}>الإبلاغ عن مشكلة</button>
            </div>
          </section>
        </div>
      </div>

      <p className="dash-footer">جامعة الزقازيق · نظام الإرشاد الأكاديمي</p>

      {/* النوافذ */}
      {dialog === "faq" && (
        <Dialog title="الأسئلة الشائعة" onClose={closeDialog} actions={closeBtn}>
          <h4>كيف أعدّل بياناتي الأكاديمية؟</h4>
          <p>راجع شؤون الطلاب لتصحيح الرقم الجامعي أو المستوى أو بيانات الكلية والقسم. هذه البيانات غير قابلة للتعديل من الحساب.</p>
          <h4>متى تصلني تنبيهات الإرشاد؟</h4>
          <p>عند تفعيل القناة المناسبة في إعدادات الإشعارات، تصلك تنبيهات الرسائل ومواعيد الجلسات.</p>
        </Dialog>
      )}

      {dialog === "support" && (
        <Dialog
          title="التواصل مع الدعم الفني"
          onClose={closeDialog}
          actions={
            <>
              <button className="app-btn app-btn-accent" onClick={closeDialog}>فتح طلب دعم</button>
              {closeBtn}
            </>
          }
        >
          <h4>مركز تقنية الاتصالات والمعلومات</h4>
          <p>للمشكلات التقنية المتعلقة بالدخول أو استخدام البوابة، يمكنك إرسال طلب يوضح المشكلة. لا تُرسل كلمة مرورك.</p>
        </Dialog>
      )}

      {dialog === "report" && (
        <Dialog
          title="الإبلاغ عن مشكلة"
          onClose={closeDialog}
          actions={
            <>
              {!reportSent && (
                <button className="app-btn app-btn-accent" onClick={() => setReportSent(true)}>
                  إرسال الطلب
                </button>
              )}
              {closeBtn}
            </>
          }
        >
          <h4>تفاصيل الطلب</h4>
          {reportSent ? (
            <div className="alert-success">تم إرسال طلبك.</div>
          ) : (
            <textarea
              className="st-textarea"
              rows={3}
              value={report}
              onChange={(e) => setReport(e.target.value)}
              placeholder="لا تصلني إشعارات البريد الإلكتروني رغم تفعيلها في إعدادات الحساب."
            />
          )}
        </Dialog>
      )}
    </div>
  );
}

export default Settings;