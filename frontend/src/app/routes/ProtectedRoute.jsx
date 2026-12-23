import { Navigate } from "react-router-dom";
import { useAuth } from "../../features/auth/AuthContext";

// role: "student" أو "advisor". بيمنع كل نوع من دخول صفحات التاني
function ProtectedRoute({ children, role }) {
  const { token, role: current } = useAuth();

  if (!token) return <Navigate to={role === "advisor" ? "/advisor/login" : "/"} replace />;
  if (role && current !== role) {
    return <Navigate to={current === "advisor" ? "/advisor/dashboard" : "/dashboard"} replace />;
  }
  return children;
}

export default ProtectedRoute;