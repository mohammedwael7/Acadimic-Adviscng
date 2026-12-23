import { useLocation, useNavigate } from "react-router-dom";
import { useAuth } from "../context/AuthContext";
import { homeOf } from "../routes/portals";
import { useAction } from "./useAction";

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
