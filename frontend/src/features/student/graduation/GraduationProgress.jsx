import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { ChevronLeft } from "lucide-react";
import { Badge, InfoRow } from "../../../shared/components/Shared";
import { val } from "../../../shared/utils/format";
import { getGraduationProgress } from "./graduationService";
import "../../../shared/styles/Dashboard.css";
import "./GraduationProgress.css";

/* شكل البيانات المتوقعة (أسماء افتراضية):
{
  programName,
  overall: { total, earned, remaining, percent, status: { label, type } },
  requirements: {
    university: { done, total }, college: { done, total },
    major: { done, total }, project: { done, total }
  },
  nextStep: { text, note }
}
*/

const REQ_ROWS = [
  { key: "university", label: "متطلبات الجامعة" },
  { key: "college", label: "متطلبات الكلية" },
  { key: "major", label: "متطلبات التخصص" },
  { key: "project", label: "مشروع التخرج" },
];

function reqNote(r) {
  if (!r) return "";
  const base = `${r.done} / ${r.total} ساعة`;
  if (r.done >= r.total) return `${base} · مكتمل`;
  if (r.done === 0) return `${base} · لم يبدأ`;
  return `${base} · متبقي ${r.total - r.done}`;
}

function GraduationProgress() {
  const [data, setData] = useState(null);

  useEffect(() => {
    getGraduationProgress()
      .then(setData)
      .catch(() => setData(null));
  }, []);

  const o = data?.overall;
  const percent = o?.percent ?? 0;

  return (
    <div className="dash">
      <div>
        <h1 className="dash-title">التقدم نحو التخرج</h1>
        <p className="dash-sub">
          متابعة استيفاء متطلبات برنامج {val(data?.programName)}
        </p>
      </div>

      {/* تقدمك نحو استكمال البرنامج */}
      <section className="card">
        <h3 className="dash-head-solo">تقدمك نحو استكمال البرنامج</h3>

        <div className="gp-badge-slot">
            <Badge type={o?.status?.type ?? "info"}>
                 {o?.status?.label ?? "قيد التقدم"}
            </Badge>
          </div>
        <p className="gp-big">
          {o ? `${val(o.earned)} / ${val(o.total)} ساعة معتمدة · ${val(o.percent)}%` : ""}
        </p>

        <div className="progress gp-progress">
          <div className="progress-fill" style={{ width: `${percent}%` }} />
        </div>

        <InfoRow label="إجمالي المطلوب" value={o ? `${val(o.total)} ساعة` : ""} />
        <InfoRow label="المكتسب" value={o ? `${val(o.earned)} ساعة` : ""} />
        <InfoRow label="المتبقي" value={o ? `${val(o.remaining)} ساعة` : ""} />
      </section>

      {/* تفصيل متطلبات التخرج */}
      <section className="card">
        <h3 className="dash-head-solo">تفصيل متطلبات التخرج</h3>
        {REQ_ROWS.map(({ key, label }) => {
          const r = data?.requirements?.[key];
          const p = r?.total ? Math.round((r.done / r.total) * 100) : 0;
          return (
            <div className="gp-req" key={key}>
              <div className="gp-req-top">
                <span className="gp-req-label">{label}</span>
                <small>{p}%</small>
              </div>
              <div className="progress">
                <div className="progress-fill" style={{ width: `${p}%` }} />
              </div>
              <small className="gp-req-note">{reqNote(r)}</small>
            </div>
          );
        })}
      </section>

      {/* الخطوة التالية */}
      <section className="card">
        <h3 className="dash-head-solo">الخطوة التالية</h3>
        <p className="gp-next">
              خطط للمقررات المتبقية مع مرشدك، وابدأ مشروع التخرج بعد استيفاء المتطلبات السابقة.
        </p>
        <p className="note">
               الحصول على الساعات وحده لا يكفي؛ يلزم اجتياز جميع المتطلبات واستيفاء الحد الأدنى للمعدل وفق اللائحة المعتمدة.
        </p>
        <div className="card-btn-row">
          <Link to="/advising" className="app-btn app-btn-accent">
            مناقشة الخطة مع المرشد <ChevronLeft size={14} />
          </Link>
        </div>
      </section>

      <p className="dash-footer">جامعة الزقازيق · نظام الإرشاد الأكاديمي</p>
    </div>
  );
}

export default GraduationProgress;