# Curriculum seed data (T28)

The 30 study plans of the 2015 regulations (`docs/`): Level 1 for the two divisions, and Levels 2 to 4 for the 28 programs.
**Nothing loads them into the database yet.** The data loader (T04) reads only `../level1`, whose tables cannot hold
some of the values here. The tests compare the Level 1 rows of both folders, and run the loader's own plan check on all 30.

| File | One row is |
| --- | --- |
| `courses.csv` | A course, from the department tables (PDF pages 15 to 119). |
| `study-plans.csv` | A plan. `OwnCredits` is what the plan itself adds to the 146: 38 for a division, 108 for a program. |
| `study-plan-courses.csv` | A course in a plan, with its credits and prerequisites **as that plan prints them**. |
| `plan-elective-groups.csv` | A choice, such as "one course out of two" in a term. |
| `graduation-requirements.csv` | Credits of one category in a plan. |
| `known-issues.csv` | A contradiction inside the regulations. The tests fail if this list and the data disagree. |

## How to read the values

- `SourcePage` is the page of the PDF file, which is the printed page number plus 4.
- Prerequisites: `ر 211;ر 213` needs both, `ر 101|ر 105` needs one. The regulations write "أو" for the second case, and two codes
  under each other for the first.
- An empty hours cell means that the regulations do not print the value. It does not mean zero.
- Empty level and term on a university requirement mean any level.
- `CourseKey` equals `CourseCode`, except for the 12 codes that the regulations give to two different courses. The second
  course has `@` and its program, such as `ج 221@ب`. This key is ours, not an official code.
- Titles come from the department table. Seven of them, and `ع 5`, had a typing mistake there and use the correct
  spelling that the regulations print elsewhere. `ع 7` is printed `ادارة`, and is spelled here as in `../level1`. `TitleInPlan` keeps the plan's own wording.
- `UNIV` courses are in the division plans, because they belong to every student and to no program.
- The `MAJOR`, `ELECT` and `GRADPROJ` credits of a program add up to the 108 of Art. 9. The split is counted from the tables.

## Before the loader can use them

Eight programs have no course with a second value or a reused code: ر, س, ف, ر\\ص, ر\\س, ر\\ف, ف\\س and ك\\س.
Even they need the "one of" prerequisite of `ر 213`, or of `ف 211` and `ف 215`.

The files keep these values because the database has no place for them yet:

- `CreditHours` per plan. 22 courses have different credits in different tables, and the totals are 108 only with the plan's own value.
- Two courses with one code. `Courses.CourseCode` is unique.
- "One of" prerequisites, and prerequisites that differ between plans. `CoursePrerequisites` can only say "all of", for every plan.
- `TrainingHours`. `Courses` has lecture and practical hours only.

## Change a value

Read it from the page image. The text layer of the PDF has wrong digits. Then run:

```bash
dotnet test --project tests/AcademicAdvising.SeedData.Tests                               # all, no database needed
dotnet test --project tests/AcademicAdvising.SeedData.Tests --filter-trait "Task=T28.2"   # T28.1 Level 1, .2 CS, .3 single, .4 double, .5 courses
```
