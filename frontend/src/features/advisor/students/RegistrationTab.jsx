import { CalendarDays } from "lucide-react";
import { useApi } from "../../../shared/hooks/useApi";
import { getEnrollments } from "../../../shared/services/students";
import { creditsText, dateText, dateTimeText, semesterName } from "../../../shared/utils/format";
import { CODE, CREDITS, KIND, byCourse, status } from "../../../shared/academic/courseColumns";
import { Alert, Card, Details, Empty, Loaded, Table } from "../../../shared/ui";

const COLUMNS = [
  { head: "اسم المقرر", main: true, cell: (c) => c.name },
  CODE,
  CREDITS,
  KIND,
  status("مسجل", "success"),
];

function RegistrationTab({ profile }) {
  const id = profile.studentId;
  const query = useApi(() => getEnrollments(id), id);
  return (
    <Loaded query={query}>
      {({ semester, items, totalCredits, confirmedAt, history }) => (
        <>
          <Alert title="للاطلاع فقط">
            <p>المراجعة الإرشادية للاطلاع، وليست خطوة اعتماد إلزامية.</p>
          </Alert>
          {items.length ? (
            <>
              <Card title="ملخص التسجيل" badge={{ text: "مؤكد", type: "success" }}>
                <Details
                  rows={[
                    ["الفصل الدراسي", semesterName(semester)],
                    ["عدد المقررات", items.length],
                    ["الساعات المسجلة", creditsText(totalCredits)],
                    ["تاريخ التسجيل", dateText(confirmedAt)],
                  ]}
                />
              </Card>
              <Card title="المقررات المسجلة">
                <Table label="المقررات المسجلة" rows={items} columns={COLUMNS} rowKey={byCourse} />
              </Card>
            </>
          ) : (
            <Empty
              icon={CalendarDays}
              title="لم يسجل الطالب مقررات هذا الفصل بعد"
              text={semesterName(semester)}
            />
          )}
          {history.length > 0 && (
            <Card title="سجل التغييرات">
              <ul className="rows">
                {history.map((h, i) => (
                  <li key={i}>
                    <div className="grow">
                      <strong>{h.event}</strong>
                      <small>{dateTimeText(h.at)}</small>
                    </div>
                  </li>
                ))}
              </ul>
            </Card>
          )}
        </>
      )}
    </Loaded>
  );
}

export default RegistrationTab;
