import { Badge } from "./Shared";
import "./MobileCards.css";

/* كروت بتظهر مكان الجداول على الموبايل (≤ 576px)، زي تصميم الـ Responsive
   items: [{ key, num, title, badge: { label, type }, meta: [..], tone, action }]
   الجدول اللي فوقها لازم ياخد className="m-hide-sm" عشان يستخبى على الموبايل */
export function MobileCards({ items }) {
  return (
    <div className="m-cards">
      {items.map((it) => (
        <div className="m-card" key={it.key}>
          <div className="m-card-head">
            {it.num != null && <span className="m-card-num">{it.num}</span>}
            <strong>{it.title}</strong>
            {it.badge && <Badge type={it.badge.type}>{it.badge.label}</Badge>}
          </div>
          {it.meta?.length > 0 && (
            <p className={`m-card-meta ${it.tone ? `m-card-${it.tone}` : ""}`}>
              {it.meta.filter(Boolean).join("  ·  ")}
            </p>
          )}
          {it.action}
        </div>
      ))}
    </div>
  );
}
