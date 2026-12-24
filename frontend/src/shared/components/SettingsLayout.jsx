import "./SettingsLayout.css";

/**
 * `sections`: [{ key, label, icon, content }]. A section with `onClick` is a button, such as sign out; `danger` shows it
 * apart, in red.
 */
function SettingsLayout({ sections, value, onChange }) {
  const current = sections.find((s) => s.key === value && s.content) ?? sections[0];
  return (
    <div className="settings">
      <aside className="card">
        <h2>أقسام الإعدادات</h2>
        <nav aria-label="أقسام الإعدادات">
          {sections.map(({ key, label, icon: Icon, onClick, danger }) => (
            <button
              key={key}
              type="button"
              className={danger ? "is-danger" : undefined}
              aria-current={key === current.key ? "page" : undefined}
              onClick={onClick ?? (() => onChange(key))}
            >
              <Icon size={18} /> {label}
            </button>
          ))}
        </nav>
      </aside>
      <div className="stack">{current.content}</div>
    </div>
  );
}

export default SettingsLayout;
