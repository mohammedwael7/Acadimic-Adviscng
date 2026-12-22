import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { ChevronLeft } from "lucide-react";
import { InfoRow } from "../components/common/Shared";
import { ADVISOR, REQUEST_DEFAULTS } from "./advisorData";
import "./Dashboard.css";
import "./Advising.css";

const FIELDS = [
  { key: "reason", label: "سبب الاجتماع" },
  { key: "datetime", label: "التاريخ والوقت" },
  { key: "mode", label: "طريقة الاجتماع" },
  { key: "notes", label: "ملاحظات للمرشد · اختياري" },
];

function MeetingRequest() {
  const navigate = useNavigate();
  const [form, setForm] = useState({ reason: "", datetime: "", mode: "", notes: "" });

  const submit = (e) => {
    e.preventDefault();
    navigate("/advising/sent", { state: form }); // شكل فقط، مفيش إرسال للباك
  };

  return (
    <div className="dash">
      <div>
        <h1 className="dash-title">طلب اجتماع إرشادي</h1>
        <p className="dash-sub">اختر الموعد المناسب وسبب الاجتماع</p>
      </div>

      <form className="card" onSubmit={submit}>
        <h3 className="dash-head-solo">بيانات الاجتماع</h3>
        <InfoRow label="المرشد" value={ADVISOR.name} />

        {FIELDS.map(({ key, label }) => (
          <div className="adv-field" key={key}>
            <label>{label}</label>
            <input
              value={form[key]}
              placeholder={REQUEST_DEFAULTS[key]}
              onChange={(e) => setForm({ ...form, [key]: e.target.value })}
            />
          </div>
        ))}

        <p className="note">مدة الاجتماع 30 دقيقة. هذا طلب موعد، ويصبح مؤكدًا بعد موافقة المرشد.</p>

        <div className="adv-form-actions">
          <button type="submit" className="app-btn app-btn-accent">
            إرسال طلب الاجتماع <ChevronLeft size={14} />
          </button>
          <Link to="/advising" className="app-btn app-btn-outline">
            إلغاء <ChevronLeft size={14} />
          </Link>
        </div>
      </form>

      <p className="dash-footer">جامعة الزقازيق · نظام الإرشاد الأكاديمي</p>
    </div>
  );
}

export default MeetingRequest;