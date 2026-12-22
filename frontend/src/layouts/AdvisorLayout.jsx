import { useState } from "react";
import { Outlet } from "react-router-dom";
import Sidebar from "../components/layout/Sidebar";
import Header from "../components/layout/Header";
import { ADVISOR_NAV } from "../components/layout/advisorNavItems";
import "./MainLayout.css";

function AdvisorLayout() {
  const [menuOpen, setMenuOpen] = useState(false);

  return (
    <div className="main-layout">
      <Sidebar
        isOpen={menuOpen}
        onClose={() => setMenuOpen(false)}
        items={ADVISOR_NAV}
        logoutMessage="هل تريد إنهاء الجلسة؟"
      />
      <div className="main-content">
        <Header
          onMenuClick={() => setMenuOpen(true)}
          items={ADVISOR_NAV}
          portal="بوابة المرشد"
          fallbackName="اسم المرشد"
          searchPlaceholder="ابحث"
        />
        <main className="main-page">
          <Outlet />
        </main>
      </div>
    </div>
  );
}

export default AdvisorLayout;