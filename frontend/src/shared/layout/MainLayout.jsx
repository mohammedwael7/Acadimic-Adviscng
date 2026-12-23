import { useState } from "react";
import { Outlet } from "react-router-dom";
import Sidebar from "./Sidebar";
import Header from "./Header";
import "./MainLayout.css";

function MainLayout() {
  const [menuOpen, setMenuOpen] = useState(false);

  return (
    <div className="main-layout">
      <Sidebar isOpen={menuOpen} onClose={() => setMenuOpen(false)} />
      <div className="main-content">
        <Header onMenuClick={() => setMenuOpen(true)} />
        <main className="main-page">
          <Outlet />
        </main>
      </div>
    </div>
  );
}

export default MainLayout;