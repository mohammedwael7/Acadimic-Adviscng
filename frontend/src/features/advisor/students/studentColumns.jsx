import { gpaText, levelName } from "../../../shared/utils/format";
import { riskBadge } from "../../../shared/utils/labels";
import { Badge, Button } from "../../../shared/ui";

/** The advisor sees the university number, as in the design. The national id stays hidden from advisors. */
export const STUDENT = { head: "اسم الطالب", main: true, cell: (s) => s.fullName ?? s.studentName };
export const NUMBER = { head: "الرقم الجامعي", cell: (s) => s.studentNumber ?? "—" };
export const PROGRAM = { head: "البرنامج", cell: (s) => s.programName ?? "—" };
export const LEVEL = { head: "المستوى", cell: (s) => levelName(s.level) };

export const STUDENT_COLUMNS = [
  STUDENT,
  NUMBER,
  PROGRAM,
  LEVEL,
  { head: "المعدل التراكمي", cell: (s) => gpaText(s.cgpa) },
  { head: "الحالة الأكاديمية", cell: (s) => <Badge {...riskBadge(s.isAtRisk)} /> },
  {
    head: "الإجراءات",
    end: true,
    cell: (s) => (
      <Button small arrow to={`/advisor/students/${s.studentId}`}>
        عرض الملف
      </Button>
    ),
  },
];
