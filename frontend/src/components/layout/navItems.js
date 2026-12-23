import {
  BookOpen,
  CalendarDays,
  ClipboardList,
  FileText,
  Home,
  Lightbulb,
  PenLine,
  SlidersHorizontal,
  Target,
  TriangleAlert,
  User,
  Users,
} from "lucide-react";

const STREAMING = { label: "رغبات التشعيب", path: "/streaming", icon: Target };

const ITEMS = [
  { label: "الرئيسية", path: "/dashboard", icon: Home },
  { label: "الملف الأكاديمي", path: "/academic-profile", icon: User },
  { label: "الخطة الدراسية", path: "/study-plan", icon: ClipboardList },
  { label: "المقررات الدراسية", path: "/courses", icon: BookOpen },
  { label: "المقررات الموصى بها", path: "/recommended-courses", icon: Lightbulb },
  { label: "تسجيل المقررات", path: "/course-registration", icon: PenLine },
  { label: "التسجيل الصيفي", path: "/summer-registration", icon: CalendarDays },
  { label: "السجل الأكاديمي", path: "/transcript", icon: FileText },
  { label: "المرشد الأكاديمي", path: "/advising", icon: Users },
  { label: "المخاطر وخطة التحسين", path: "/risks", icon: TriangleAlert },
  { label: "الإعدادات", path: "/settings", icon: SlidersHorizontal },
];

/** Only a student without a program yet chooses one (Article 11). */
export const studentNav = (profile) =>
  profile && !profile.program ? [...ITEMS.slice(0, 3), STREAMING, ...ITEMS.slice(3)] : ITEMS;
/** Every student page, for the title in the header. */
export const STUDENT_PAGES = [...ITEMS, STREAMING];
