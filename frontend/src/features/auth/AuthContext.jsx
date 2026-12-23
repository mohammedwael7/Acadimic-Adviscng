import { createContext, useContext, useMemo, useSyncExternalStore } from "react";
import * as session from "../../shared/api/session";
import { logout } from "./authService";

const AuthContext = createContext(null);

/** The session lives in api/session, so a renewal, another tab and a sign-out all reach the screens. */
export function AuthProvider({ children }) {
  const current = useSyncExternalStore(session.subscribe, session.read);
  const value = useMemo(
    () => ({ user: current?.user ?? null, signIn: session.save, signOut: logout }),
    [current],
  );
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

// eslint-disable-next-line react-refresh/only-export-components
export const useAuth = () => useContext(AuthContext);
