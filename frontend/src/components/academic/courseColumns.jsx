import { Badge } from "../ui";
import { COURSE_KIND, PLAN_STATUS } from "../../utils/labels";
import { creditsText } from "../../utils/format";

/** The columns every table of courses shares. */
export const COURSE = { head: "المقرر", main: true, cell: (c) => c.name };
export const COURSE_WITH_REASON = {
  head: "المقرر والسبب",
  main: true,
  cell: (c) => (
    <>
      {c.name}
      {(c.blockReason ?? c.reason) && <small>{c.blockReason ?? c.reason}</small>}
    </>
  ),
};
export const CODE = { head: "الكود", cell: (c) => c.code ?? "---" };
export const CREDITS = { head: "الساعات", cell: (c) => creditsText(c.credits) };
export const PREREQUISITES = { head: "المتطلب", cell: (c) => c.prerequisites.join("، ") || "---" };
export const KIND = { head: "النوع", cell: (c) => <Badge {...COURSE_KIND[c.kind]} /> };
export const PLAN_STATE_COLUMN = {
  head: "الحالة",
  end: true,
  cell: (c) => <Badge {...PLAN_STATUS[c.status]} />,
};
export const status = (text, type) => ({
  head: "الحالة",
  end: true,
  cell: () => <Badge text={text} type={type} />,
});
export const action = (cell) => ({ head: "", end: true, cell });
export const byCourse = (c) => c.courseId;
export const blocked = (c) => (c.isEligible === false ? "row-blocked" : undefined);
