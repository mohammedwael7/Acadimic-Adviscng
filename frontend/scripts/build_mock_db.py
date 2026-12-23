"""
يبني src/mock/data/backendData.json: بيانات تجريبية على شكل جداول زي الداتا بيز.

ليه سكربت؟ عشان الدرجات تتكتب مرة واحدة والباقي (المعدلات، الإنذارات، المستوى) يتحسب
بقواعد اللايحة، فالأرقام تفضل متسقة. السكربت بيتأكد إن كل طالب بيمثل الحالة المطلوبة.

التشغيل (من فولدر frontend):  python3 scripts/build_mock_db.py

المصدر: لائحة كلية العلوم - جامعة الزقازيق 2015 (docs/)
  - المستوى الأول لشعبة الرياضيات: جدول متطلبات الكلية (ص 11) + متطلبات الجامعة
  - برنامج رياضيات (ر): المستويات 2-4 (ص 18-20)
  - مادة 9 (146 ساعة) | مادة 10 (النقل بين المستويات) | مادة 14 (العبء)
  - مادة 15 (الانسحاب) | مادة 20 (التقديرات) | مادة 22 (الإنذار)
"""
import json
import random
from pathlib import Path

OUT = Path(__file__).resolve().parent.parent / "src" / "mock" / "data" / "backendData.json"

# ---------------------------------------------------------------- اللايحة
REGULATIONS = {
    "source": "لائحة كلية العلوم - جامعة الزقازيق (2015)",
    "graduationCredits": {"value": 146, "article": 9},
    "universityCredits": {"value": 8, "article": 9},
    "collegeCredits": {"value": 30, "article": 9, "note": "شعبة الرياضيات: 12 رياضيات + 12 فيزياء + 6 كيمياء"},
    "majorCredits": {"value": 108, "article": 9},
    "courseLoad": {"min": 14, "max": 19, "article": 14},
    "lowGpaLoad": {"gpaBelow": 1.0, "max": 14, "article": 14},
    "finalSemesterExtra": {"credits": 3, "requiresCollegeApproval": True, "article": 14},
    "addDrop": {"untilTeachingWeek": 1, "requiresAdvisor": True, "article": 15},
    "withdrawal": {"untilTeachingWeek": 6, "requiresAdvisorOpinion": True, "recordedAs": "منسحب", "article": 15},
    "warning": {"gpaBelow": 1.0, "article": 22,
                "steps": ["إنذار أول", "إنذار ثاني ويصبح مراقبًا أكاديميًا (الحد الأدنى 14 ساعة فقط)", "فصل من الكلية"]},
    "progression": {"article": 10, "levels": {
        "2": {"passedCourses": 8, "orCredits": 24, "from": "مقررات المستوى الأول"},
        "3": {"passedCourses": 10, "orCredits": 30, "from": "مقررات المستوى الثاني", "andAllOf": [1]},
        "4": {"passedCourses": 10, "orCredits": 30, "from": "مقررات المستوى الثالث", "andAllOf": [1, 2]},
    }, "excludesUniversityRequirements": True},
    "passMark": {"value": 60, "max": 100, "article": 20},
}

# مادة 20: التقدير والنقاط (النقاط = (الدرجة - 50) / 10 للناجح، صفر للراسب)
GRADE_SCALE = [
    {"key": "excellent", "nameAr": "ممتاز", "minScore": 85, "maxScore": 100, "minPoints": 3.5, "maxPoints": 5.0},
    {"key": "veryGood", "nameAr": "جيد جدًا", "minScore": 75, "maxScore": 84, "minPoints": 2.5, "maxPoints": 3.4},
    {"key": "good", "nameAr": "جيد", "minScore": 65, "maxScore": 74, "minPoints": 1.5, "maxPoints": 2.4},
    {"key": "pass", "nameAr": "مقبول", "minScore": 60, "maxScore": 64, "minPoints": 1.0, "maxPoints": 1.4},
    {"key": "fail", "nameAr": "راسب", "minScore": 0, "maxScore": 59, "minPoints": 0, "maxPoints": 0},
]


def points(score):
    return round((score - 50) / 10, 1) if score >= 60 else 0.0


# ---------------------------------------------------------------- المقررات
# (رمز، اسم، ساعات، متطلبات، مستوى، فصل، تصنيف، اختياري؟)
COURSES = []


def add(level, term, category, rows, elective=False):
    for code, name, hours, pre in rows:
        COURSES.append({"code": code, "nameAr": name, "credits": hours, "prerequisites": pre,
                        "level": level, "term": term, "category": category, "isElective": elective})


# متطلبات الجامعة (أي مستوى، تُدرس في المستوى الأول هنا)
add(1, 1, "university", [("ع1", "لغة إنجليزية", 2, [])])
add(1, 2, "university", [("ع2", "حقوق الإنسان", 2, [])])
add(1, 1, "university", [("ع3", "ثقافة بيئية", 2, []), ("ع5", "مبادئ القانون وقانون المهنة", 2, []),
                          ("ع7", "إدارة المشروعات", 2, [])], elective=True)
