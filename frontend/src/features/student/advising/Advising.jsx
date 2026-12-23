import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { CalendarDays, ChevronLeft } from "lucide-react";
import { Badge, InfoRow } from "../../../shared/components/Shared";
import { val } from "../../../shared/utils/format";
import { getStudentAdvising } from "./advisingService";
import "../../../shared/styles/Dashboard.css";
import "./Advising.css";

const STATUS_TYPE = { scheduled: "success", pending: "warning", completed: "muted", cancelled: "error" };

function Advising() {
  const [data, setData] = useState(null);
  useEffect(() => {
    getStudentAdvising()
      .then(setData)
      .catch(() => setData({}));
  }, []);

  const ADVISOR = data?.advisor ?? {};
  const UPCOMING = data?.upcoming?.[0];
  const PAST = data?.past?.[0];
  const HAS_MEETINGS = !data || Boolean(UPCOMING || PAST);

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
        <h2 className="adv-name">{val(ADVISOR.name)}</h2>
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
          {UPCOMING && (
          <section className="card">
            <h3 className="dash-head-solo">الاجتماعات القادمة</h3>
            <div className="adv-badge"><Badge type={STATUS_TYPE[UPCOMING.statusKey]}>{UPCOMING.status}</Badge></div>
            <InfoRow label="موضوع الاجتماع" value={UPCOMING.subject} />
            <InfoRow label="التاريخ" value={UPCOMING.date} />
            <InfoRow label="الوقت" value={UPCOMING.time} />
            <InfoRow label="طريقة الاجتماع" value={UPCOMING.type} />
            {UPCOMING.note && <p className="note">{UPCOMING.note}</p>}
            <div className="card-btn-row adv-left">
              <Link to="/advising/request" className="app-btn app-btn-outline">
                طلب موعد بديل <ChevronLeft size={14} />
              </Link>
            </div>
          </section>
          )}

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