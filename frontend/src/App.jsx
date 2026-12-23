import { Navigate, Route, Routes } from "react-router-dom";
import AdvisorLayout from "./layouts/AdvisorLayout";
import StudentLayout from "./layouts/StudentLayout";
import AcademicProfile from "./pages/AcademicProfile";
import AdvisorDashboard from "./pages/AdvisorDashboard";
import AdvisorLogin from "./pages/AdvisorLogin";
import AdvisorMeetings from "./pages/AdvisorMeetings";
import AdvisorNotifications from "./pages/AdvisorNotifications";
import AdvisorSettings from "./pages/AdvisorSettings";
import AdvisorStudent from "./pages/AdvisorStudent";
import AdvisorStudents from "./pages/AdvisorStudents";
import Advising from "./pages/Advising";
import ChangePassword from "./pages/ChangePassword";
import CourseDetails from "./pages/CourseDetails";
import Courses from "./pages/Courses";
import Dashboard from "./pages/Dashboard";
import ForgotPassword from "./pages/ForgotPassword";
import GetCode from "./pages/GetCode";
import Login from "./pages/Login";
import MeetingDetails from "./pages/MeetingDetails";
import MeetingRequest from "./pages/MeetingRequest";
import MeetingStatus from "./pages/MeetingStatus";
import Message from "./pages/Message";
import RecommendedCourses from "./pages/RecommendedCourses";
import Registration from "./pages/Registration";
import RisksPage from "./pages/RisksPage";
import Settings from "./pages/Settings";
import Streaming from "./pages/Streaming";
import StudyPlan from "./pages/StudyPlan";
import SummerRegistration from "./pages/SummerRegistration";
import Transcript from "./pages/Transcript";
import ProtectedRoute from "./routes/ProtectedRoute";

function App() {
  return (
    <Routes>
      <Route path="/" element={<Login />} />
      <Route path="/get-code" element={<GetCode />} />
      <Route path="/advisor/login" element={<AdvisorLogin />} />
      <Route path="/forgot-password" element={<ForgotPassword />} />

      <Route
        path="/change-password"
        element={
          <ProtectedRoute>
            <ChangePassword />
          </ProtectedRoute>
        }
      />
      <Route
        path="/unavailable"
        element={
          <ProtectedRoute>
            <Message
              title="هذه البوابة غير متاحة بعد"
              text="شاشات المنسق ومدير النظام ضمن المرحلة الثانية."
              signOut
            />
          </ProtectedRoute>
        }
      />

      <Route
        element={
          <ProtectedRoute role="AcademicAdvisor">
            <AdvisorLayout />
          </ProtectedRoute>
        }
      >
        <Route path="/advisor/dashboard" element={<AdvisorDashboard />} />
        <Route path="/advisor/students" element={<AdvisorStudents />} />
        <Route path="/advisor/students/:id" element={<AdvisorStudent />} />
        <Route path="/advisor/meetings" element={<AdvisorMeetings />} />
        <Route path="/advisor/meetings/:id" element={<MeetingDetails />} />
        <Route path="/advisor/notifications" element={<AdvisorNotifications />} />
        <Route path="/advisor/settings" element={<AdvisorSettings />} />
      </Route>

      <Route
        element={
          <ProtectedRoute role="Student">
            <StudentLayout />
          </ProtectedRoute>
        }
      >
        <Route path="/dashboard" element={<Dashboard />} />
        <Route path="/academic-profile" element={<AcademicProfile />} />
        <Route path="/study-plan" element={<StudyPlan />} />
        <Route path="/streaming" element={<Streaming />} />
        <Route path="/courses" element={<Courses />} />
        <Route path="/courses/:id" element={<CourseDetails />} />
        <Route path="/recommended-courses" element={<RecommendedCourses />} />
        <Route path="/course-registration" element={<Registration />} />
        <Route path="/summer-registration" element={<SummerRegistration />} />
        <Route path="/transcript" element={<Transcript />} />
        <Route path="/advising" element={<Advising />} />
        <Route path="/advising/request" element={<MeetingRequest />} />
        <Route path="/advising/:id" element={<MeetingStatus />} />
        <Route path="/risks" element={<RisksPage />} />
        <Route path="/settings" element={<Settings />} />

        {/* Moved in the revised design. Old links still work. */}
        <Route path="/graduation-progress" element={<Navigate to="/academic-profile" replace />} />
        <Route path="/notifications" element={<Navigate to="/settings?section=notifications" replace />} />
      </Route>

      <Route
        path="*"
        element={<Message title="الصفحة غير موجودة" text="تأكد من العنوان، أو ارجع إلى الصفحة الرئيسية." />}
      />
    </Routes>
  );
}

export default App;