add(1, 2, "university", [("ع4", "تاريخ وفلسفة العلوم", 2, []), ("ع6", "التفكير العلمي", 2, []),
                          ("ع8", "أخلاقيات وآداب المهنة", 2, [])], elective=True)
# متطلبات الكلية - شعبة الرياضيات - المستوى الأول
add(1, 1, "college", [("ر101", "تفاضل وتكامل (1)", 3, []), ("ر103", "استاتيكا (1)", 3, []),
                      ("ف101", "خواص مادة", 3, []), ("ف103", "ضوء هندسي", 3, []),
                      ("ك101", "كيمياء عامة (1)", 3, [])])
add(1, 2, "college", [("ر102", "جبر وهندسة تحليلية", 3, []), ("ر104", "ديناميكا (1)", 3, []),
                      ("ف104", "صوت وحرارة", 3, []), ("ف106", "كهرباء ومغناطيسية", 3, []),
                      ("ك102", "كيمياء عامة (2)", 3, [])])
# برنامج رياضيات (ر)
add(2, 1, "major", [("ر211", "تفاضل وتكامل (2)", 3, ["ر101"]), ("ر213", "معادلات تفاضلية عادية", 3, ["ر101"]),
                    ("ر215", "هندسة فراغية", 3, ["ر102"]), ("ر231", "استاتيكا (2)", 3, ["ر103"]),
                    ("ر233", "ديناميكا (2)", 3, ["ر104"]), ("ر235", "النظرية النسبية الخاصة", 3, ["ر104"])])
add(2, 2, "major", [("ر212", "جبر خطي (1)", 3, ["ر102"]), ("ر214", "تحليل رياضي", 3, ["ر211"]),
                    ("ر216", "تحليل عددي (1)", 3, ["ر211"]), ("ر232", "ميكانيكا الجسم الجاسئ", 3, ["ر233"]),
                    ("ر234", "تحليل المتجهات", 3, ["ر231"])])
add(2, 2, "major", [("ر218", "دوال خاصة", 3, ["ر213"]), ("ر222", "حساب المتغيرات", 3, ["ر213"])], elective=True)
add(3, 1, "major", [("ر311", "جبر مجرد (1)", 3, ["ر212"]), ("ر313", "تحليل حقيقي", 3, ["ر214"]),
                    ("ر331", "الكتروستاتيكا", 3, ["ر231"]), ("ر333", "ميكانيكا تحليلية", 3, ["ر232"]),
                    ("ر335", "تحليل الممتدات ونسبية عامة", 3, ["ر234"])])
add(3, 1, "major", [("ر315", "نظرية المعادلات التفاضلية العادية", 3, ["ر213"]), ("ر317", "جبر خطي (2)", 3, ["ر212"]),
                    ("ر319", "تحليل عددي (2)", 3, ["ر216"])], elective=True)
add(3, 2, "major", [("ر312", "جبر مجرد (2)", 3, ["ر311"]), ("ر314", "توبولوجي (1)", 3, ["ر311"]),
                    ("ر316", "هندسة تفاضلية", 3, ["ر101"]), ("ر332", "ميكانيكا الكم (1)", 3, ["ر333"]),
                    ("ر334", "نظرية المرونة (1)", 3, ["ر232", "ر335"])])
add(3, 2, "major", [("ر318", "بحوث عمليات", 3, ["ر102"]), ("ر322", "طرق رياضية", 3, ["ر211", "ر213"])], elective=True)
add(4, 1, "major", [("ر401", "بحث ومقال (ر. بحتة)", 1, []), ("ر411", "معادلات تفاضلية جزئية (1)", 3, ["ر211", "ر213"]),
                    ("ر413", "تحليل دالي", 3, ["ر313"]), ("ر415", "تحليل مركب", 3, ["ر313"]),
                    ("ر431", "ميكانيكا احصائية", 2, ["ر333"]), ("ر433", "نظرية الموائع (1)", 3, ["ر232"])])
add(4, 1, "major", [("ر435", "ميكانيكا الكم (2)", 3, ["ر332"]), ("ر437", "نظرية المرونة (2)", 3, ["ر334"])], elective=True)
add(4, 2, "major", [("ر402", "بحث ومقال (ر. تطبيقية)", 1, []), ("ر412", "معادلات تكاملية", 3, ["ر413"]),
                    ("ر414", "نظرية المقياس", 2, ["ر313"]), ("ر432", "نظرية الجوامد", 3, ["ر333"]),
                    ("ر434", "الكتروديناميكا", 3, ["ر333"]), ("ر436", "نظرية الموائع (2)", 3, ["ر433"])])
add(4, 2, "major", [("ر416", "معادلات تفاضلية جزئية (2)", 3, ["ر411"]), ("ر418", "توبولوجي (2)", 3, ["ر314"])], elective=True)

C = {c["code"]: c for c in COURSES}


def plan_courses(level, term, elective_pick=0):
    """مقررات فصل في الخطة: الإجباري + اختياري واحد (أو مقرر جامعة إجباري + اختياري)."""
    req = [c["code"] for c in COURSES if c["level"] == level and c["term"] == term and not c["isElective"]]
    el = [c["code"] for c in COURSES if c["level"] == level and c["term"] == term and c["isElective"]]
    return req + ([el[elective_pick % len(el)]] if el else [])


