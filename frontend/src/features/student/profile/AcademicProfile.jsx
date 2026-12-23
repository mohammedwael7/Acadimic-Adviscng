import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { User, ChevronLeft } from "lucide-react";
import { Badge, InfoRow } from "../../../shared/components/Shared";
import { val } from "../../../shared/utils/format";
import { getProfile, updateContact } from "./profileService";
import "../../../shared/styles/Dashboard.css";
import "./AcademicProfile.css";

/* شكل البيانات المتوقعة (أسماء افتراضية):
{
  profile: { name, universityCode, nationalId, universityEmail, phone },
  academic: { faculty, department, program, level, advisor,
              status: { label, type }, gpa, earnedHours, totalHours }
}
*/

function AcademicProfile() {
  const [data, setData] = useState(null);
  const [editing, setEditing] = useState(false);
  const [phone, setPhone] = useState("");
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");

  useEffect(() => {
    getProfile()
      .then(setData)
      .catch(() => setData(null));
  }, []);

  const p = data?.profile;
  const a = data?.academic;

  const startEdit = () => {
    setPhone(p?.phone ?? "");
    setError("");
    setEditing(true);
  };

  const handleSave = async () => {
    try {
      setSaving(true);
      setError("");
      await updateContact({ phone });
      setData({ ...data, profile: { ...p, phone } });
      setEditing(false);
    } catch (err) {
      setError(err.response?.data?.message || "تعذر حفظ البيانات");
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="dash">
      <div>
        <h1 className="dash-title">الملف الأكاديمي</h1>
        <p className="dash-sub">بياناتك الجامعية ومعلومات التواصل</p>
      </div>

      {/* البيانات الشخصية */}
      <section className="card">
        <h3 className="dash-head-solo">البيانات الشخصية</h3>

        <div className="profile-id">
          <div className="profile-avatar"><User size={28} /></div>
          <h2>{p?.name || "اسم الطالب"}</h2>
        </div>

        <InfoRow label="الاسم" value={val(p?.name)} />
        <InfoRow label="الكود الجامعي" value={val(p?.universityCode)} />
        <InfoRow label="الرقم القومي" value={val(p?.nationalId)} />
        <InfoRow label="البريد الجامعي" value={val(p?.universityEmail)} />
        <InfoRow label="رقم التواصل">
          {editing ? (
            <input
              className="profile-input"
              inputMode="numeric"
              value={phone}
              onChange={(e) => setPhone(e.target.value.replace(/\D/g, ""))}
            />
          ) : (
            val(p?.phone)
          )}
        </InfoRow>

        <p className="note">
          يسمح بتعديل رقم التواصل والبريد البديل فقط. البيانات الأكاديمية تحدّث بواسطة شؤون الطلاب.
        </p>

        {error && <div className="alert-error">{error}</div>}

        <div className="card-btn-row profile-actions">
          {editing ? (
            <>
              <button className="app-btn app-btn-outline" onClick={() => setEditing(false)} disabled={saving}>
                إلغاء
              </button>
              <button className="app-btn app-btn-accent" onClick={handleSave} disabled={saving}>
                {saving ? "جاري الحفظ..." : "حفظ"}
              </button>
            </>
          ) : (
            <button className="app-btn app-btn-outline" onClick={startEdit}>
              تعديل بيانات التواصل <ChevronLeft size={14} />
            </button>
          )}
        </div>
      </section>

      {/* البيانات الأكاديمية */}
      <section className="card">
        <div className="dash-head">
          <h3>البيانات الأكاديمية</h3>
          <div className="profile-badge-slot">
            {a?.status?.label && <Badge type={a.status.type}>{a.status.label}</Badge>}
          </div>
        </div>

        <InfoRow label="الكلية" value={val(a?.faculty)} />
        <InfoRow label="القسم" value={val(a?.department)} />
        <InfoRow label="البرنامج" value={val(a?.program)} />
        <InfoRow label="المستوى" value={val(a?.level)} />
        <InfoRow label="المرشد الأكاديمي" value={val(a?.advisor)} />
        <InfoRow label="الحالة الأكاديمية" value={val(a?.status?.label)} />
        <InfoRow label="المعدل التراكمي" value={a ? `${val(a.gpa)} / 4.00` : ""} />
        <InfoRow
          label="الساعات المكتسبة"
          value={a ? `${val(a.earnedHours)} من ${val(a.totalHours)} ساعة` : ""}
        />

        <div className="card-btn-row">
          <Link to="/advising" className="app-btn app-btn-accent">
            التواصل مع المرشد <ChevronLeft size={14} />
          </Link>
        </div>
      </section>

      <p className="dash-footer">جامعة الزقازيق · نظام الإرشاد الأكاديمي</p>
    </div>
  );
}

export default AcademicProfile;