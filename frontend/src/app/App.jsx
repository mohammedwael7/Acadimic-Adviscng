import { Navigate, Route, Routes } from "react-router-dom";
import AdvisorLayout from "../features/advisor/AdvisorLayout";
import StudentLayout from "../features/student/StudentLayout";
import AcademicProfile from "../features/student/profile/AcademicProfile";
import AdvisorDashboard from "../features/advisor/dashboard/AdvisorDashboard";
import AdvisorLogin from "../features/auth/AdvisorLogin";
import AdvisorMeetings from "../features/advisor/meetings/AdvisorMeetings";
import AdvisorSettings from "../features/advisor/settings/AdvisorSettings";
import AdvisorStudent from "../features/advisor/students/AdvisorStudent";
import AdvisorStudents from "../features/advisor/students/AdvisorStudents";
import Advising from "../features/student/advising/Advising";
import ChangePassword from "../features/auth/ChangePassword";
import CourseDetails from "../features/student/courses/CourseDetails";
import Courses from "../features/student/courses/Courses";
import Dashboard from "../features/student/dashboard/Dashboard";
import ForgotPassword from "../features/auth/ForgotPassword";
import GetCode from "../features/auth/GetCode";
import Landing from "../features/landing/Landing";
import Login from "../features/auth/Login";
import MeetingDetails from "../features/advisor/meetings/MeetingDetails";
import MeetingRequest from "../features/student/advising/MeetingRequest";
import MeetingStatus from "../features/student/advising/MeetingStatus";
import Message from "../shared/components/Message";
import RecommendedCourses from "../features/student/registration/RecommendedCourses";
import Registration from "../features/student/registration/Registration";
import RisksPage from "../features/student/risks/RisksPage";
import Settings from "../features/student/settings/Settings";
import Streaming from "../features/student/streaming/Streaming";
import StudyPlan from "../features/student/study-plan/StudyPlan";
import SummerRegistration from "../features/student/registration/SummerRegistration";
import Transcript from "../features/student/transcript/Transcript";
import ProtectedRoute from "./routes/ProtectedRoute";

function App() {
  return (
    <Routes>
      <Route path="/" element={<Landing />} />
      <Route path="/login" element={<Login />} />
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
        <Route
          path="/advisor/notifications"
          element={<Navigate to="/advisor/settings?section=notifications" replace />}
        />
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
