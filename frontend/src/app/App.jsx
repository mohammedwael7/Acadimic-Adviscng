import { Routes, Route } from "react-router-dom";
import Login from "../features/auth/Login";
import GetCode from "../features/auth/GetCode";
import AdvisorLogin from "../features/auth/AdvisorLogin";
import ForgotPassword from "../features/auth/ForgotPassword";
import AdvisorDashboard from "../features/advisor/dashboard/AdvisorDashboard";
import AdvisorLayout from "../shared/layout/AdvisorLayout";
import Dashboard from "../features/student/dashboard/Dashboard";
import AcademicProfile from "../features/student/profile/AcademicProfile";
import StudyPlan from "../features/student/study-plan/StudyPlan";
import Courses from "../features/student/courses/Courses";
import Registration from "../features/student/registration/Registration";
import Transcript from "../features/student/transcript/Transcript";
import GraduationProgress from "../features/student/graduation/GraduationProgress";
import Advising from "../features/student/advising/Advising";
import MeetingRequest from "../features/student/advising/MeetingRequest";
import MeetingSent from "../features/student/advising/MeetingSent";
import Notifications from "../features/student/notifications/Notifications";
import Settings from "../features/student/settings/Settings";
import MainLayout from "../shared/layout/MainLayout";
import ProtectedRoute from "./routes/ProtectedRoute";
import AdvisorMeetings from "../features/advisor/meetings/AdvisorMeetings";
import MeetingDetails from "../features/advisor/meetings/MeetingDetails";
import AdvisorNotifications from "../features/advisor/notifications/AdvisorNotifications";
import AdvisorSettings from "../features/advisor/settings/AdvisorSettings";
import AdvisorStudents from "../features/advisor/students/AdvisorStudents";
import AdvisorStudent from "../features/advisor/students/AdvisorStudent";
import AdvisorImprovementPlan from "../features/advisor/students/AdvisorImprovementPlan";
import {
  StudentOverviewTab,
  StudentTranscriptTab,
  StudentStudyPlanTab,
  StudentRegistrationTab,
} from "../features/advisor/students/AdvisorStudentTabs";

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