# ---------------------------------------------------------------- الفصول
SEMESTERS = []
sid = 0
for y in range(2022, 2027):
    for t in (1, 2):
        if y == 2026 and t == 2:
            break
        sid += 1
        SEMESTERS.append({
            "semesterId": sid, "academicYear": f"{y}/{y + 1}", "term": t,
            "nameAr": f"الفصل {'الأول' if t == 1 else 'الثاني'} {y}/{y + 1}",
            "startDate": f"{y}-09-19" if t == 1 else f"{y + 1}-02-08",
            "endDate": f"{y + 1}-01-14" if t == 1 else f"{y + 1}-06-10",
            "status": "Current" if (y == 2026 and t == 1) else "Completed",
        })
CURRENT = SEMESTERS[-1]["semesterId"]
SEM = {(s["academicYear"], s["term"]): s["semesterId"] for s in SEMESTERS}


def sem_id(year, term):
    return SEM[(f"{year}/{year + 1}", term)]


# ---------------------------------------------------------------- الحسابات (زي الباك)
def gpa_of(attempts):
    """المعدل التراكمي: المنسحب مش محسوب، والرسوب المتكرر في نفس المقرر يتحسب مرة واحدة (مادة 20)."""
    seen_fail, pts, hrs = set(), 0.0, 0
    for a in attempts:
        if a["score"] is None:
            continue
        cr = C[a["code"]]["credits"]
        if a["score"] < 60:
            if a["code"] in seen_fail:
                continue
            seen_fail.add(a["code"])
        pts += points(a["score"]) * cr
        hrs += cr
    return (round(pts / hrs, 2) if hrs else None), round(pts, 1), hrs


def passed_codes(attempts):
    return {a["code"] for a in attempts if a["score"] is not None and a["score"] >= 60}


def eligible_level(attempts):
    """مادة 10: المستوى اللي يقدر يتقيد فيه (متطلبات الجامعة مش محسوبة)."""
    p = passed_codes(attempts)
    lvl = lambda n: [c for c in COURSES if c["level"] == n and c["category"] != "university" and not c["isElective"]]
    def count(n):
        cs = [c for c in COURSES if c["level"] == n and c["category"] != "university" and c["code"] in p]
        return len(cs), sum(c["credits"] for c in cs)
    level = 1
    n1, h1 = count(1)
    if n1 >= 8 or h1 >= 24:
        level = 2
        all1 = all(c["code"] in p for c in lvl(1))
        n2, h2 = count(2)
        if all1 and (n2 >= 10 or h2 >= 30):
            level = 3
            all2 = all(c["code"] in p for c in lvl(2))
            n3, h3 = count(3)
            if all2 and (n3 >= 10 or h3 >= 30):
                level = 4
    return level


def available_courses(passed, level, term=1):
    """المقررات اللي الطالب يقدر يسجلها في الفصل: من مستواه أو أقل، مش مجتازة، ومتطلباتها مستوفاة."""
    out = [c["code"] for c in COURSES if c["term"] == term and c["level"] <= level and not c["isElective"]
           and c["code"] not in passed and all(p in passed for p in c["prerequisites"])]
    for (lv, tm) in sorted({(c["level"], c["term"]) for c in COURSES if c["isElective"]}):
        group = [c for c in COURSES if c["isElective"] and c["level"] == lv and c["term"] == tm]
        if tm == term and lv <= level and not any(c["code"] in passed for c in group):
            ok = [c["code"] for c in group if all(p in passed for p in c["prerequisites"])]
            if ok:
                out.append(ok[0])
    return out


# ---------------------------------------------------------------- الطلاب (الحالات)
# history: [(سنة، فصل، [(رمز، درجة أو "W")])]  — الدرجات منقولة كحالة تجريبية
# current: مقررات الفصل الحالي (مسجلة، من غير درجات)
rng = random.Random(2026)


def term_rows(level, term, lo, hi, overrides=None, extra=(), drop=(), pick=0):
    codes = [c for c in plan_courses(level, term, pick) if c not in drop] + list(extra)
    overrides = overrides or {}
    return [(c, overrides.get(c, rng.randint(lo, hi))) for c in codes]


STUDENTS = []


def student(sid_, name, gender, nat, num, admitted, case, history, current, status="Active",
            expect=None, notes=None, phone=None):
    STUDENTS.append(dict(studentId=sid_, name=name, gender=gender, nationalNumber=nat, studentNumber=num,
                         admittedYear=admitted, case=case, history=history, current=current, status=status,
                         expect=expect or {}, notes=notes or [], phone=phone))


# 1) مستجد - المستوى الأول، أول فصل (مادة 10-1)
student(1001, "ليلى سامح عبدالحميد", "F", "30809011234561", "2026018301", 2026, "مستجد بالمستوى الأول",
        [], plan_courses(1, 1), expect={"level": 1, "warnings": 0})

