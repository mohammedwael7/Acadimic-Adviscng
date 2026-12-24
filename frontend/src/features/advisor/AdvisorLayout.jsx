import { ADVISOR_NAV } from "./advisorNavItems";
import PortalLayout from "../../shared/layout/PortalLayout";

const SEARCH = { placeholder: "ابحث عن طالب", path: "/advisor/students" };

const AdvisorLayout = () => (
  <PortalLayout
    items={ADVISOR_NAV}
    portal="بوابة المرشد"
    sub="مرشد أكاديمي"
    search={SEARCH}
    notificationsPath="/advisor/settings?section=notifications"
    tone="portal-advisor"
  />
);

export default AdvisorLayout;
