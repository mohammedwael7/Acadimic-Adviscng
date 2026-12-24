import { useEffect, useId, useRef } from "react";
import { AlertTriangle, ChevronLeft, CircleCheck, Info, SearchX, TriangleAlert } from "lucide-react";
import { Link } from "react-router-dom";
import "./ui.css";

/** `crumbs` is a line of links shown above the title, as in the advisor's student file. */
export function Page({ title, subtitle, crumbs, actions, query, children, demo = true }) {
  return (
    <div className="page">
      <div className="page-head">
        <div>
          {crumbs && (
            <nav className="crumbs" aria-label="مسار الصفحة">
              {crumbs}
            </nav>
          )}
          <h1>{title}</h1>
          {subtitle && <p>{subtitle}</p>}
        </div>
        {actions}
      </div>
      {query ? <Loaded query={query}>{children}</Loaded> : children}
      {demo && <Footnote />}
    </div>
  );
}

function Footnote() {
  return (
    <p className="page-foot">
      جامعة الزقازيق · نظام الإرشاد الأكاديمي
      {import.meta.env.VITE_USE_MOCK === "true" && <span>بيانات تجريبية للعرض فقط</span>}
    </p>
  );
}

/** Shows the children only when the data is here. Pass one query or a list of them. */
export function Loaded({ query, children }) {
  const all = [query].flat();
  const failed = all.find((q) => q.error);
  if (failed) {
    return (
      <Empty icon={AlertTriangle} title="تعذر عرض البيانات" text={failed.error.message}>
        <Button onClick={() => all.forEach((q) => q.reload())}>إعادة المحاولة</Button>
      </Empty>
    );
  }
  if (all.some((q) => q.loading))
    return (
      <p className="page-wait" role="status">
        جاري التحميل…
      </p>
    );
  return typeof children === "function" ? children(...all.map((q) => q.data)) : children;
}

export function Card({ title, note, badge, to, actions, className = "", children, ...rest }) {
  const id = useId();
  return (
    <section className={`card ${className}`} aria-labelledby={title ? id : undefined} {...rest}>
      {title && (
        <div className="card-head">
          <h2 id={id}>{title}</h2>
          {to && (
            <Link to={to} className="text-link">
              عرض الكل <ChevronLeft size={14} />
            </Link>
          )}
          {badge && <Badge {...badge} />}
          {actions}
        </div>
      )}
      {note && <p className="muted">{note}</p>}
      {children}
    </section>
  );
}

export const Badge = ({ text, type = "muted", children }) => (
  <span className={`badge badge-${type}`}>{text ?? children}</span>
);

/** A button, or a link when `to` is given. `variant`: accent, dark or outline. */
export function Button({ variant = "outline", small, arrow, to, icon: Icon, busy, children, ...rest }) {
  const className = `btn btn-${variant} ${small ? "btn-small" : ""}`;
  const inside = (
    <>
      {Icon && <Icon size={16} />}
      {children}
      {arrow && <ChevronLeft size={14} />}
    </>
  );
  if (to)
    return (
      <Link to={to} className={className} {...rest}>
        {inside}
      </Link>
    );
  return (
    <button type="button" className={className} {...rest} disabled={rest.disabled || busy}>
      {inside}
    </button>
  );
}

export const Actions = ({ children }) => <div className="actions">{children}</div>;

const ALERT_ICON = { success: CircleCheck, info: Info, warning: TriangleAlert, error: TriangleAlert };

export function Alert({ type = "info", title, icon, children }) {
  const Icon = icon ?? ALERT_ICON[type];
  return (
    <div className={`alert alert-${type}`} role={type === "error" ? "alert" : "status"}>
      <Icon size={22} />
      <div>
        <strong>{title}</strong>
        {children}
      </div>
    </div>
  );
}

/** The refusal of the server: its sentence, and every rule behind it. */
export function ErrorAlert({ error }) {
  if (!error) return null;
  const details = [
    ...error.rules,
    ...Object.entries(error.fields).map(([field, message]) => ({ ruleCode: field, message })),
  ];
  return (
    <Alert type="error" title={error.message}>
      {details.map((d) => (
        <p key={d.ruleCode + d.message}>{d.message}</p>
      ))}
    </Alert>
  );
}

export function Empty({ icon: Icon = SearchX, title, text, children }) {
  return (
    <div className="empty">
      <span className="tile-icon">
        <Icon size={22} />
      </span>
      <strong>{title}</strong>
      {text && <p>{text}</p>}
      {children}
    </div>
  );
}

export function Tiles({ items }) {
  return (
    <dl className="tiles" style={{ "--count": items.length }}>
      {items.map(({ label, value, color = "var(--primary)" }) => (
        <div key={label} className="tile">
          <dt>
            <i style={{ background: color }} />
            {label}
          </dt>
          <dd>{value}</dd>
        </div>
      ))}
    </dl>
  );
}

