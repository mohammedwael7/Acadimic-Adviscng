import { gpaText, levelName } from "../../../shared/utils/format";
import { riskBadge } from "../../../shared/utils/labels";
import { Badge, Button } from "../../../shared/ui";

/**
 * There is no number of the student here. The code is the password, and the national id is enough to get the code.
 */
export const STUDENT = { head: "اسم الطالب", main: true, cell: (s) => s.fullName ?? s.studentName };
export const PROGRAM = { head: "البرنامج", cell: (s) => s.programName ?? "—" };
export const LEVEL = { head: "المستوى", cell: (s) => levelName(s.level) };

export const STUDENT_COLUMNS = [
  STUDENT,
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
