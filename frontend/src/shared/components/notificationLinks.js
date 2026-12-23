/** The page a notification opens. The ids are proposed fields: without them the list of that subject opens. */
const STUDENT = {
  Registration: "/course-registration",
  Recommendation: "/recommended-courses",
  ImprovementPlan: "/risks",
  Risk: "/risks",
  Warning: "/risks",
  Streaming: "/streaming",
  Meeting: "/advising",
  Results: "/transcript",
};

export const studentLink = (n) => STUDENT[n.category] ?? null;

export function advisorLink(n) {
  if (n.category === "Meeting") return n.meetingId ? `/advisor/meetings/${n.meetingId}` : "/advisor/meetings";
  if (n.category === "Streaming")
    return n.studentId ? `/advisor/dashboard?streaming=${n.studentId}` : "/advisor/dashboard";
  if (!n.studentId) return "/advisor/students";
  const tab = {
    Registration: "registration",
    Warning: "improvement",
    Risk: "improvement",
    ImprovementPlan: "improvement",
  }[n.category];
  return `/advisor/students/${n.studentId}${tab ? `?tab=${tab}` : ""}`;
}