/** Rows of [label, value]. A row without a value is left out, so nothing is invented for it. */
export function Details({ rows }) {
  return (
    <dl className="details">
      {rows
        .filter(([, value]) => value !== null && value !== undefined && value !== "")
        .map(([label, value]) => (
          <div key={label}>
            <dt>{label}</dt>
            <dd>{value}</dd>
          </div>
        ))}
    </dl>
  );
}

/** `columns`: [{ head, cell(row), main? }]. On a phone every row turns into a small card. */
export function Table({ columns, rows, rowKey, rowClass, label }) {
  return (
    <div className="table-wrap">
      <table aria-label={label}>
        <thead>
          <tr>
            {columns.map((c, i) => (
              <th key={i} scope="col">
                {c.head}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.map((row, i) => (
            <tr key={rowKey ? rowKey(row, i) : i} className={rowClass?.(row)}>
              {columns.map((c, j) => (
                <td
                  key={j}
                  data-head={c.head}
                  className={c.main ? "cell-main" : c.end ? "cell-end" : undefined}
                >
                  {c.cell(row, i)}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

export function Progress({ label, note, percent }) {
  const width = Math.min(100, Math.max(0, percent));
  return (
    <div className="progress">
      <div>
        <span>{label}</span>
        <small>{note ?? `${Math.round(percent)}%`}</small>
      </div>
      <div
        className="progress-track"
        role="progressbar"
        aria-label={label}
        aria-valuenow={Math.round(percent)}
        aria-valuemin={0}
        aria-valuemax={100}
      >
        <div style={{ width: `${width}%` }} />
      </div>
    </div>
  );
}

/** `steps`: [{ title, note, state }], state is done, current or todo. */
export function Steps({ steps }) {
  return (
    <ol className="steps">
      {steps.map(({ title, note, state }) => (
        <li key={title} className={`step-${state}`}>
          <i />
          <div>
            <strong>{title}</strong>
            <small>{note ?? { done: "مكتمل", current: "قيد التنفيذ", todo: "لم يبدأ" }[state]}</small>
          </div>
        </li>
      ))}
    </ol>
  );
}

/** Numbered pages with first and last arrows, as in the course list of the registration. */
export function Pager({ page, pages, onChange, label }) {
  if (pages < 2) return null;
  return (
    <nav className="pager pager-numbers" aria-label={label}>
      <button type="button" aria-label="الصفحة الأولى" disabled={page === 1} onClick={() => onChange(1)}>
        »
      </button>
      {Array.from({ length: pages }, (_, i) => i + 1).map((n) => (
        <button
          key={n}
          type="button"
          aria-label={`الصفحة ${n}`}
          aria-current={n === page ? "page" : undefined}
          onClick={() => onChange(n)}
        >
          {n}
        </button>
      ))}
      <button type="button" aria-label="الصفحة الأخيرة" disabled={page === pages} onClick={() => onChange(pages)}>
        «
      </button>
    </nav>
  );
}

export function Tabs({ items, value, onChange, label }) {
  return (
    <div className="tabs" role="tablist" aria-label={label}>
      {items.map(({ key, text }) => (
        <button
          key={key}
          type="button"
          role="tab"
          aria-selected={key === value}
          onClick={() => onChange(key)}
        >
          {text}
        </button>
      ))}
    </div>
  );
}

export function Field({ label, error, hint, as: Control = "input", ...rest }) {
  const id = useId();
  return (
    <div className="form-field">
      <label htmlFor={id}>{label}</label>
      <Control
        id={id}
        aria-invalid={Boolean(error)}
        aria-describedby={error || hint ? `${id}-note` : undefined}
        {...rest}
      />
      {(error || hint) && (
        <small id={`${id}-note`} className={error ? "form-error" : ""}>
          {error ?? hint}
        </small>
      )}
    </div>
  );
}

export function Modal({ title, text, onClose, onSubmit, children, actions }) {
  const box = useRef(null);
  const id = useId();
  useEffect(() => {
    const before = document.activeElement;
    box.current.querySelector("input:not([readonly]), textarea, button")?.focus();
    return () => before?.focus?.();
  }, []);

  const onKeyDown = (e) => {
    if (e.key === "Escape") onClose();
    if (e.key !== "Tab") return;
    const all = [...box.current.querySelectorAll("button:not(:disabled), input, textarea, select, a[href]")];
    const edge = e.shiftKey ? all[0] : all.at(-1);
    if (document.activeElement === edge) {
      e.preventDefault();
      (e.shiftKey ? all.at(-1) : all[0]).focus();
    }
  };

  return (
    <div className="modal-overlay" onMouseDown={(e) => e.target === e.currentTarget && onClose()}>
      <form
        ref={box}
        className="modal-box"
        role="dialog"
        aria-modal="true"
        aria-labelledby={id}
        noValidate
        onKeyDown={onKeyDown}
        onSubmit={(e) => {
          e.preventDefault();
          onSubmit?.();
        }}
      >
        <h2 id={id}>{title}</h2>
        {text && <p>{text}</p>}
        {children}
        <div className="modal-actions">{actions}</div>
      </form>
    </div>
  );
}
