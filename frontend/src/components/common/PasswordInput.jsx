import { useState } from "react";
import { Eye, EyeOff, Lock } from "lucide-react";

function PasswordInput({ id, name, value, onChange, placeholder = "••••••••••••", hasError }) {
  const [show, setShow] = useState(false);
  return (
    <div className="field-box">
      <Lock size={18} className="field-icon" />
      <input
        id={id}
        name={name}
        type={show ? "text" : "password"}
        placeholder={placeholder}
        className={`field-input ${hasError ? "has-error" : ""}`}
        value={value}
        onChange={onChange}
        autoComplete="off"
      />
      <button
        type="button"
        className="field-toggle"
        onClick={() => setShow(!show)}
        aria-label="إظهار أو إخفاء كلمة المرور"
      >
        {show ? <EyeOff size={18} /> : <Eye size={18} />}
      </button>
    </div>
  );
}

export default PasswordInput;