# 2) باقي للإعادة بالمستوى الأول: نجح في أقل من 8 مقررات (مادة 10-2، فرصة البقاء 10-8)
student(1002, "يوسف عادل منصور", "M", "30710151234562", "2025018302", 2025, "باقٍ للإعادة بالمستوى الأول",
        [(2025, 1, term_rows(1, 1, 76, 85, {"ر101": 55, "ف103": 58, "ك101": 82, "ر103": 84, "ف101": 57})),
         (2025, 2, term_rows(1, 2, 76, 85, {"ر102": 80, "ر104": 56, "ف104": 83, "ف106": 54, "ك102": 81}, pick=1))],
        "AUTO", expect={"level": 1, "warnings": 0})

# 3) منتظم - المستوى الثاني
student(1003, "نور الهدى محمد فتحي", "F", "30705211234563", "2025018303", 2025, "منتظم بالمستوى الثاني",
        [(2025, 1, term_rows(1, 1, 78, 93)), (2025, 2, term_rows(1, 2, 76, 92))],
        plan_courses(2, 1), expect={"level": 2, "warnings": 0, "gpaMin": 2.5})

# 4) إنذار أول - المستوى الثاني (مادة 22-1)، العبء 14 ساعة بس (مادة 14-3)، محتاجة خطة تحسين
student(1004, "مريم حاتم العشري", "F", "30703031234564", "2025018304", 2025, "إنذار أكاديمي أول",
        [(2025, 1, term_rows(1, 1, 60, 62)),
         (2025, 2, term_rows(1, 2, 60, 60, {"ف106": 48, "ك102": 50}, pick=1))],
        ["ر211", "ر213", "ر215", "ر231"], expect={"level": 2, "warningLevel": 1, "gpaMax": 0.99},
        notes=["الحد الأقصى 14 ساعة (مادة 14) والمقررات 3 ساعات، فاتسجلت 12 ساعة"])

# 5) منتظم - المستوى الثالث، رسوب وإعادة مقرر، ومقرر منسحب منه (مادة 15-2)، ومتطلب ناقص
student(1005, "أحمد محمود السيد", "M", "30608181234565", "2024018305", 2024, "رسوب وإعادة + انسحاب بعذر",
        [(2024, 1, term_rows(1, 1, 72, 88)), (2024, 2, term_rows(1, 2, 70, 86, pick=1)),
         (2025, 1, term_rows(2, 1, 68, 84, {"ر213": 52})),
         (2025, 2, term_rows(2, 2, 66, 82, {"ر232": "W"}))],
        ["ر311", "ر313", "ر331", "ر335", "ر317", "ر213"],
        expect={"level": 3, "warnings": 0},
        notes=["رسب في ر213 فمقرر ر218/ر222 (اختياري) متوقف عليه", "انسحب من ر232 بعذر، فمقرر ر333 متوقف"])

# 6) لم يستوفِ شروط النقل للمستوى الثالث (مادة 10-3): باقٍ بالمستوى الثاني في سنته الثالثة
student(1006, "عمر طارق سالم", "M", "30609091234566", "2024018306", 2024, "متعثر في النقل للمستوى الثالث",
        [(2024, 1, term_rows(1, 1, 64, 76)), (2024, 2, term_rows(1, 2, 62, 74, pick=1)),
         (2025, 1, term_rows(2, 1, 55, 68, {"ر211": 56, "ر213": 54, "ر231": 58, "ر233": 61})),
         (2025, 2, term_rows(2, 2, 55, 66, {"ر212": 57, "ر216": 55}))],
        ["ر211", "ر213", "ر231", "ر212"], expect={"level": 2})

# 7) إنذار ثانٍ ومراقب أكاديميًا - المستوى الثالث (مادة 22-2)، عنده خطة تحسين نشطة
student(1007, "سلمى عماد فوزي", "F", "30604141234567", "2024018307", 2024, "إنذار ثانٍ - مراقبة أكاديمية",
        [(2024, 1, term_rows(1, 1, 60, 62)), (2024, 2, term_rows(1, 2, 60, 62)),
         (2025, 1, term_rows(2, 1, 52, 60, {"ر211": 60, "ر213": 61, "ر215": 60, "ر231": 49, "ر233": 45, "ر235": 47})),
         (2025, 2, term_rows(2, 2, 40, 58, {"ر212": 60, "ر214": 60, "ر216": 60, "ر232": 42, "ر234": 44}))],
        ["ر231", "ر233", "ر235"], expect={"level": 2, "warningLevel": 2},
        notes=["باقية بالمستوى الثاني (مادة 10-3) ومراقبة أكاديميًا (مادة 22-2)، المتاح لها 9 ساعات بس من مقررات الفصل الأول"])

# 8) منتظم متفوق - المستوى الرابع
student(1008, "كريم وائل أحمد", "M", "30508051234568", "2023018308", 2023, "متفوق بالمستوى الرابع",
        [(2023, 1, term_rows(1, 1, 86, 97)), (2023, 2, term_rows(1, 2, 85, 96)),
         (2024, 1, term_rows(2, 1, 84, 95)), (2024, 2, term_rows(2, 2, 83, 96)),
         (2025, 1, term_rows(3, 1, 84, 94)), (2025, 2, term_rows(3, 2, 82, 95))],
        plan_courses(4, 1), expect={"level": 4, "gpaMin": 3.5})

