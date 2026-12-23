import { useState } from "react";
import { useAuth } from "../../features/auth/AuthContext";
import { useAction } from "../hooks/useAction";
import { changePassword } from "../../features/auth/authService";
import { Button, ErrorAlert, Field } from "../ui";

const EMPTY = { current: "", next: "", confirm: "" };

/** For staff only: a student never changes the student code. */
function ChangePasswordForm({ onDone }) {
  const { signIn } = useAuth();
  const [form, setForm] = useState(EMPTY);
  const [errors, setErrors] = useState({});
  const { run, busy, error } = useAction();

  const field = (key, label, autoComplete) => (
    <Field
      label={label}
      type="password"
      autoComplete={autoComplete}
      value={form[key]}
      error={errors[key]}
      onChange={(e) => {
        setForm({ ...form, [key]: e.target.value });
        setErrors({ ...errors, [key]: undefined });
      }}
    />
  );

  const submit = async (e) => {
    e.preventDefault();
    const found = {};
    if (!form.current) found.current = "أدخل كلمة المرور الحالية";
    if (form.next.length < 8) found.next = "كلمة المرور يجب ألا تقل عن 8 أحرف";
    if (form.confirm !== form.next) found.confirm = "كلمتا المرور غير متطابقتين";
    setErrors(found);
    if (Object.keys(found).length) return;
    const session = await run(() =>
      changePassword({ currentPassword: form.current, newPassword: form.next }),
    );
    if (!session) return;
    signIn(session);
    setForm(EMPTY);
    onDone(session);
  };

  return (
    <form className="stack" onSubmit={submit} noValidate>
      <ErrorAlert error={error} />
      {field("current", "كلمة المرور الحالية", "current-password")}
      {field("next", "كلمة المرور الجديدة", "new-password")}
      {field("confirm", "تأكيد كلمة المرور الجديدة", "new-password")}
      <Button type="submit" variant="accent" busy={busy}>
        حفظ كلمة المرور
      </Button>
    </form>
  );
}

export default ChangePasswordForm;
