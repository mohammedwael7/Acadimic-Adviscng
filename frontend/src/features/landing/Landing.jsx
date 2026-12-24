import { useState } from "react";
import { LogIn } from "lucide-react";
import FeaturePreview from "./FeaturePreview";
import HoursArch from "./HoursArch";
import { FEATURES } from "./features";
import { useAuth } from "../auth/AuthContext";
import { homeOf } from "../../app/routes/portals";
import Footer from "../../shared/components/Footer";
import { Badge, Button, Tabs } from "../../shared/ui";
import logo from "../../assets/logo2.png";
import background from "../../assets/background.jpg";
import "./Landing.css";

const GOAL =
  "هدفنا أن يعرف كل طالب أين يقف في دراسته، وما المقرر التالي، ومن يسأل. وأن يرى كل مرشد مبكرًا من يحتاج إلى مساعدته.";

const ROLES = [
  {
    name: "الطالب",
    text: "طلاب كلية العلوم من المستوى الأول حتى التخرج، في شعبتي الرياضيات والعلوم.",
    to: "/login",
    action: "دخول الطالب",
  },
  {
    name: "المرشد الأكاديمي",
    text: "عضو هيئة التدريس الذي يتابع الطلاب المسندين إليه ويلتقي بهم ويضع خطط التحسين.",
    to: "/advisor/login",
    action: "دخول المرشد",
  },
  { name: "المنسق ومدير النظام", text: "التنسيق الأكاديمي وإدارة النظام بالكامل.", later: true },
];

const VIEWERS = [
  { key: "student", text: "للطالب" },
  { key: "advisor", text: "للمرشد" },
];

function Features() {
  const [viewer, setViewer] = useState("student");
  const [open, setOpen] = useState(FEATURES.student[0].id);

  const showViewer = (key) => {
    setViewer(key);
    setOpen(FEATURES[key][0].id);
  };

  /** On a phone the preview that closes above moves the pressed button, so it is brought back into view. */
  const show = (id, button) => {
    setOpen(id);
    requestAnimationFrame(() => button.scrollIntoView({ block: "nearest" }));
  };

  return (
    <section id="features" className="landing-section landing-features" aria-labelledby="features-title">
      <div className="landing-width">
        <div className="landing-features-head">
          <h2 id="features-title">ماذا تجد داخل النظام؟</h2>
          <Tabs items={VIEWERS} value={viewer} onChange={showViewer} label="مميزات النظام حسب المستخدم" />
        </div>
        {/* The open preview follows its button. On a wide screen the grid moves it beside the list. */}
        <div className="landing-explorer" key={viewer}>
          {FEATURES[viewer].map(({ id, icon: Icon, title, text }) => (
            <div key={id} className="landing-feature">
              <button type="button" aria-expanded={open === id} onClick={(e) => show(id, e.currentTarget)}>
                <span className="tile-icon">
                  <Icon size={20} />
                </span>
                <span>
                  <strong>{title}</strong>
                  <span>{text}</span>
                </span>
              </button>
              {open === id && <FeaturePreview id={id} />}
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}

/** The public first page: what the system is for, who uses it, what it does, and the way in. */
function Landing() {
  const { user } = useAuth();
  const entry = user
    ? { to: homeOf(user.role), text: "الدخول إلى حسابك" }
    : { to: "/login", text: "تسجيل الدخول" };

  return (
    <div className="landing">
      <header className="landing-header">
        <div className="landing-width">
          <div className="landing-brand">
            <img src={logo} alt="" />
            <div>
              <strong>جامعة الزقازيق</strong>
              <p>نظام الإرشاد الأكاديمي</p>
            </div>
          </div>
          <nav aria-label="أقسام الصفحة">
            <a href="#goal">الهدف</a>
            <a href="#roles">المستخدمون</a>
            <a href="#features">المميزات</a>
          </nav>
          <Button variant="accent" to={entry.to} icon={LogIn}>
            {entry.text}
          </Button>
        </div>
      </header>

      <main>
        <section className="landing-hero">
          <div className="landing-width">
            <div className="landing-hero-text">
              <h1>كل ساعة تدرسها تقرّبك من التخرج</h1>
              <p>
                نظام الإرشاد الأكاديمي لكلية العلوم يجمع خطتك الدراسية وتسجيلك ونتائجك ومرشدك في مكان واحد،
                وفق اللائحة الأكاديمية للكلية.
              </p>
              <div className="landing-hero-actions">
                <Button variant="accent" to={entry.to} icon={LogIn}>
                  {entry.text}
                </Button>
                <a className="btn landing-btn-ghost" href="#features">
                  استعرض المميزات
                </a>
              </div>
            </div>
            <HoursArch />
          </div>
        </section>

        <section id="goal" className="landing-section landing-goal" aria-label="هدف النظام">
          <p className="landing-width">
            {GOAL.split(" ").map((word, i) => (
              <span key={i} style={{ "--word": i }}>
                {word}{" "}
              </span>
            ))}
          </p>
        </section>

        <section id="roles" className="landing-section landing-roles" aria-labelledby="roles-title">
          <div className="landing-width">
            <h2 id="roles-title">لمن هذا النظام؟</h2>
            <ul>
              {ROLES.map(({ name, text, to, action, later }) => (
                <li key={name} className={later ? "is-later" : undefined}>
                  <h3>{name}</h3>
                  <p>{text}</p>
                  {later ? (
                    <Badge text="المرحلة الثانية" />
                  ) : (
                    <Button to={to} arrow>
                      {action}
                    </Button>
                  )}
                </li>
              ))}
            </ul>
          </div>
        </section>

        <Features />

        <section className="landing-end" style={{ "--photo": `url(${background})` }}>
          <div className="landing-width">
            <h2>ابدأ من حيث توقفت</h2>
            <p>يدخل الطالب بالرقم القومي وكود الطالب، ويدخل المرشد ببريده الجامعي.</p>
            <Button variant="accent" to={entry.to} icon={LogIn}>
              {entry.text}
            </Button>
          </div>
        </section>
      </main>
      <Footer />
    </div>
  );
}

export default Landing;