# 9) مرشحة للتخرج في فصلها الأخير: فاضل لها 22 ساعة (أكثر من 19)، فاتسجلت بزيادة 3 ساعات
#    بموافقة مجلس الكلية (مادة 14-2). كل المتبقي مقررات فصل أول عشان تقدر تتخرج الفصل ده.
student(1009, "هنا سامح كامل", "F", "30410101234569", "2022018309", 2022, "مرشحة للتخرج - زيادة 3 ساعات",
        [(2022, 1, term_rows(1, 1, 70, 85, {"ع1": 55, "ع3": 57})), (2022, 2, term_rows(1, 2, 70, 84)),
         (2023, 1, term_rows(2, 1, 66, 80)), (2023, 2, term_rows(2, 2, 65, 80)),
         (2024, 1, term_rows(3, 1, 64, 78, {"ر331": 54, "ر317": 52}, pick=1)), (2024, 2, term_rows(3, 2, 64, 78)),
         (2025, 1, term_rows(4, 1, 62, 76, {"ر401": 55, "ر411": 52, "ر415": 50, "ر431": 56, "ر435": 48})),
         (2025, 2, term_rows(4, 2, 65, 79, pick=1))],
        ["ر411", "ر415", "ر431", "ر435", "ر401", "ر331", "ر317", "ع1", "ع3"],
        expect={"level": 4, "finalSemester": True},
        notes=["فاضل لها 22 ساعة للتخرج في الفصل الأول 2026/2027، فاتسجلت بزيادة 3 ساعات بموافقة مجلس الكلية (مادة 14-2)"])

# 10) مفصول من الكلية (مادة 22-3): استمر المعدل أقل من 1.00 بعد الإنذار الثاني
student(1010, "محمود إبراهيم علي", "M", "30506061234570", "2023018310", 2023, "مفصول من الكلية",
        [(2023, 1, term_rows(1, 1, 60, 66)), (2023, 2, term_rows(1, 2, 60, 64, {"ف106": 50}, pick=1)),
         (2024, 1, term_rows(2, 1, 45, 58, {"ر211": 60, "ر213": 60})),
         (2024, 2, term_rows(2, 2, 40, 56, {"ر212": 60})),
         (2025, 1, term_rows(2, 1, 40, 55, {"ر215": 60}, drop=["ر211", "ر213"]))],
        [], status="Dismissed", expect={"warningLevel": 3})

# ---------------------------------------------------------------- البناء + التحقق
enrollments, grades, warnings, reg_requests = [], [], [], []
eid = 0
summaries = {}

