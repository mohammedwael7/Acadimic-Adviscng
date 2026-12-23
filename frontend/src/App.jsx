import { Routes, Route } from "react-router-dom";
import Login from "./pages/Login";
import GetCode from "./pages/GetCode";
import AdvisorLogin from "./pages/AdvisorLogin";
import ForgotPassword from "./pages/ForgotPassword";
import AdvisorDashboard from "./pages/AdvisorDashboard";
import AdvisorLayout from "./layouts/AdvisorLayout";
import Dashboard from "./pages/Dashboard";
import AcademicProfile from "./pages/AcademicProfile";
import StudyPlan from "./pages/StudyPlan";
import Courses from "./pages/Courses";
import Registration from "./pages/Registration";
import Transcript from "./pages/Transcript";
import GraduationProgress from "./pages/GraduationProgress";
import Advising from "./pages/Advising";
import MeetingRequest from "./pages/MeetingRequest";
import MeetingSent from "./pages/MeetingSent";
import Notifications from "./pages/Notifications";
import Settings from "./pages/Settings";
import MainLayout from "./layouts/MainLayout";
import ProtectedRoute from "./routes/ProtectedRoute";
import AdvisorMeetings from "./pages/AdvisorMeetings";
import MeetingDetails from "./pages/MeetingDetails";
import AdvisorNotifications from "./pages/AdvisorNotifications";
import AdvisorSettings from "./pages/AdvisorSettings";
import AdvisorStudents from "./pages/AdvisorStudents";
import AdvisorStudent from "./pages/AdvisorStudent";
import AdvisorImprovementPlan from "./pages/AdvisorImprovementPlan";
import {
  StudentOverviewTab,
  StudentTranscriptTab,
  StudentStudyPlanTab,
  StudentRegistrationTab,
} from "./pages/AdvisorStudentTabs";

function App() {
  return (
    <Routes>
      {/* صفحات عامة */}
      <Route path="/" element={<Login />} />
      <Route path="/get-code" element={<GetCode />} />
      <Route path="/advisor/login" element={<AdvisorLogin />} />
      <Route path="/forgot-password" element={<ForgotPassword />} />

            {/* المرشد */}
      <Route
        element={
          <ProtectedRoute role="advisor">
            <AdvisorLayout />
          </ProtectedRoute>
        }
      >
        <Route path="/advisor/dashboard" element={<AdvisorDashboard />} />
        <Route path="/advisor/students" element={<AdvisorStudents />} />
        <Route path="/advisor/students/:id" element={<AdvisorStudent />}>
          <Route index element={<StudentOverviewTab />} />
          <Route path="transcript" element={<StudentTranscriptTab />} />
          <Route path="study-plan" element={<StudentStudyPlanTab />} />
          <Route path="registration" element={<StudentRegistrationTab />} />
          <Route path="improvement-plan" element={<AdvisorImprovementPlan />} />
        </Route>
        <Route path="/advisor/meetings" element={<AdvisorMeetings />} />
         <Route path="/advisor/meetings/:id" element={<MeetingDetails />} />   
        <Route path="/advisor/notifications" element={<AdvisorNotifications />} />
        <Route path="/advisor/settings" element={<AdvisorSettings />} />
      </Route>

      {/* الطالب */}
      <Route
        element={
          <ProtectedRoute role="student">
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
    </Routes>
  );
}

export default App;