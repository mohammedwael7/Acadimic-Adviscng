import { Info } from "lucide-react";

// تسجيل المواد للطالب (عرض فقط للمرشد): ملخص التسجيل + المقررات المسجلة + سجل التغييرات

const STATUS = {
  confirmed: { label: "مؤكد", tone: "success" },
  submitted: { label: "قيد المراجعة", tone: "warning" },
  draft: { label: "مسودة", tone: "neutral" },
};

const BANNER = {
  confirmed: "أرسل الطالب هذا التسجيل للمراجعة الإرشادية للاطلاع، وليست خطوة اعتماد إلزامية.",
  submitted: "أرسل الطالب هذا التسجيل وهو بانتظار التحقق من متطلبات المقررات.",
  draft: "هذا التسجيل ما زال مسودة ولم يرسله الطالب بعد.",
};

const fmtDate = (iso, withYear = true) =>
  new Date(iso).toLocaleDateString("ar-EG", {
    day: "numeric",
    month: "long",
    ...(withYear ? { year: "numeric" } : {}),
  });

const fmtTime = (iso) =>
  new Date(iso).toLocaleTimeString("ar-EG", { hour: "numeric", minute: "2-digit" });

const arNum = (n) => Number(n).toLocaleString("ar-EG", { useGrouping: false });

function Info4({ label, value }) {
  return (
    <div className="sp-field">
      <span>{label}</span>
      <strong>{value ?? "—"}</strong>
    </div>
  );
}

function StudentRegistration({ registration, term = "", academicYear = "" }) {
  const termName = term.replace("الفصل ", "");
  const years = academicYear.split("/").map(arNum).join(" / ");
  const semesterLabel = `${termName} ${years}`.trim();
  if (!registration) {
    return (
      <section className="sp-card">
        <p className="sp-empty">لم يسجّل الطالب أي مقررات للفصل الحالي بعد.</p>
      </section>
    );
  }

  const st = STATUS[registration.status] ?? STATUS.draft;
  const { courses, history } = registration;

  return (
    <div className="sp-stack">
      <section className="sp-card">
        <div className="sp-card-head">
          <h2>ملخص التسجيل</h2>
          <span className={`sp-badge sp-badge-dot ${st.tone}`}>{st.label}</span>
        </div>

        <div className="sp-fields sp-fields--4">
          <Info4 label="الفصل الدراسي" value={semesterLabel} />
          <Info4
            label="تاريخ الإرسال"
            value={registration.submittedAt ? fmtDate(registration.submittedAt) : "لم يُرسل بعد"}
          />
          <Info4 label="الساعات المسجلة" value={registration.registeredCredits} />
          <Info4 label="عدد المقررات" value={courses.length} />
        </div>

        <div className="sp-banner">
          <Info size={14} />
          <span>{BANNER[registration.status]}</span>
        </div>
      </section>

      <section className="sp-card">
        <h2>المقررات المسجلة</h2>
        <p className="sp-note-text">تم تسجيل هذه المقررات للفصل الدراسي {termName} (تعديل التسجيل) لاجراء تغيرات.</p>
        <div className="sp-table-wrap">
          <table className="sp-table sp-table--compact">
            <thead>
              <tr>
                <th>اسم المقرر</th>
                <th style={{ width: "16%" }}>كود المقرر</th>
                <th style={{ width: "13%" }}>الساعات</th>
                <th style={{ width: "14%" }}>نوع المقرر</th>
                <th style={{ width: "14%" }}>الحالة</th>
              </tr>
            </thead>
            <tbody>
              {courses.map((c) => (
                <tr key={c.id}>
                  <td>{c.name}</td>
                  <td>{c.code}</td>
                  <td>{c.hours === 1 ? "ساعة" : c.hours === 2 ? "ساعتان" : `${c.hours} ساعات`}</td>
                  <td>{c.type}</td>
                  <td>
                    <span className="sp-badge success">مسجل</span>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      <section className="sp-card">
        <h2>سجل التغييرات</h2>
        <ul className="sp-log">
          {history.map((h) => (
            <li key={h.id}>
              <span>{h.text}</span>
              <time dateTime={h.at}>
                {fmtDate(h.at, false)} · {fmtTime(h.at)}
              </time>
            </li>
          ))}
        </ul>
      </section>
    </div>
  );
}

export default StudentRegistration;