for s in STUDENTS:
    attempts, history_tags = [], []
    warn_level = 0
    sem_warnings = []
    for (y, t, rows) in s["history"]:
        sid_ = sem_id(y, t)
        for code, score in rows:
            eid += 1
            w = score == "W"
            enrollments.append({"enrollmentId": eid, "studentId": s["studentId"], "semesterId": sid_,
                                "courseCode": code, "status": "Withdrawn" if w else "Completed",
                                "attemptNo": 1 + sum(1 for a in attempts if a["code"] == code)})
            if not w:
                grades.append({"enrollmentId": eid, "totalScore": score, "maxScore": 100,
                               "published": True})
            attempts.append({"code": code, "score": None if w else score})
        cgpa, _, _ = gpa_of(attempts)
        # مادة 22: الإنذار عند إغلاق الفصل
        if cgpa is not None and cgpa < 1.0:
            warn_level += 1
            sem_warnings.append((sid_, warn_level, cgpa))
        else:
            warn_level = 0
    # الإنذارات (الأحدث بس هو النشط)
    for i, (sid_, lvl, g) in enumerate(sem_warnings):
        active = i == len(sem_warnings) - 1 and warn_level > 0
        warnings.append({"warningId": len(warnings) + 1, "studentId": s["studentId"], "semesterId": sid_,
                         "level": min(lvl, 3), "cgpaAtIssue": g, "article": 22,
                         "status": "Active" if active else "Superseded"})
    level = eligible_level(attempts)
    cgpa, pts, hrs = gpa_of(attempts)

    # الفصل الحالي (AUTO = كل المتاح في حدود العبء)
    if s["current"] == "AUTO":
        cap = 14 if (cgpa is not None and cgpa < 1.0) else 19
        picked, h = [], 0
        for code in available_courses(passed_codes(attempts), level):
            if h + C[code]["credits"] <= cap:
                picked.append(code)
                h += C[code]["credits"]
        s["current"] = picked
    for code in s["current"]:
        eid += 1
        enrollments.append({"enrollmentId": eid, "studentId": s["studentId"], "semesterId": CURRENT,
                            "courseCode": code, "status": "Registered",
                            "attemptNo": 1 + sum(1 for a in attempts if a["code"] == code)})
    cur_hours = sum(C[c]["credits"] for c in s["current"])

    # تحقق الحالة المطلوبة
    e = s["expect"]
    if "level" in e:
        assert level == e["level"], (s["name"], "level", level)
    if "warnings" in e:
        assert len(sem_warnings) == 0, (s["name"], sem_warnings)
    if "warningLevel" in e:
        assert sem_warnings and warn_level >= e["warningLevel"], (s["name"], warn_level, sem_warnings)
    if "gpaMax" in e:
        assert cgpa <= e["gpaMax"], (s["name"], cgpa)
    if "gpaMin" in e:
        assert cgpa >= e["gpaMin"], (s["name"], cgpa)
    passed = passed_codes(attempts)
    # المتطلبات السابقة لمقررات الفصل الحالي مستوفاة (أو إعادة مقرر)
    for code in s["current"]:
        missing = [p for p in C[code]["prerequisites"] if p not in passed]
        assert not missing, (s["name"], code, missing)
        assert C[code]["level"] <= level, (s["name"], "مقرر في مستوى أعلى", code)  # مادة 10-5
    # العبء (مادة 14)
    low = cgpa is not None and cgpa < 1.0
    if s["status"] == "Active" and s["current"]:
        remaining = 146 - sum(C[c]["credits"] for c in passed if c in C)
        mx = 14 if low else 19
        if e.get("finalSemester"):
            assert remaining == cur_hours, (s["name"], "remaining", remaining, cur_hours)
            mx += 3
        assert cur_hours <= mx, (s["name"], "load", cur_hours, mx)
        avail = sum(C[c]["credits"] for c in available_courses(passed, level))
        # مع حد 14 ساعة والمقررات 3 ساعات، أقصى عبء ممكن غالبًا 12
        assert cur_hours >= min(12 if low else 14, avail), (s["name"], "min load", cur_hours, avail)
    summaries[s["studentId"]] = {"level": level, "cgpa": cgpa, "earned": sum(C[c]["credits"] for c in passed),
                                 "warnLevel": warn_level, "currentHours": cur_hours}

    if s["current"]:
        reg_requests.append({
            "requestId": len(reg_requests) + 1, "studentId": s["studentId"], "semesterId": CURRENT,
            "status": "Confirmed", "submittedAt": "2026-09-15T11:16:00",
            "courseCodes": s["current"],
            "approvals": ([{"type": "FinalSemesterExtraCredits", "by": "مجلس الكلية", "article": 14,
                            "credits": 3, "approvedAt": "2026-09-14"}] if e.get("finalSemester") else []),
            "log": [
                {"at": "2026-09-14T14:10:00", "textAr": "بدأ الطالب تسجيل المقررات"},
                {"at": "2026-09-15T11:16:00", "textAr": "أرسل الطالب طلب التسجيل"},
                {"at": "2026-09-15T11:18:00", "textAr": f"اكتمل التحقق من المتطلبات السابقة وحدود العبء ({'14' if low else '14–19'} ساعة)"},
                {"at": "2026-09-15T11:20:00", "textAr": "تم تأكيد التسجيل"},
            ]})

