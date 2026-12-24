# Curriculum seed data (T28)

The 30 study plans of the 2015 regulations (`docs/`): Level 1 for the two divisions, and Levels 2 to 4 for the 28 programs.
The data loader does not read this folder. `../programs` holds the 28 program plans in the format of the data loader,
and `../level1` holds Level 1. The tests compare both folders with this one.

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

## What `../programs` does differently

- Hours that the regulations do not print are 0 there, because the loader needs a number. Here they are empty.
- A prerequisite is left out when no course of it is in the student's plan, or when the regulations never define it. The
  project owner decided this on 2026-12-24: the course was probably removed and the old condition stayed behind. It is
  not a text of the regulations. The 17 cases are `PREREQUISITE_NOT_IN_PLAN` and `PREREQUISITE_UNKNOWN` in
  `known-issues.csv`, with the page of each, and `ProgramFileTests` keeps the two folders in step.
- `SourcePage`, `TitleInPlan`, `TrainingHours` and the prerequisites of the department tables are only here.

## Change a value

Read it from the page image. The text layer of the PDF has wrong digits. Change it here and in `../programs` or `../level1`, then run:

```bash
dotnet test --project tests/AcademicAdvising.SeedData.Tests                               # all, no database needed
dotnet test --project tests/AcademicAdvising.SeedData.Tests --filter-trait "Task=T28.2"   # T28.1 Level 1, .2 CS, .3 single, .4 double, .5 courses, .6 loader files
```
