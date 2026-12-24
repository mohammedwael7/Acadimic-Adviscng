import {
  ClipboardList,
  FileText,
  Home,
  Lightbulb,
  PenLine,
  Target,
  TriangleAlert,
  User,
  Users,
} from "lucide-react";

/** Only what has a screen today. The names are the ones of the menus inside the system. */
export const FEATURES = {
  student: [
    {
      id: "profile",
      icon: User,
      title: "الملف الأكاديمي",
      text: "بياناتك ومعدلك التراكمي، وما أنجزته من كل متطلب من متطلبات التخرج.",
    },
    {
      id: "study-plan",
      icon: ClipboardList,
      title: "الخطة الدراسية",
      text: "كل مقررات برنامجك وحالة كل مقرر: مجتاز أو قيد الدراسة أو متبقٍ.",
    },
    {
      id: "streaming",
      icon: Target,
      title: "رغبات التشعيب",
      text: "رتّب البرامج المتاحة لشعبتك حسب رغبتك، ثم تابع نتيجة التوزيع.",
    },
    {
      id: "recommended",
      icon: Lightbulb,
      title: "المقررات الموصى بها",
      text: "خطة مقترحة للفصل من خطتك ونتائجك، تضيفها إلى التسجيل بضغطة واحدة.",
    },
    {
      id: "registration",
      icon: PenLine,
      title: "تسجيل المقررات",
      text: "سجّل للفصل الدراسي أو الصيفي، ويراجع النظام المتطلبات السابقة وحد الساعات.",
    },
    {
      id: "transcript",
      icon: FileText,
      title: "السجل الأكاديمي",
      text: "نتائجك المعتمدة فصلًا بفصل، مع معدل كل فصل والمعدل التراكمي.",
    },
    {
      id: "advising",
      icon: Users,
      title: "المرشد الأكاديمي",
      text: "اطلب لقاءً واكتب موضوعه، ويصلك إشعار عندما يحدد مرشدك الموعد.",
    },
    {
      id: "risks",
      icon: TriangleAlert,
      title: "المخاطر وخطة التحسين",
      text: "اعرف ما يهدد تقدمك وسببه، واتبع خطة التحسين التي يضعها لك مرشدك.",
    },
  ],
  advisor: [
    {
      id: "advisor-home",
      icon: Home,
      title: "لوحة التحكم",
      text: "الحالات التي تحتاج إلى إجراء قريب، واللقاءات القادمة، وآخر نشاط للتسجيل.",
    },
    {
      id: "advisor-students",
      icon: Users,
      title: "ملفات الطلاب",
      text: "ملف كل طالب مسند إليك: خطته وسجله وتسجيله والمخاطر التي تواجهه.",
    },
    {
      id: "advisor-plan",
      icon: TriangleAlert,
      title: "خطط التحسين",
      text: "ضع خطة للطالب المتعثر: إعادة مقرر، أو تقديم متطلب سابق، أو تعديل العبء.",
    },
    {
      id: "advisor-meetings",
      icon: ClipboardList,
      title: "اللقاءات",
      text: "استقبل طلبات اللقاء، وحدد الموعد والمكان أو اعتذر مع ذكر السبب.",
    },
  ],
};
