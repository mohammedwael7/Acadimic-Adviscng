import { Link, useLocation } from "react-router-dom";
import { ChevronLeft } from "lucide-react";
import { Badge, InfoRow } from "../../../shared/components/Shared";
import { ADVISOR, REQUEST_DEFAULTS } from "./advisorData";
import "../../../shared/styles/Dashboard.css";
import "./Advising.css";

function MeetingSent() {
  const { state } = useLocation();
  const f = { ...REQUEST_DEFAULTS, ...Object.fromEntries(Object.entries(state ?? {}).filter(([, v]) => v)) };

  return (
    <div className="dash">
      <div>
        <h1 className="dash-title">تم إرسال طلب الاجتماع</h1>
        <p className="dash-sub">بانتظار تأكيد المرشد</p>
      </div>

      <section className="card">
        <h3 className="dash-head-solo">تم إرسال طلبك بنجاح</h3>
        <div className="adv-badge"><Badge type="warning">بانتظار التأكيد</Badge></div>
        <InfoRow label="المرشد" value={ADVISOR.name} />
        <InfoRow label="التاريخ والوقت" value={f.datetime} />
        <InfoRow label="السبب" value={f.reason} />
        <p className="note">سيصلك إشعار بعد مراجعة المرشد. لا يعتبر الموعد مؤكدًا حتى تظهر حالة «مؤكد».</p>
        <div className="card-btn-row adv-left">
          <Link to="/notifications" className="app-btn app-btn-outline">
            عرض الإشعارات <ChevronLeft size={14} />
          </Link>
        </div>
      </section>

      <p className="dash-footer">جامعة الزقازيق · نظام الإرشاد الأكاديمي</p>
    </div>
  );
}

export default MeetingSent;