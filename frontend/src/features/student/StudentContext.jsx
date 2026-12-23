import { createContext, useContext } from "react";
import { useApi } from "../../shared/hooks/useApi";
import { getProfile } from "../../shared/services/students";

const StudentContext = createContext(null);

/** The profile of the signed-in student, loaded once for the sidebar, the header and the pages. */
export function StudentProvider({ children }) {
  const profile = useApi(getProfile);
  return <StudentContext.Provider value={profile}>{children}</StudentContext.Provider>;
}

// eslint-disable-next-line react-refresh/only-export-components
export const useStudent = () => useContext(StudentContext);
