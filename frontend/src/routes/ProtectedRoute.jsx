import { Navigate } from "react-router-dom";
import { useAuth } from "../context/AuthContext";

function ProtectedRoute({ children, allowedRole }) {
  const { token, role } = useAuth();

  // مش مسجل دخول
  if (!token) {
    return <Navigate to={allowedRole === "advisor" ? "/advisor-login" : "/"} replace />;
  }

  // مسجل دخول بس الـ role مش مسموح له بالصفحة دي
  if (allowedRole && role !== allowedRole) {
    return <Navigate to={role === "advisor" ? "/advisor/dashboard" : "/dashboard"} replace />;
  }

  return children;
}

export default ProtectedRoute;