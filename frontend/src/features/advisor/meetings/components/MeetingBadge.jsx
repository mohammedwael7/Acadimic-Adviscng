import { Badge } from "../../../../shared/components/Shared";
import "./MeetingDialogs.css";

const TYPE = { scheduled: "info", pending: "warning", completed: "success", cancelled: "muted" };

function MeetingBadge({ status, label, dot = true }) {
  if (!label) return null;
  return (
    <Badge type={TYPE[status] ?? "muted"}>
      {dot && <i className="dot am-dot" />} {label}
    </Badge>
  );
}

export default MeetingBadge;