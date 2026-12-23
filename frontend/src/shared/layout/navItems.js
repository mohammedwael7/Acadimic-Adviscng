import {
  Home, User, ClipboardList, BookOpen, PenLine, FileText,
  GraduationCap, Users, Bell, SlidersHorizontal,
} from "lucide-react";

export const NAV_ITEMS = [
  { label: "الرئيسية", path: "/dashboard", icon: Home },
  { label: "الملف الأكاديمي", path: "/academic-profile", icon: User },
  { label: "الخطة الدراسية", path: "/study-plan", icon: ClipboardList },
  { label: "المقررات الدراسية", path: "/courses", icon: BookOpen },
  { label: "تسجيل المقررات", path: "/course-registration", icon: PenLine },
  { label: "السجل الأكاديمي", path: "/transcript", icon: FileText },
  { label: "التقدم نحو التخرج", path: "/graduation-progress", icon: GraduationCap },
  { label: "المرشد الأكاديمي", path: "/advising", icon: Users },
  { label: "الإشعارات", path: "/notifications", icon: Bell },
  { label: "الإعدادات", path: "/settings", icon: SlidersHorizontal },
];