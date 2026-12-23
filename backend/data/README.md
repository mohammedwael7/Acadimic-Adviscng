# College data

CSV files for `src/AcademicAdvising.DataLoader`. How to run it is in [../README.md](../README.md).

| Folder | What it is |
| --- | --- |
| `level1/` | **Real.** The Level 1 courses and the plans of both divisions, read from the page images of the 2015 regulations. |
| `demo/` | **Invented.** Semesters with their dates, staff, seven students and their results. The national ids cannot belong to anyone (month 00). |
| `curriculum/` | **Real.** All 30 plans as the regulations print them. The loader does not read this folder: see [its README](curriculum/README.md). |
| `programs/` | **Real.** The 28 program plans of `curriculum/`, in the format of the loader. The loader needs the per-plan hours and prerequisites first. |
| anything else | Ignored by Git. Put real student files here, never in the folders above. |

The plans of Levels 2 to 4 (28 programs) are ready in `programs/` but not loaded, so a student cannot get a program yet.

## Files

Every column must be present, and a value can be empty where the table says so. Save as UTF-8.

| File | Key | Notes |
| --- | --- | --- |
| `semesters.csv` | `AcademicYear`, `Term` | `Status` only moves forward. Closing needs a result for every registration. |
| `courses.csv` | `CourseCode` | `DepartmentCode` is empty only for university courses. The hours are those of the department's table. |
| `prerequisites.csv` | `CourseCode`, `RequiresCode` | The department's table, for the catalog only. A circle is refused. |
| `plans.csv`, `plan-requirements.csv`, `plan-elective-groups.csv`, `plan-courses.csv` | `Owner`, `Version` | `Owner` is a division (`MATH`, `SCI`) or a program code (`س`). Checked as a whole against the regulations. A loaded plan never changes: use a new version (Art. 29). |
| `staff.csv` | `Email` | `DepartmentCode` is required for an advisor. |
| `students.csv` | `NationalId` | `StudentCode` never changes. `ProgramCode` and `ProgramFrom` are empty before streaming. |
| `advisor-assignments.csv` | `StudentCode` | A new advisor ends the old assignment. |
| `offerings.csv` | `CourseCode`, `Semester` | An empty `Capacity` means no limit. |
| `registration-periods.csv` | `Semester`, `Type` | Times need an offset, such as `2026-09-20T08:00+03:00`. |
| `academic-records.csv` | `StudentCode`, `CourseCode`, `Semester` | `Outcome` is `Registered`, `Graded`, `Absent` or `Deprived`. `Total` is out of 100, `FinalTheory` is the exam's own mark (out of 70, or 60 with a practical). The system works out the grade. |

A semester in another file is written as `2026/2027 First`.

### A course differs between plans

The regulations give one course other hours or other prerequisites in some plans, so `plan-courses.csv` has both, and
those are the ones that count for the student.

- `CreditHours`: the hours in this plan.
- `Prerequisites`: `a;b` needs both courses, and `a|b` needs one of them.
- `UnknownPrerequisites`: codes that the plan prints and the regulations never define. They are stored to be shown, and
  they cannot be checked until the faculty says what they mean.

The regulations also print some codes for two different courses. The second one is written `ج 221@ب`, with the code of
its program, in every file. The part after `@` is ours: students see only `ج 221`.

## Known gaps in the Level 1 data

- The regulations contradict themselves about `ح 102`: the table of the science division gives it no prerequisite, and
  the Zoology department's table requires `ح 101`. It is loaded without one until the faculty decides.
- `EffectiveFrom` of the plans is the first semester in the demo calendar, not the year of the regulations.
- The regulations give the university courses credit hours only, so their lecture hours are 0.
- The weekly applied training hours of the Mathematics courses have no column in the data dictionary.
