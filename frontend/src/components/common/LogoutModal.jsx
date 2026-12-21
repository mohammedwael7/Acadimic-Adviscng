import { ChevronLeft } from "lucide-react";
import "./LogoutModal.css";

function LogoutModal({ onConfirm, onCancel }) {
  return (
    <div className="modal-overlay" onClick={onCancel}>
      <div className="modal-box" onClick={(e) => e.stopPropagation()}>
        <h3>تسجيل الخروج</h3>
        <p>هل تريد إنهاء الجلسة؟ ستبقى مسودة التسجيل محفوظة في هذا النموذج.</p>
        <div className="modal-actions">
          <button className="app-btn app-btn-accent" onClick={onConfirm}>
            تأكيد تسجيل الخروج <ChevronLeft size={14} />
          </button>
          <button className="app-btn app-btn-outline" onClick={onCancel}>
            إلغاء <ChevronLeft size={14} />
          </button>
        </div>
      </div>
    </div>
  );
}

export default LogoutModal;