# ---------------------------------------------------------------- الجداول الثابتة
ADVISOR_ID = 1
data = {
    "meta": {
        "system": "Academic Advising Management System",
        "mode": "mock-database",
        "version": "2.0.0",
        "generatedBy": "frontend/scripts/build_mock_db.py",
        "note": "بيانات تجريبية على شكل جداول الداتا بيز. الحسابات (المعدل، المستوى، المخاطر) بيعملها الـ Mock زي الباك. لا تمثل طلابًا حقيقيين.",
        "currentSemesterId": CURRENT,
        "today": "2026-12-23",
    },
    "regulations": REGULATIONS,
    "gradeScale": GRADE_SCALE,
    "faculties": [{"facultyId": 1, "nameAr": "كلية العلوم", "university": "جامعة الزقازيق"}],
    "departments": [{"departmentId": 1, "facultyId": 1, "code": "ر", "nameAr": "قسم الرياضيات"}],
    "divisions": [{"divisionId": 1, "facultyId": 1, "nameAr": "شعبة الرياضيات"}],
    "programs": [{"programId": 1, "departmentId": 1, "divisionId": 1, "code": "ر", "nameAr": "رياضيات",
                  "type": "Single", "startsAtLevel": 2}],
    "semesters": SEMESTERS,
    "courses": [{k: v for k, v in c.items() if k != "prerequisites"} for c in COURSES],
    "coursePrerequisites": [{"courseCode": c["code"], "prerequisiteCode": p} for c in COURSES for p in c["prerequisites"]],
    "studyPlans": [{"studyPlanId": 1, "divisionId": 1, "programId": 1, "nameAr": "خطة شعبة الرياضيات - برنامج رياضيات",
                    "regulationYear": 2015, "totalCredits": 146}],
    "studyPlanCourses": [{"studyPlanId": 1, "courseCode": c["code"], "level": c["level"], "term": c["term"],
                          "category": c["category"], "isElective": c["isElective"]} for c in COURSES],
    "users": [{"userId": 1, "role": "advisor", "email": "osama@zu.com", "password": "Advisor@123", "displayName": "د. أسامة شتا"}] +
             [{"userId": 100 + i, "role": "student", "nationalNumber": s["nationalNumber"], "studentNumber": s["studentNumber"],
               "displayName": s["name"]} for i, s in enumerate(STUDENTS)],
    "advisors": [{"advisorId": ADVISOR_ID, "userId": 1, "nameAr": "أسامة شتا", "academicTitle": "د.",
                  "email": "osama@zu.com", "phone": "01001234567", "departmentId": 1, "office": "مبنى الرياضيات - مكتب 214",
                  "officeHours": "الأحد والثلاثاء 10:00–12:00"}],
    "students": [{
        "studentId": s["studentId"], "userId": 100 + i, "studentNumber": s["studentNumber"], "nationalNumber": s["nationalNumber"],
        "fullNameAr": s["name"], "gender": s["gender"], "nationality": "مصري",
        "email": f"{s['studentNumber']}@zu.edu.eg", "phone": f"0101{s['studentNumber'][-7:]}",
        "facultyId": 1, "divisionId": 1, "programId": 1 if summaries[s["studentId"]]["level"] >= 2 else None,
        "academicLevel": summaries[s["studentId"]]["level"], "admissionSemesterId": sem_id(s["admittedYear"], 1),
        "status": s["status"], "studyPlanId": 1,
        "demoCase": s["case"], "demoNotes": s["notes"],
    } for i, s in enumerate(STUDENTS)],
    "advisorAssignments": [{"assignmentId": i + 1, "advisorId": ADVISOR_ID, "studentId": s["studentId"],
                            "startDate": "2026-09-01", "isActive": s["status"] == "Active"} for i, s in enumerate(STUDENTS)],
    "registrationPeriods": [{"periodId": 1, "semesterId": CURRENT, "type": "Regular", "opensAt": "2026-09-12",
                             "closesAt": "2026-09-26", "addDropUntil": "2026-09-26", "withdrawUntil": "2026-10-31",
                             "state": "Closed"}],
    "registrationRequests": reg_requests,
    "enrollments": enrollments,
    "grades": grades,
    "academicWarnings": warnings,
    "improvementPlans": [{
        "planId": 1, "studentId": 1007, "advisorId": ADVISOR_ID, "status": "Active",
        "goal": "رفع المعدل التراكمي إلى 1.00 أو أكثر بنهاية الفصل",
        "startDate": "2026-09-19", "reviewDate": "2027-01-14",
        "justification": "مراقبة أكاديمية بعد الإنذار الثاني: إعادة مقررات المستوى الثاني الراسبة في حدود 14 ساعة.",
        "createdAt": "2026-09-16", "outcome": None, "note": None, "closedAt": None,
        "items": [
            {"itemId": 1, "kind": "retake", "title": "إعادة مقرر: استاتيكا (2) ر231", "reason": "لم يتم اجتيازه، ومتطلب سابق لمقررات المستوى الثالث", "semesterId": CURRENT},
            {"itemId": 2, "kind": "retake", "title": "إعادة مقرر: ديناميكا (2) ر233", "reason": "لم يتم اجتيازه، ومتطلب سابق لمقرر ر232", "semesterId": CURRENT},
            {"itemId": 3, "kind": "load", "title": "التسجيل في حدود 14 ساعة فقط", "reason": "مراقبة أكاديميًا بعد الإنذار الثاني (مادة 22)", "semesterId": CURRENT},
            {"itemId": 4, "kind": "meeting", "title": "لقاء متابعة مع المرشد", "reason": "مراجعة نتائج منتصف الفصل", "semesterId": CURRENT},
        ],
    }],
    "meetings": [
        {"meetingId": 1, "studentId": 1004, "advisorId": ADVISOR_ID, "requestedBy": "student", "status": "pending",
         "scheduledAt": "2026-12-28T11:00:00", "type": "حضوري", "location": "مكتب المرشد - 214",
         "topic": "مناقشة الإنذار الأكاديمي وخطة الفصل", "notes": []},
        {"meetingId": 2, "studentId": 1007, "advisorId": ADVISOR_ID, "requestedBy": "advisor", "status": "scheduled",
         "scheduledAt": "2026-12-27T10:00:00", "type": "حضوري", "location": "مكتب المرشد - 214",
         "topic": "متابعة خطة التحسين - منتصف الفصل", "notes": []},
        {"meetingId": 3, "studentId": 1005, "advisorId": ADVISOR_ID, "requestedBy": "student", "status": "completed",
         "scheduledAt": "2026-10-20T12:00:00", "type": "عن بعد", "location": "Microsoft Teams",
         "topic": "الانسحاب من ر232 وتأثيره على ر333",
         "notes": [{"noteId": 1, "text": "تم توضيح أن ر333 متوقف على اجتياز ر232، ويُسجل ر232 في الفصل الثاني.", "visibleToStudent": True, "createdAt": "2026-10-20T12:40:00"}]},
        {"meetingId": 4, "studentId": 1003, "advisorId": ADVISOR_ID, "requestedBy": "student", "status": "cancelled",
         "scheduledAt": "2026-11-05T09:00:00", "type": "حضوري", "location": "مكتب المرشد - 214",
         "topic": "استفسار عن المقررات الاختيارية", "notes": []},
    ],
    "advisingNotes": [
        {"noteId": 1, "studentId": 1009, "advisorId": ADVISOR_ID, "visibleToStudent": True, "createdAt": "2026-09-14",
         "text": "تمت الموافقة على تسجيل 22 ساعة في الفصل الأخير بموافقة مجلس الكلية (مادة 14)."},
        {"noteId": 2, "studentId": 1002, "advisorId": ADVISOR_ID, "visibleToStudent": True, "createdAt": "2026-09-10",
         "text": "باقٍ للإعادة بالمستوى الأول، ويُسجل المقررات الراسبة أولًا (مادة 10)."},
    ],
    "notifications": [
        {"notificationId": 1, "userRole": "student", "studentId": 1004, "type": "Warning", "isRead": False,
         "createdAt": "2026-06-20T09:00:00", "title": "إنذار أكاديمي أول",
         "body": "معدلك التراكمي أقل من 1.00 (مادة 22). الحد الأقصى للتسجيل 14 ساعة (مادة 14)."},
        {"notificationId": 2, "userRole": "student", "studentId": 1007, "type": "ImprovementPlan", "isRead": False,
         "createdAt": "2026-09-16T10:00:00", "title": "خطة تحسين جديدة", "body": "أضاف مرشدك الأكاديمي خطة تحسين لهذا الفصل."},
        {"notificationId": 3, "userRole": "advisor", "advisorId": ADVISOR_ID, "type": "MeetingRequest", "isRead": False,
         "createdAt": "2026-12-20T15:30:00", "title": "طلب لقاء جديد", "body": "مريم حاتم العشري طلبت لقاء إرشادي يوم 28 ديسمبر."},
    ],
    "withdrawalRequests": [
        {"requestId": 1, "studentId": 1005, "semesterId": sem_id(2025, 2), "courseCode": "ر232", "status": "Approved",
         "reason": "ظروف صحية بعذر مقبول", "submittedAt": "2026-03-15", "decidedAt": "2026-03-22", "article": 15},
    ],
    # المسارات المخططة للـ API (من docs/Two phases.pdf) + اللي محتاجاها شاشات المرشد
    "apiEndpoints": [
        {"method": "POST", "path": "/auth/login", "roles": ["student", "advisor"]},
        {"method": "GET", "path": "/students/me", "roles": ["student"]},
        {"method": "GET", "path": "/students/{id}", "roles": ["student", "advisor"]},
        {"method": "GET", "path": "/students/{id}/dashboard", "roles": ["student"]},
        {"method": "GET", "path": "/students/{id}/transcript", "roles": ["student", "advisor"]},
        {"method": "GET", "path": "/students/{id}/study-plan", "roles": ["student", "advisor"]},
        {"method": "GET", "path": "/students/{id}/progress", "roles": ["student", "advisor"]},
        {"method": "GET", "path": "/students/{id}/risks", "roles": ["student", "advisor"]},
        {"method": "GET", "path": "/students/{id}/warnings", "roles": ["student", "advisor"]},
        {"method": "GET", "path": "/students/{id}/improvement-plans", "roles": ["student", "advisor"]},
        {"method": "POST", "path": "/students/{id}/improvement-plans", "roles": ["advisor"]},
        {"method": "PUT", "path": "/improvement-plans/{planId}", "roles": ["advisor"]},
        {"method": "POST", "path": "/improvement-plans/{planId}/close", "roles": ["advisor"]},
        {"method": "GET", "path": "/students/{id}/registration", "roles": ["student", "advisor"]},
        {"method": "GET", "path": "/registration/eligible", "roles": ["student"]},
        {"method": "POST", "path": "/registration-requests", "roles": ["student"]},
        {"method": "GET", "path": "/courses", "roles": ["student", "advisor"]},
        {"method": "GET", "path": "/programs", "roles": ["student", "advisor"]},
        {"method": "GET", "path": "/advisor/students", "roles": ["advisor"]},
        {"method": "GET", "path": "/advisor/dashboard", "roles": ["advisor"]},
        {"method": "GET", "path": "/meetings", "roles": ["student", "advisor"]},
        {"method": "POST", "path": "/meetings", "roles": ["student", "advisor"]},
        {"method": "GET", "path": "/notifications", "roles": ["student", "advisor"]},
        {"method": "POST", "path": "/notifications/{id}/read", "roles": ["student", "advisor"]},
    ],
}

OUT.write_text(json.dumps(data, ensure_ascii=False, indent=1), encoding="utf-8")
print("written", OUT)
for s in STUDENTS:
    sm = summaries[s["studentId"]]
    print(f"{s['studentId']} {s['name']:<24} L{sm['level']} CGPA={sm['cgpa']} earned={sm['earned']} "
          f"warn={sm['warnLevel']} hours={sm['currentHours']}  [{s['case']}]")
