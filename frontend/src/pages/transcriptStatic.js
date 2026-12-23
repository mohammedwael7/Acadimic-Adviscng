// بيانات ثابتة مؤقتة زي تصميم الديزاينر، لحد ما الباك يرجّع السجل الحقيقي

// true = بيانات ثابتة زي التصميم (مؤقتًا) | false = من الـ service والباك
// بيأثر على سجل الطالب وتاب السجل عند المرشد مع بعض
export const USE_STATIC = false;

const c = (code, name, score, points, grade, status = "passed") => ({
  id: code, code, name, hours: 3, max: 100, min: 60, score, points, grade, status,
});

const base = { department: "علوم الحاسب", level: "المستوى الأول" };
const base2 = { department: "علوم الحاسب", level: "المستوى الثاني" };

export const TRANSCRIPT_STATIC = {
  summary: {
    gpa: "3.20",
    earnedHours: 72,
    gpaHours: 75,
    registeredHours: 3,
    qualityPoints: 240,
  },
  terms: [
    {
      id: "24-25-1", academicYear: "2024-2025", term: "الفصل الأول", ...base,
      cumulative: { total: 489, max: 600, percent: 81.5, grade: "جيد جدًا", points: 60, hours: 18 },
      semester:   { total: 489, max: 600, percent: 81.5, grade: "جيد جدًا", points: 60, hours: 18 },
      courses: [
        c("CS101", "مقدمة في الحاسب", 90, 12.0, "ممتاز"),
        c("CS102", "البرمجة 1", 92, 12.0, "ممتاز"),
        c("MA101", "الرياضيات 1", 85, 10.5, "ممتاز"),
        c("PH101", "الفيزياء", 82, 10.5, "جيد جدًا"),
        c("HU101", "اللغة الإنجليزية 1", 75, 9.0, "جيد جدًا"),
        c("HU102", "حقوق الإنسان", 65, 6.0, "جيد"),
      ],
    },
    {
      id: "24-25-2", academicYear: "2024-2025", term: "الفصل الثاني", ...base,
      cumulative: { total: 1018, max: 1300, percent: 78.31, grade: "جيد جدًا", points: 120, hours: 36 },
      semester:   { total: 529, max: 700, percent: 75.57, grade: "جيد جدًا", points: 60, hours: 18 },
      courses: [
        c("CS103", "البرمجة 2", 90, 12.0, "ممتاز"),
        c("CS104", "المنطق الرقمي", 92, 12.0, "ممتاز"),
        c("MA102", "الرياضيات 2", 85, 10.5, "ممتاز"),
        c("MA103", "الجبر الخطي", 82, 10.5, "جيد جدًا"),
        c("HU103", "اللغة الإنجليزية 2", 75, 9.0, "جيد جدًا"),
        c("HU104", "مهارات الاتصال", 65, 6.0, "جيد"),
        c("EL201", "مقدمة في الرسوميات", 40, 0.0, "راسب", "failed"),
        c("EL202", "مبادئ الإدارة", null, 0.0, "", "withdrawn"),
      ],
    },
    {
      id: "25-26-1", academicYear: "2025-2026", term: "الفصل الأول", ...base2,
      cumulative: { total: 1514, max: 1900, percent: 79.68, grade: "جيد جدًا", points: 180, hours: 54 },
      semester:   { total: 496, max: 600, percent: 82.67, grade: "جيد جدًا", points: 60, hours: 18 },
      courses: [
        c("CS201", "هياكل البيانات", 94, 12.0, "ممتاز"),
        c("CS202", "البرمجة الشيئية", 90, 12.0, "ممتاز"),
        c("CS203", "تنظيم الحاسب", 86, 10.5, "ممتاز"),
        c("MA201", "الرياضيات المتقطعة", 82, 10.5, "جيد جدًا"),
        c("MA202", "الاحتمالات", 76, 9.0, "جيد جدًا"),
        c("HU201", "كتابة التقارير", 68, 6.0, "جيد"),
      ],
    },
    {
      id: "25-26-2", academicYear: "2025-2026", term: "الفصل الثاني", ...base2,
      cumulative: { total: 2019, max: 2500, percent: 80.76, grade: "جيد جدًا", points: 240, hours: 72 },
      semester:   { total: 505, max: 600, percent: 84.17, grade: "جيد جدًا", points: 60, hours: 18 },
      courses: [
        c("CS204", "تحليل الخوارزميات", 95, 12.0, "ممتاز"),
        c("CS205", "نظرية الحوسبة", 91, 12.0, "ممتاز"),
        c("CS206", "قواعد البيانات 1", 88, 10.5, "ممتاز"),
        c("CS207", "معمارية الحاسب", 84, 10.5, "جيد جدًا"),
        c("MA203", "الطرق العددية", 78, 9.0, "جيد جدًا"),
        c("HU202", "الاقتصاد الهندسي", 69, 6.0, "جيد"),
      ],
    },
  ],
};