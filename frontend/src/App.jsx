import { Routes, Route, Navigate } from "react-router-dom";
import Login from "./pages/Login";
import AdvisorLogin from "./pages/AdvisorLogin";
import ForgotPassword from "./pages/ForgotPassword";
import GetCode from "./pages/GetCode";
import Dashboard from "./pages/Dashboard";
import Placeholder from "./pages/Placeholder";
import MainLayout from "./layouts/MainLayout";
import AdvisorLayout from "./layouts/AdvisorLayout";
import ProtectedRoute from "./routes/ProtectedRoute";
import AcademicProfile from "./pages/AcademicProfile";
import StudyPlan from "./pages/StudyPlan";
import Courses from "./pages/Courses";
import Registration from "./pages/Registration";
import Transcript from "./pages/Transcript";
import Advising from "./pages/Advising";
import MeetingRequest from "./pages/MeetingRequest";
import MeetingSent from "./pages/MeetingSent";
import GraduationProgress from "./pages/GraduationProgress";
import Notifications from "./pages/Notifications";
import Settings from "./pages/Settings";
import AdvisorStudents from "./pages/advisor/Students";
import AdvisorDashboard from "./pages/advisor/AdvisorDashboard";
import StudentProfile from "./pages/advisor/StudentProfile";

function App() {
  return (
    <Routes>
      <Route path="/" element={<Login />} />
      <Route path="/advisor-login" element={<AdvisorLogin />} />
      <Route path="/forgot-password" element={<ForgotPassword />} />
      <Route path="/get-code" element={<GetCode />} />

      {/* صفحات الطالب */}
      <Route
        element={
          <ProtectedRoute allowedRole="student">
            <MainLayout />
          </ProtectedRoute>
        }
      >
        <Route path="/dashboard" element={<Dashboard />} />
        <Route path="/academic-profile" element={<AcademicProfile />} />
        <Route path="/study-plan" element={<StudyPlan />} />
        <Route path="/courses" element={<Courses />} />
        <Route path="/course-registration" element={<Registration />} />
        <Route path="/transcript" element={<Transcript />} />
        <Route path="/graduation-progress" element={<GraduationProgress />} />
        <Route path="/advising" element={<Advising />} />
        <Route path="/advising/request" element={<MeetingRequest />} />
        <Route path="/advising/sent" element={<MeetingSent />} />
        <Route path="/notifications" element={<Notifications />} />
        <Route path="/settings" element={<Settings />} />
      </Route>

      {/* صفحات المرشد */}
      <Route
        path="/advisor"
        element={
          <ProtectedRoute allowedRole="advisor">
            <AdvisorLayout />
          </ProtectedRoute>
        }
      >
        <Route index element={<Navigate to="dashboard" replace />} />
        <Route path="dashboard" element={<AdvisorDashboard />} />
        <Route path="students" element={<AdvisorStudents />} />
        <Route path="students/:studentId" element={<StudentProfile />} />
        <Route path="meetings" element={<Placeholder title="اللقاءات" />} />
        <Route path="notifications" element={<Placeholder title="الإشعارات" />} />
        <Route path="settings" element={<Placeholder title="الإعدادات" />} />
      </Route>
    </Routes>
  );
}

export default App;