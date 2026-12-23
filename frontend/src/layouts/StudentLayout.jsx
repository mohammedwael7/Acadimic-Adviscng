import { STUDENT_PAGES, studentNav } from "../components/layout/navItems";
import { StudentProvider, useStudent } from "../context/StudentContext";
import PortalLayout from "./PortalLayout";

const SEARCH = { placeholder: "ابحث في المقررات...", path: "/courses" };

function Frame() {
  const { data: profile } = useStudent();
  return (
    <PortalLayout
      items={studentNav(profile)}
      pages={STUDENT_PAGES}
      portal="بوابة الطالب"
      sub={profile?.nationalId}
      search={SEARCH}
      notificationsPath="/settings?section=notifications"
    />
  );
}

const StudentLayout = () => (
  <StudentProvider>
    <Frame />
  </StudentProvider>
);

export default StudentLayout;
