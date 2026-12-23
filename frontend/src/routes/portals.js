/** The first screen of every role. The coordinator and the admin get their screens in Phase 2. */
export const HOME = { Student: "/dashboard", AcademicAdvisor: "/advisor/dashboard" };
export const homeOf = (role) => HOME[role] ?? "/unavailable";
