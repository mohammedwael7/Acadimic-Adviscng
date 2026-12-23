import { useAuth } from "../../features/auth/AuthContext";
import { useAction } from "../hooks/useAction";
import { Button, Modal } from "../ui";

function LogoutModal({ text = "هل تريد إنهاء الجلسة؟ ستبقى مسودة التسجيل محفوظة.", onClose }) {
  const { signOut } = useAuth();
  const { run, busy } = useAction();
  return (
    <Modal
      title="تسجيل الخروج"
      text={text}
      onClose={onClose}
      onSubmit={() => run(signOut)}
      actions={
        <>
          <Button type="submit" variant="accent" busy={busy}>
            تأكيد تسجيل الخروج
          </Button>
          <Button onClick={onClose}>إلغاء</Button>
        </>
      }
    />
  );
}

export default LogoutModal;
