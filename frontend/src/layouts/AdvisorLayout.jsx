import { ADVISOR_NAV } from "../components/layout/advisorNavItems";
import PortalLayout from "./PortalLayout";

const SEARCH = { placeholder: "ابحث عن طالب", path: "/advisor/students" };

const AdvisorLayout = () => (
  <PortalLayout
    items={ADVISOR_NAV}
    portal="بوابة المرشد"
    sub="مرشد أكاديمي"
    search={SEARCH}
    notificationsPath="/advisor/notifications"
    withLogout
    tone="portal-advisor"
  />
);

export default AdvisorLayout;
