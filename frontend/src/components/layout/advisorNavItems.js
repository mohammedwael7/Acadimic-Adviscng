import { Home, Users, ClipboardList, Bell, SlidersHorizontal } from "lucide-react";

export const ADVISOR_NAV = [
  { label: "الرئيسية", path: "/advisor/dashboard", icon: Home },
  { label: "الطلاب", path: "/advisor/students", icon: Users },
  { label: "اللقاءات", path: "/advisor/meetings", icon: ClipboardList },
  { label: "الإشعارات", path: "/advisor/notifications", icon: Bell },
  { label: "الإعدادات", path: "/advisor/settings", icon: SlidersHorizontal },
];