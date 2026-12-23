import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { ChevronLeft } from "lucide-react";
import { InfoRow } from "../../../shared/components/Shared";
import { REQUEST_DEFAULTS } from "./advisorData";
import { getStudentAdvising, requestMeeting } from "./advisingService";
import "../../../shared/styles/Dashboard.css";
import "./Advising.css";

const FIELDS = [
  { key: "reason", label: "سبب الاجتماع" },
  { key: "datetime", label: "التاريخ والوقت", type: "datetime-local" },
  { key: "mode", label: "طريقة الاجتماع", options: ["حضوري", "عن بعد"] },
  { key: "notes", label: "ملاحظات للمرشد · اختياري" },
];

function MeetingRequest() {
  const navigate = useNavigate();
  const [form, setForm] = useState({ reason: "", datetime: "", mode: "حضوري", notes: "" });
  const [advisor, setAdvisor] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    getStudentAdvising()
      .then((d) => setAdvisor(d?.advisor?.name ?? ""))
      .catch(() => setAdvisor(""));
  }, []);

  const submit = async (e) => {
    e.preventDefault();
    const [date, time] = form.datetime.split("T");
    setBusy(true);
    setError("");
    try {
      await requestMeeting({ reason: form.reason, date, time, mode: form.mode, notes: form.notes });
      const when = new Date(form.datetime).toLocaleString("ar-EG-u-nu-latn", { day: "numeric", month: "long", year: "numeric", hour: "2-digit", minute: "2-digit" });
      navigate("/advising/sent", { state: { ...form, datetime: when } });
    } catch (err) {
      setError(err.response?.data?.message || "تعذر إرسال الطلب");
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="dash">
      <div>
        <h1 className="dash-title">طلب اجتماع إرشادي</h1>
        <p className="dash-sub">اختر الموعد المناسب وسبب الاجتماع</p>
      </div>

      <form className="card" onSubmit={submit}>
        <h3 className="dash-head-solo">بيانات الاجتماع</h3>
        <InfoRow label="المرشد" value={advisor} />

        {FIELDS.map(({ key, label, type, options }) => (
          <div className="adv-field" key={key}>
            <label htmlFor={`mr-${key}`}>{label}</label>
            {options ? (
              <select id={`mr-${key}`} value={form[key]} onChange={(e) => setForm({ ...form, [key]: e.target.value })}>
                {options.map((o) => (
                  <option key={o} value={o}>{o}</option>
                ))}
              </select>
            ) : (
              <input
                id={`mr-${key}`}
                type={type ?? "text"}
                value={form[key]}
                placeholder={REQUEST_DEFAULTS[key]}
                onChange={(e) => setForm({ ...form, [key]: e.target.value })}
              />
            )}
          </div>
        ))}
        {error && <p className="alert-error">{error}</p>}

        <p className="note">مدة الاجتماع 30 دقيقة. هذا طلب موعد، ويصبح مؤكدًا بعد موافقة المرشد.</p>

        <div className="adv-form-actions">
          <button type="submit" className="app-btn app-btn-accent" disabled={busy}>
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