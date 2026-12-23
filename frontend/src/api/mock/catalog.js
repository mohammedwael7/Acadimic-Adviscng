/** Demo courses, plan and results. The names, codes and credits follow the revised Figma design. */

// code, name, credits, prerequisites
const ROWS = `
ر101|تفاضل وتكامل (1)|3|
ر103|استاتيكا (1)|3|
ف101|خواص مادة|3|
ف103|ضوء هندسي|3|
ك101|كيمياء عامة (1)|3|
ع1|لغة إنجليزية|2|
ع2|حقوق الإنسان|2|
ر102|جبر وهندسة تحليلية|3|
ر104|ديناميكا (1)|3|
ف104|صوت وحرارة|3|
ف106|كهرباء ومغناطيسية|3|
ك102|كيمياء عامة (2)|3|
ع3|ثقافة بيئية|2|
ع6|التفكير العلمي|2|
ر211|تفاضل وتكامل (2)|3|ر101
ر213|معادلات تفاضلية عادية|3|ر101
ر243|النظرية الإحصائية|3|ر101
ر261|أساسيات برمجة هيكلية|3|
ر263|نظم قواعد بيانات|3|
ر265|بناء الحاسب|3|
ر216|تحليل عددي (1)|3|ر211
ر242|نظرية الاحتمالات (1)|3|ر243
ر262|برمجة شيئية|3|ر261
ر264|شبكات حاسب (1)|3|
ر266|مقدمة نظم معلومات|3|ر261
ر212|جبر خطي (1)|3|ر102
ر311|جبر مجرد (1)|3|ر212
ر361|تصميم وتحليل خوارزميات|3|ر262
ر363|برمجة ويب|3|ر262
ر365|نظم تشغيل|3|ر265
ر367|شبكات حاسب (2)|3|ر264
ر315|نظرية المعادلات التفاضلية العادية|3|ر213
ر319|تحليل عددي (2)|3|ر216
ر362|نظم تشغيل متقدم|3|ر367
ر364|رسومات حاسب|3|ر262
ر366|مشروع برمجة ويب|3|ر363
ر368|نظرية الرسومات|3|ر262
ر372|البرمجة المنطقية|3|ر262
ر318|بحوث عمليات|3|ر102
ر401|بحث ومقال|1|
ر461|اللغات الصورية|3|ر262
ر463|ذكاء اصطناعي|3|ر372
ر467|المعالجات المتوازية|3|ر365
ر469|معالجة الإشارات|3|ر262
ر471|رسومات حاسب متقدم|3|ر364
ر465|معالجة الصور|2|ر262
ر402|بحث ومقال|1|
ر462|الشبكات العصبية|3|ر364
ر464|المترجمات|2|ر461
ر466|الشبكات اللاسلكية|3|ر367
ر468|إدارة الشبكات|3|ر367
ر472|قواعد بيانات متقدمة|3|ر263
ر474|ذكاء اصطناعي متقدم|3|ر463
`;

export const COURSES = ROWS.trim()
  .split("\n")
  .map((row, i) => {
    const [code, name, credits, prerequisites] = row.split("|");
    return {
      courseId: i + 1,
      code,
      name,
      credits: Number(credits),
      prerequisites: prerequisites ? prerequisites.split(" ") : [],
    };
  });

const BY_CODE = new Map(COURSES.map((c) => [c.code, c]));
export const course = (code) => BY_CODE.get(code);
export const courseById = (id) => COURSES.find((c) => c.courseId === Number(id));

// `*` marks an elective, and `-` a free elective slot of 3 hours.
export const PLAN = [
  [1, "First", "ر101 ر103 ف101 ف103 ك101 ع1 ع2"],
  [1, "Second", "ر102 ر104 ف104 ف106 ك102 ع3 ع6"],
  [2, "First", "ر211 ر213 ر243 ر261 ر263 ر265"],
  [2, "Second", "ر216 ر242 ر262 ر264 ر266 ر212*"],
  [3, "First", "ر311 ر361 ر363 ر365 ر367 -"],
  [3, "Second", "ر362 ر364 ر366 ر368 ر372 ر318*"],
  [4, "First", "ر401 ر461 ر463 ر467 ر469 ر471 ر465*"],
  [4, "Second", "ر402 ر462 ر464 ر466 ر468 ر472 ر474*"],
].map(([level, term, codes]) => ({ level, term, codes: codes.split(" ") }));

