# Frontend Architecture (Feature-based)

## هيكل الفولدرات

```
src/
├── main.jsx                 نقطة البداية (Router + AuthProvider)
├── app/                     App.jsx (المسارات) + routes/ProtectedRoute.jsx
├── features/                كل ميزة بصفحاتها و CSS والـ service بتاعتها
│   ├── auth/                الدخول (طالب/مرشد)، طلب الكود، استعادة كلمة المرور، AuthContext
│   ├── student/
│   │   ├── dashboard/  profile/  study-plan/  transcript/  courses/
│   │   ├── registration/  graduation/  advising/  notifications/  settings/
│   └── advisor/
│       ├── dashboard/  students/  meetings/  notifications/  settings/
├── shared/                  حاجات مشتركة بين كل الميزات
│   ├── api/api.js           Axios client (baseURL + token)
│   ├── components/          Badge, InfoRow, MobileCards, LogoutModal, PasswordInput, Footer, Placeholder...
│   ├── layout/              MainLayout, AdvisorLayout, Header, Sidebar, nav items
│   ├── styles/              variables.css, common.css, index.css, Dashboard.css (تنسيقات الصفحات المشتركة)
│   └── utils/format.js
├── mock/                    "باك إند" تجريبي لحد ما الـ API يخلص
│   ├── data/backendData.json   جداول زي الداتا بيز (بيتولد بسكربت)
│   ├── db.js                الجداول في الذاكرة + localStorage (مشتركة بين بوابة الطالب والمرشد)
│   ├── engine.js            الحسابات بقواعد اللايحة (المعدل، الحالة، العبء، المخاطر)
│   └── mockApi.js           ردود الـ Endpoints محسوبة من الجداول
└── assets/
```

مقررات `TermCard` (السجل) و `TermTable` (الخطة) متصدرة من features/student وبيستخدمها features/advisor/students.

## مسار البيانات

```
Page  →  feature service (مثلًا features/advisor/students/advisorStudentsService.js)
              ├── VITE_USE_MOCK=true  → mock/mockApi.js → engine.js → db.js (backendData.json)
              └── VITE_USE_MOCK=false → shared/api/api.js → ASP.NET Core API
```

- الصفحات مبتحسبش حاجة؛ بتعرض اللي جاي من الـ service.
- الـ Mock بيرجع نفس شكل الرد اللي الصفحة مستنياه، فلما الباك يخلص بنغيّر `VITE_USE_MOCK` بس، ونتأكد إن الباك بيرجع نفس الشكل (موصوف فوق كل function في الـ services).
- المسارات المخططة للـ API في `backendData.json` ← `apiEndpoints` (من docs/Two phases.pdf).

## البيانات التجريبية (`mock/data/backendData.json`)

جداول على شكل الداتا بيز: `students`, `advisors`, `advisorAssignments`, `courses`, `coursePrerequisites`,
`studyPlans`, `studyPlanCourses`, `semesters`, `enrollments`, `grades`, `academicWarnings`, `improvementPlans`,
`registrationPeriods`, `registrationRequests`, `withdrawalRequests`, `meetings`, `advisingNotes`, `notifications`,
`regulations`, `gradeScale`.

المخزّن هو الحقائق بس (الدرجات، التسجيل...)، والمحسوب (المعدل، الساعات المكتسبة، الحالة، المخاطر) بيتحسب في `engine.js` زي الباك.

بتتولد بـ:

```bash
python3 scripts/build_mock_db.py
```

السكربت بيتأكد إن كل طالب بيمثل حالته فعلًا بقواعد اللايحة (المستوى، الإنذار، العبء)، ولو لأ بيفشل.

### الحالات (شعبة الرياضيات، برنامج رياضيات، لائحة 2015)

| الطالب | المستوى | الحالة | المادة |
|---|---|---|---|
| 1001 ليلى سامح | الأول | مستجد، أول فصل | 10 |
| 1002 يوسف عادل | الأول | باقٍ للإعادة (نجح في أقل من 8 مقررات) | 10 |
| 1003 نور الهدى محمد | الثاني | منتظم | — |
| 1004 مريم حاتم | الثاني | إنذار أول، الحد الأقصى 14 ساعة، بدون خطة تحسين | 14، 22 |
| 1005 أحمد محمود | الثالث | رسوب وإعادة + انسحاب بعذر + متطلب سابق ناقص | 15، 20 |
| 1006 عمر طارق | الثاني | متعثر في النقل للمستوى الثالث | 10 |
| 1007 سلمى عماد | الثاني | إنذار ثانٍ ومراقبة أكاديمية، عندها خطة تحسين نشطة | 22 |
| 1008 كريم وائل | الرابع | متفوق | — |
| 1009 هنا سامح | الرابع | مرشحة للتخرج، 22 ساعة بزيادة 3 بموافقة مجلس الكلية | 14 |
| 1010 محمود إبراهيم | الثاني | مفصول من الكلية | 22 |

### الدخول التجريبي

- المرشد: `osama@zu.com` / `Advisor@123`
- الطالب: الرقم القومي + كود الطالب من جدول `students` (مثلًا مريم: `30703031234564` / `2025018304`)
- لإرجاع البيانات لحالتها الأصلية: في الـ Console اكتب `resetMockDb()`
