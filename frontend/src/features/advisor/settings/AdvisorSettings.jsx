import { useEffect, useState } from "react";
import { User, ShieldCheck, Bell, SlidersHorizontal } from "lucide-react";
import { getAdvisorProfile, saveAdvisorProfile } from "./advisorSettingsService";
import "../../../shared/styles/Dashboard.css";
import "./AdvisorSettings.css";

/* شكل البيانات المتوقعة من الباك (أسماء افتراضية):
{ name, title, faculty, department, email, phone }
*/

const SECTIONS = [
  { key: "profile", label: "الحساب الشخصي", icon: User },
  { key: "security", label: "الأمان وتسجيل الدخول", icon: ShieldCheck },
  { key: "notifications", label: "الإشعارات", icon: Bell },
  { key: "preferences", label: "التفضيلات", icon: SlidersHorizontal },
];

function ReadField({ id, label, value }) {
  return (
    <div className="as-field">
      <label htmlFor={id}>{label}</label>
      <input id={id} readOnly tabIndex={-1} value={value ?? ""} />
    </div>
  );
}

function AdvisorSettings() {
  const [section, setSection] = useState("profile");
  const [data, setData] = useState(null);
  const [phone, setPhone] = useState("");
  const [saving, setSaving] = useState(false);
  const [msg, setMsg] = useState(null);

  useEffect(() => {
    getAdvisorProfile()
      .then((d) => {
        setData(d);
        setPhone(d.phone ?? "");
      })
      .catch(() => setData(null));
  }, []);

  const saved = data?.phone ?? "";
  const changed = phone !== saved;
  const initial = (data?.name ?? "").replace(/^د\.\s*/, "").charAt(0);

  const save = async (e) => {
    e.preventDefault();
    try {
      setSaving(true);
      setMsg(null);
      await saveAdvisorProfile({ phone });
      setData({ ...data, phone });
      setMsg({ type: "success", text: "تم حفظ التغييرات." });
    } catch (err) {
      setMsg({ type: "error", text: err.response?.data?.message || "تعذر حفظ التغييرات" });
    } finally {
      setSaving(false);
    }
  };

  const cancel = () => {
    setPhone(saved);
    setMsg(null);
  };

  const current = SECTIONS.find((s) => s.key === section);

  return (
    <div className="dash">
      <div>
        <h1 className="dash-title">الإعدادات</h1>
        <p className="dash-sub">إدارة حسابك وتفضيلات استخدام النظام</p>
      </div>

      <div className="as-layout">
        <aside className="card as-side">
          <h4>أقسام الإعدادات</h4>
          <nav className="as-nav">
            {SECTIONS.map(({ key, label, icon: Icon }) => (
              <button
                key={key}
                className={section === key ? "active" : ""}
                onClick={() => setSection(key)}
              >
                <Icon size={16} /> {label}
              </button>
            ))}
          </nav>
        </aside>

        <section className="card as-content">
          {section !== "profile" ? (
            <h2 className="as-title">{current.label}</h2>
          ) : (
            <form onSubmit={save} noValidate>
              <h2 className="as-title">الحساب الشخصي</h2>
              <p className="as-sub">راجع بيانات ملفك الجامعي ومعلومات التواصل.</p>

              <div className="as-who">
                <span className="as-avatar">{initial}</span>
                <strong>{data?.name ?? ""}</strong>
              </div>

              <div className="as-group-head">
                <h3>البيانات الجامعية</h3>
                <span className="as-readonly-badge">للقراءة فقط</span>
              </div>

              <div className="as-grid">
                <ReadField id="as-name" label="الاسم الكامل" value={data?.name} />
                <ReadField id="as-title" label="الدرجة الأكاديمية" value={data?.title} />
                <ReadField id="as-faculty" label="الكلية" value={data?.faculty} />
                <ReadField id="as-dept" label="القسم" value={data?.department} />
                <ReadField id="as-email" label="البريد الجامعي" value={data?.email} />
              </div>

              <div className="as-divider" />

              <h3 className="as-group-title">معلومات التواصل</h3>
              <div className="as-field as-phone">
                <label htmlFor="as-phone">رقم التواصل</label>
                <input
                  id="as-phone"
                  inputMode="numeric"
                  placeholder="أدخل رقم الهاتف"
                  value={phone}
                  onChange={(e) => {
                    setPhone(e.target.value.replace(/\D/g, ""));
                    setMsg(null);
                  }}
                />
                <small>{saved ? "اختياري." : "اختياري، لم يتم إضافة رقم تواصل بعد."}</small>
              </div>

              <div className="as-divider" />

              {msg && (
                <div className={msg.type === "error" ? "alert-error" : "alert-success"}>{msg.text}</div>
              )}

              <div className="as-actions">
                <button type="submit" className="app-btn app-btn-accent" disabled={saving || !data || !changed}>
                  {saving ? "جاري الحفظ..." : "حفظ التغييرات"}
                </button>
                <button type="button" className="app-btn app-btn-outline" onClick={cancel} disabled={saving || !changed}>
                  إلغاء
                </button>
              </div>
            </form>
          )}
        </section>
      </div>
    </div>
  );
}

export default AdvisorSettings;