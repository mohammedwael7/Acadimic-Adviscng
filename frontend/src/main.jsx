import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { BrowserRouter } from "react-router-dom";
import "./shared/styles/variables.css";
import "./shared/styles/index.css";
import "./shared/styles/common.css";
import "./shared/ui/ui.css";
import "./shared/display/display.css";
import { applyDisplay, readDisplay } from "./shared/display/display";
import App from "./app/App.jsx";
import { AuthProvider } from "./features/auth/AuthContext.jsx";

applyDisplay(readDisplay());

createRoot(document.getElementById("root")).render(
  <StrictMode>
    <BrowserRouter>
      <AuthProvider>
        <App />
      </AuthProvider>
    </BrowserRouter>
  </StrictMode>,
);
