import { useState } from "react";
import { Link } from "react-router-dom";
import { Lock, Search, ArrowRight } from "lucide-react";
import Footer from "../../shared/components/Footer";
import { getStudentCode } from "./authService";
import { levelName } from "../../shared/utils/format";
import logo from "../../assets/logo.jpg";
import "./GetCode.css";

const ROWS = [
  { label: "الاسم", key: "name" },
  { label: "الرقم القومي", key: "nationalId" },
  { label: "الكود", key: "studentCode" },
  { label: "الكلية", key: "faculty" },
  { label: "المستوى", key: "level", show: levelName },
  { label: "القسم / الشعبة", key: "department" },
  { label: "النوع", key: "gender", show: (g) => ({ Male: "ذكر", Female: "أنثى" })[g] },
  { label: "الجنسية", key: "nationality" },
];

function GetCode() {
  const [nationalId, setNationalId] = useState("");
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(false);
  const [student, setStudent] = useState(null);

  const handleChange = (e) => {
    setNationalId(e.target.value.replace(/\D/g, "").slice(0, 14));
    setError("");
  };

  const handleSearch = async (e) => {
    e.preventDefault();
    if (!/^\d{14}$/.test(nationalId)) {
      setError("الرقم القومي يجب أن يتكون من 14 رقمًا");
      return;
    }

    try {
      setLoading(true);
      setStudent(await getStudentCode(nationalId));
    } catch (err) {
      setStudent(null);
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="auth-page">
      <div className="getcode-main">
        <header className="getcode-header">
          <img src={logo} alt="جامعة الزقازيق" className="getcode-logo" />
          <Link to="/login" className="getcode-back">
            <ArrowRight size={16} /> رجوع لتسجيل الدخول
          </Link>
        </header>

        <section className="getcode-card">
          <h3 className="getcode-title">الحصول على الكود الجامعي</h3>
          <form className="getcode-form" onSubmit={handleSearch} noValidate>
            <label htmlFor="searchId" className="getcode-label">
              ابحث بالرقم القومي
            </label>
            <div className="getcode-input-wrap">
              <div className="field-box">
                <Lock size={16} className="field-icon" />
                <input
                  id="searchId"
                  type="text"
                  inputMode="numeric"
                  placeholder="ادخل الرقم القومي"
                  className={`field-input ${error ? "has-error" : ""}`}
                  value={nationalId}
                  onChange={handleChange}
                />
              </div>
              {error && <span className="field-error">{error}</span>}
            </div>
            <button type="submit" className="btn btn-accent getcode-btn" disabled={loading}>
              <Search size={16} /> {loading ? "..." : "بحث"}
            </button>
          </form>
        </section>

        {student && (
          <section className="student-table">
            <div className="student-table-head">بيانات الطالب</div>
            {ROWS.filter((row) => student[row.key] != null).map((row) => (
              <div className="student-row" key={row.key}>
                <div className="student-row-label">{row.label}</div>
                <div className="student-row-value">
                  {row.show ? row.show(student[row.key]) : student[row.key]}
                </div>
              </div>
            ))}
          </section>
        )}
      </div>
      <Footer />
    </div>
  );
}

export default GetCode;
