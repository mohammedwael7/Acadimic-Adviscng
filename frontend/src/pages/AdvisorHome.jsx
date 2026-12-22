import { useAuth } from "../context/AuthContext";

function AdvisorHome() {
  const { student, logout } = useAuth();
  return (
    <div style={{ padding: 32 }}>
      <h1 style={{ fontSize: 24 }}>لوحة المرشد {student?.name ? `· ${student.name}` : ""} (قيد التنفيذ)</h1>
      <button className="app-btn app-btn-outline" style={{ marginTop: 16 }} onClick={logout}>
        تسجيل الخروج
      </button>
    </div>
  );
}

export default AdvisorHome;