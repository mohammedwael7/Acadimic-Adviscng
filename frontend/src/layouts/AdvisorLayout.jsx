import { useState } from "react";
import { Outlet } from "react-router-dom";
import AdvisorSidebar from "../components/layout/AdvisorSidebar";
import AdvisorHeader from "../components/layout/AdvisorHeader";
import "./AdvisorLayout.css";

function AdvisorLayout() {
  const [sidebarOpen, setSidebarOpen] = useState(false);

  return (
    <div className="advisor-layout">
      <AdvisorSidebar isOpen={sidebarOpen} onClose={() => setSidebarOpen(false)} />
      <div className="advisor-main">
        <AdvisorHeader onMenuClick={() => setSidebarOpen(true)} />
        <main className="advisor-content">
          <Outlet />
        </main>
      </div>
    </div>
  );
}

export default AdvisorLayout;