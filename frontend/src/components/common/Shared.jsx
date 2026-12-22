import { Link } from "react-router-dom";
import { ChevronLeft } from "lucide-react";
import "./Shared.css";

export const val = (v, suffix = "") => (v === undefined || v === null ? "" : `${v}${suffix}`);

export function SectionHead({ title, to }) {
  return (
    <div className="dash-head">
      <h3>{title}</h3>
      {to && (
        <Link to={to} className="dash-link">
          عرض الكل <ChevronLeft size={14} />
        </Link>
      )}
    </div>
  );
}

export function Badge({ type = "muted", children }) {
  return <span className={`badge badge-${type}`}>{children}</span>;
}

export function InfoRow({ label, value, children }) {
  return (
    <div className="info-row">
      <span className="info-label">{label}</span>
      <span className="info-value">{children ?? value}</span>
    </div>
  );
}