import { createContext, useContext, useState } from "react";

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [token, setToken] = useState(localStorage.getItem("token"));
  const [role, setRole] = useState(localStorage.getItem("role"));
  // بيانات المستخدم (طالب أو مرشد) - سيبت الاسم student زي ما هو عشان باقي الصفحات
  const [student, setStudent] = useState(() => {
    try {
      return JSON.parse(localStorage.getItem("student"));
    } catch {
      return null;
    }
  });

  const loginUser = (newToken, userData = null, newRole = "student") => {
    localStorage.setItem("token", newToken);
    localStorage.setItem("student", JSON.stringify(userData));
    localStorage.setItem("role", newRole);
    setToken(newToken);
    setStudent(userData);
    setRole(newRole);
  };

  const logout = () => {
    localStorage.removeItem("token");
    localStorage.removeItem("student");
    localStorage.removeItem("role");
    setToken(null);
    setStudent(null);
    setRole(null);
  };

  return (
    <AuthContext.Provider value={{ token, role, student, setStudent, loginUser, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

// eslint-disable-next-line react-refresh/only-export-components
export const useAuth = () => useContext(AuthContext);