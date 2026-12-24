import { Navigate, useLocation } from "react-router-dom";
import { useAuth } from "../../features/auth/AuthContext";
import { homeOf } from "./portals";

/** Only hides screens. The server checks the role on every request. */
function ProtectedRoute({ children, role }) {
  const { user } = useAuth();
  const { pathname, search } = useLocation();

  if (!user)
    return (
      <Navigate
        to={role === "Student" ? "/login" : "/advisor/login"}
        state={{ from: pathname + search }}
        replace
      />
    );
  if (user.mustChangePassword && pathname !== "/change-password")
    return <Navigate to="/change-password" replace />;
  if (role && user.role !== role) return <Navigate to={homeOf(user.role)} replace />;
  return children;
}

export default ProtectedRoute;
