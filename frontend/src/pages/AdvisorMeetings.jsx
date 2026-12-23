import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { Plus, Search } from "lucide-react";
import { Badge } from "../components/common/Shared";
import MeetingBadge from "../components/advisor/MeetingBadge";
import { ScheduleDialog } from "../components/advisor/MeetingDialogs";
import { getAdvisorMeetings, scheduleMeeting } from "../services/advisorMeetingsService";
import "./Dashboard.css";
import "./AdvisorMeetings.css";

/* شكل البيانات المتوقعة من الباك (أسماء افتراضية):
{
  meetings: [{
    id, student, studentCode, program, date, time, type,
    status: "scheduled" | "pending" | "completed" | "cancelled", statusLabel
  }]
}
*/

const TABS = [
  { key: "scheduled", label: "القادمة" },
  { key: "pending", label: "طلبات معلقة" },
  { key: "completed", label: "المكتملة" },
  { key: "cancelled", label: "الملغاة" },
];

function AdvisorMeetings() {
  const [data, setData] = useState(null);
  const [tab, setTab] = useState("scheduled");
  const [query, setQuery] = useState("");
  const [adding, setAdding] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  const load = () =>
    getAdvisorMeetings()
      .then(setData)
      .catch(() => setData(null));

  useEffect(() => {
    load();
  }, []);

  const meetings = data?.meetings ?? [];
  const pendingCount = meetings.filter((m) => m.status === "pending").length;

  const q = query.trim().toLowerCase();
  const visible = meetings.filter(
    (m) =>
      m.status === tab &&
      (!q || m.student?.toLowerCase().includes(q) || String(m.studentCode ?? "").includes(q))
  );
  const rows = data ? visible : [undefined, undefined]; // صفين هيكليين قبل وصول البيانات

  const handleSchedule = async (payload) => {
    try {
      setBusy(true);
      setError("");
      await scheduleMeeting(payload);
      await load();
      setTab("scheduled");
      setAdding(false);
    } catch (err) {
      setError(err.response?.data?.message || "تعذر جدولة اللقاء");
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="dash">
      <div className="am-title-row">
        <div>
          <h1 className="dash-title">اللقاءات والملاحظات</h1>
          <p className="dash-sub">إدارة مواعيد الإرشاد وتوثيق ملاحظات اللقاءات للطلاب المسندين.</p>
        </div>
        <button
          className="app-btn app-btn-accent am-add"
          onClick={() => {
            setError("");
            setAdding(true);
          }}
        >
          <Plus size={14} /> إضافة موعد
        </button>
      </div>

      <section className="card">
        <div className="dash-head">
          <h3>جدول اللقاءات الإرشادية</h3>
          {data && (
            <Badge type="info">
              <i className="dot am-dot" /> {visible.length} مواعيد في العرض
            </Badge>
          )}
        </div>

        <div className="am-tabs" role="tablist">
          {TABS.map((t) => (
            <button
              key={t.key}
              role="tab"
              aria-selected={tab === t.key}
              className={tab === t.key ? "active" : ""}
              onClick={() => setTab(t.key)}
            >
              {t.label}
              {t.key === "pending" && data ? ` (${pendingCount})` : ""}
            </button>
          ))}
        </div>

        <div className="am-search">
          <Search size={16} />
          <input
            type="text"
            placeholder="ابحث باسم الطالب أو الرقم الجامعي..."
            value={query}
            onChange={(e) => setQuery(e.target.value)}
          />
        </div>

        <div className="table-wrap">
          <table className="courses-table am-table">
            <thead>
              <tr>
                <th>الطالب</th>
                <th>الرقم الجامعي</th>
                <th>التاريخ</th>
                <th>الوقت</th>
                <th>نوع اللقاء</th>
                <th>الحالة</th>
                <th>الإجراء</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((m, i) => (
                <tr key={m?.id ?? i}>
                  <td>{m?.student ?? ""}</td>
                  <td>{m?.studentCode ?? ""}</td>
                  <td>{m?.date ?? ""}</td>
                  <td>{m?.time ?? ""}</td>
                  <td>{m?.type ?? ""}</td>
                  <td>
                    {m && <MeetingBadge status={m.status} label={m.statusLabel} dot={m.status !== "scheduled"} />}
                  </td>
                  <td>
                    {m && m.status !== "cancelled" && (
                      <Link to={`/advisor/meetings/${m.id}`} className="am-link">
                        عرض اللقاء
                      </Link>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      {adding && (
        <ScheduleDialog
          onSave={handleSchedule}
          onClose={() => setAdding(false)}
          busy={busy}
          error={error}
        />
      )}
    </div>
  );
}

export default AdvisorMeetings;