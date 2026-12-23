import { useLocation, useNavigate } from "react-router-dom";
import { useAuth } from "./AuthContext";
import { homeOf } from "../../app/routes/portals";
import { useAction } from "../../shared/hooks/useAction";

/** Signs in, then opens the page that was asked for, or the home of the role. */
export function useSignIn(login) {
  const { signIn } = useAuth();
  const navigate = useNavigate();
  const { state } = useLocation();
  const { run, busy, error, clearError } = useAction();

  const submit = (form) =>
    run(async () => {
      const session = await login(form);
      signIn(session);
      navigate(state?.from ?? homeOf(session.user.role), { replace: true });
    });
  return { submit, busy, error, clearError };
}
