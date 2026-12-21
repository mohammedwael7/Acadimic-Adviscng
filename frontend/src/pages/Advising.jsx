import { Link } from "react-router-dom";
import { CalendarDays, ChevronLeft } from "lucide-react";
import { Badge, InfoRow } from "../components/common/Shared";
import mock from "../data/backendData.json"; // عدّلي المسار حسب مكان الملف عندك
import "./Dashboard.css";
import "./Advising.css";

// ---------- قراءة الداتا من الـ JSON (بدون تعديل في الملف نفسه) ----------
const { profile, advising } = mock.portal;

const STATUS_AR = {
  Scheduled: "مجدول",
  Completed: "مكتمل",
  Cancelled: "ملغي",
  Pending: "قيد المراجعة",
};

const TZ = "Africa/Cairo";

const fmtDate = (iso) =>
  new Intl.DateTimeFormat("ar-EG", { dateStyle: "full", timeZone: TZ }).format(new Date(iso));

const fmtTime = (iso) =>
  new Intl.DateTimeFormat("ar-EG", {
    hour: "numeric",
    minute: "2-digit",
    hour12: true,
    timeZone: TZ,
  }).format(new Date(iso));

const noteFor = (meetingId) =>
  advising.notes.find((n) => n.meetingId === meetingId && n.isVisibleToStudent)?.noteText ?? "";

const adv = profile.advisor;
const lastMeeting = advising.meetings.find((m) => m.advisorId === adv.advisorId);

const ADVISOR = {
  name: adv.nameAr,
  role: "مرشد اكاديمي - قسم علوم الحاسب",
  email: mock.demoCredentials.advisor.email, // الإيميل موجود هناك فقط
  officeHours: "غير محدد", // غير موجودة في الـ JSON
  office: lastMeeting?.location ?? "غير محدد",
};

const upcomingRaw = advising.meetings
  .filter((m) => m.status === "Scheduled")
  .sort((a, b) => new Date(a.scheduledAt) - new Date(b.scheduledAt))[0];

const pastRaw = advising.meetings
  .filter((m) => m.status === "Completed")
  .sort((a, b) => new Date(b.scheduledAt) - new Date(a.scheduledAt))[0];

const UPCOMING = upcomingRaw
  ? {
      status: STATUS_AR[upcomingRaw.status] ?? upcomingRaw.status,
      subject: upcomingRaw.purpose,
      date: fmtDate(upcomingRaw.scheduledAt),
      time: fmtTime(upcomingRaw.scheduledAt),
      place: upcomingRaw.location,
      note: noteFor(upcomingRaw.meetingId),
    }
  : null;

const PAST = pastRaw
  ? {
      status: STATUS_AR[pastRaw.status] ?? pastRaw.status,
      subject: pastRaw.purpose,
      date: fmtDate(pastRaw.scheduledAt),
      note: noteFor(pastRaw.meetingId),
    }
  : null;

const HAS_MEETINGS = Boolean(UPCOMING);

// ---------- الصفحة ----------
function Advising() {
  return (
    <div className="dash">
      <div>
        <h1 className="dash-title">المرشد الاكاديمي</h1>
        <p className="dash-sub">
          {HAS_MEETINGS ? "تواصل مع مرشدك وخطط لخطواتك القادمة" : "لا توجد اجتماعات قادمة"}
        </p>
      </div>

      <section className="card">
        <h3 className="dash-head-solo">مرشدك الأكاديمي</h3>
        <h2 className="adv-name">{ADVISOR.name}</h2>
        <p className="adv-role">{ADVISOR.role}</p>
        <InfoRow label="البريد الجامعي" value={ADVISOR.email} />
        <InfoRow label="الساعات المكتبية" value={ADVISOR.officeHours} />
        <InfoRow label="المكتب" value={ADVISOR.office} />
        <div className="card-btn-row adv-left">
          <Link to="/advising/request" className="app-btn app-btn-accent">
            طلب اجتماع إرشادي <ChevronLeft size={14} />
          </Link>
        </div>
      </section>

      {HAS_MEETINGS ? (
        <>
          <section className="card">
            <h3 className="dash-head-solo">الاجتماعات القادمة</h3>
            <div className="adv-badge"><Badge type="success">{UPCOMING.status}</Badge></div>
            <InfoRow label="موضوع الاجتماع" value={UPCOMING.subject} />
            <InfoRow label="التاريخ" value={UPCOMING.date} />
            <InfoRow label="الوقت" value={UPCOMING.time} />
            <InfoRow label="المكان" value={UPCOMING.place} />
            {UPCOMING.note && <p className="note">{UPCOMING.note}</p>}
            <div className="card-btn-row adv-left">
              <Link to="/advising/request" className="app-btn app-btn-outline">
                طلب موعد بديل <ChevronLeft size={14} />
              </Link>
            </div>
          </section>

          {PAST && (
            <section className="card">
              <h3 className="dash-head-solo">الاجتماعات السابقة</h3>
              <div className="adv-badge"><Badge type="muted">{PAST.status}</Badge></div>
              <InfoRow label="التاريخ" value={PAST.date} />
              <InfoRow label="الموضوع" value={PAST.subject} />
              {PAST.note && <p className="note">{PAST.note}</p>}
            </section>
          )}
        </>
      ) : (
        <div className="empty-box adv-empty">
          <span className="empty-icon"><CalendarDays size={22} /></span>
          <strong>لا توجد اجتماعات مجدولة</strong>
          <p>يمكنك طلب موعد مناسب مع مرشدك الأكاديمي.</p>
          <Link to="/advising/request" className="app-btn app-btn-outline">
            طلب اجتماع <ChevronLeft size={14} />
          </Link>
        </div>
      )}

      <p className="dash-footer">جامعة الزقازيق · نظام الإرشاد الأكاديمي</p>
    </div>
  );
}

export default Advising;