// code:mark:points
export const AHMED_RESULTS = [
  [
    "2024/2025",
    1,
    "First",
    "شعبة الرياضيات",
    "ع1:84:6.8 ع2:88:7.6 ر101:82:9.6 ر103:76:7.8 ف101:79:8.7 ف103:75:7.5 ك101:81:9.3",
  ],
  [
    "2024/2025",
    1,
    "Second",
    "شعبة الرياضيات",
    "ع3:86:7.2 ع6:85:7.0 ر102:80:9.0 ر104:73:6.9 ف104:78:8.4 ف106:74:7.2 ك102:79:8.7",
  ],
  [
    "2025/2026",
    2,
    "First",
    "علوم الحاسب",
    "ر211:77:8.1 ر213:71:6.3 ر243:48:0 ر261:92:12.6 ر263:87:11.1 ر265:82:9.6",
  ],
  ["2025/2026", 2, "Second", "علوم الحاسب", "ر216:72:6.6 ر262:88:11.4 ر264:78:8.4 ر266:85:10.5 ر212:75:7.5"],
];

/** The published scale of Article 20: a grade point out of 5. */
const grade = (point) =>
  point >= 3.5 ? "ممتاز" : point >= 2.5 ? "جيد جدًا" : point >= 1.5 ? "جيد" : point >= 1 ? "مقبول" : "راسب";

const round = (n, digits) => Number(n.toFixed(digits));

function totals(rows) {
  const sum = (read) => rows.reduce((all, row) => all + read(row), 0);
  const credits = sum((r) => r.credits);
  const points = round(
    sum((r) => r.points),
    1,
  );
  return {
    marks: sum((r) => r.mark),
    maxMarks: rows.length * 100,
    percent: round(sum((r) => r.mark) / rows.length, 2),
    grade: grade(points / credits),
    points,
    credits,
    earnedCredits: sum((r) => (r.isPassed ? r.credits : 0)),
    gpa: round(points / credits, 2),
  };
}

export function transcript(results) {
  const all = [];
  const terms = results.map(([academicYear, level, term, department, rows]) => {
    const courses = rows.split(" ").map((row) => {
      const [code, mark, points] = row.split(":");
      const { courseId, name, credits } = course(code);
      return {
        courseId,
        code,
        name,
        credits,
        maxMark: 100,
        minMark: 60,
        mark: Number(mark),
        points: Number(points),
        grade: grade(Number(points) / credits),
        isPassed: Number(mark) >= 60,
      };
    });
    all.push(...courses);
    return {
      academicYear,
      level,
      term,
      department,
      courses,
      semester: totals(courses),
      cumulative: totals(all),
    };
  });
  const sum = all.length ? totals(all) : { gpa: null, earnedCredits: 0, credits: 0, points: 0 };
  return {
    summary: {
      cgpa: sum.gpa,
      earnedCredits: sum.earnedCredits,
      gpaCredits: sum.credits,
      qualityPoints: sum.points,
    },
    terms,
  };
}

const programs = (firstId, names) =>
  names.split("،").map((name, i) => ({ programId: firstId + i, name: name.trim() }));

export const MATH_PROGRAMS = programs(
  1,
  "علوم حاسب، رياضيات / علوم حاسب، رياضيات، فيزياء / علوم حاسب، رياضيات / إحصاء، رياضيات / فيزياء، فيزياء، فيزياء / فيزياء حيوية، فيزياء / كيمياء، كيمياء، كيمياء / علوم حاسب",
);
export const SCIENCE_PROGRAMS = programs(
  21,
  "كيمياء، ميكروبيولوجي، كيمياء حيوية، تقنية حيوية، كيمياء / علوم حاسب، كيمياء / كيمياء حيوية، نبات، نبات / كيمياء، ميكروبيولوجي / كيمياء، علم الحيوان، علم الحشرات، استزراع مائي، علوم بيئية، حيوان / كيمياء، حشرات / كيمياء، جيولوجيا، جيوفيزياء، جيولوجيا البترول والمياه، جيولوجيا / كيمياء",
);
