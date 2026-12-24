# Academic Advising API

ASP.NET Core (.NET 10), EF Core 10 and SQL Server, in four layers. References point inward only, and tests check it.

| Project | Holds |
| --- | --- |
| `src/AcademicAdvising.Domain` | Entities and the rules that are always true. No packages. |
| `src/AcademicAdvising.Application` | Use cases, and the interfaces they need (`IUnitOfWork`, repositories). |
| `src/AcademicAdvising.Infrastructure` | `AppDbContext`, table configurations, seed data, migrations, repositories. |
| `src/AcademicAdvising.Api` | The HTTP host. |
| `src/AcademicAdvising.DataLoader` | A command that loads college data from CSV files. |
| `src/AcademicAdvising.StreamingCommand` | A command that distributes Level 1 students over the programs. |
| `src/AcademicAdvising.ResultsCommand` | A command that closes a semester and publishes its results. |

## Run it locally

You need the .NET 10 SDK and a SQL Server. With Docker:

```bash
docker run -d --name advising-sql -p 1433:1433 -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='<your password>' \
  mcr.microsoft.com/mssql/server:2022-latest
```

The connection string is never committed. Save it once in User Secrets, from this folder:

```bash
dotnet user-secrets set "ConnectionStrings:AcademicAdvising" \
  "Server=localhost,1433;Database=AcademicAdvising;User Id=sa;Password=<your password>;TrustServerCertificate=True" \
  --project src/AcademicAdvising.Api
```

With a local SQL Server and Windows sign-in, use
`Server=.;Database=AcademicAdvising;Trusted_Connection=True;TrustServerCertificate=True` instead.

The key that signs access tokens is a secret too, and the API does not start without it:

```bash
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)" --project src/AcademicAdvising.Api
```

Without `openssl`, use any random text of at least 32 characters. Every environment needs its own key.

Create the database and start the API:

```bash
dotnet tool restore
dotnet ef database update -p src/AcademicAdvising.Infrastructure -s src/AcademicAdvising.Api -- --environment Development
dotnet run --project src/AcademicAdvising.Api
```

`/health/live` answers when the process runs. `/health/ready` answers `Healthy` only when the database is reachable
and has every migration. In Development, the OpenAPI document is at `/openapi/v1.json`.

### Try the endpoints

In Development, `/swagger` lists every endpoint (with `dotnet run`, <http://localhost:5084/swagger>):

1. Open `POST /api/v1/auth/staff/login` or `student/login`, choose **Try it out**, and send the sign-in data.
2. Copy `accessToken` from the answer.
3. Choose **Authorize**, paste it without the word `Bearer`, and confirm.

A lock marks the endpoints that need the token. It lasts 15 minutes, and after that they answer 401 until you sign in
again. The page and the document do not exist outside Development.

## Load data

The loader reads the folders in [data](data/README.md) and uses the same connection string. Look first with `--check`,
then save:

```bash
dotnet run --project src/AcademicAdvising.DataLoader -- data/level1 data/programs data/demo --as admin@demo.example.edu --check
dotnet run --project src/AcademicAdvising.DataLoader -- data/level1 data/programs data/demo --as admin@demo.example.edu \
  --passwords temporary-passwords.csv
```

One error anywhere saves nothing, and every error names its file and line. Loading the same files again changes nothing.
Staff find their temporary password in the file you named: hand them out, then delete it. Loading results does not
publish them to students. Never load `data/demo` into a real database.

## Close a semester and publish its results

Load every result of the running semester with `academic-records.csv` first. An absent student has a result too. Then
an administrator closes the semester, and publishes as a separate decision (BR-PUB-01). `--check` shows the result of any
of these and saves nothing:

```bash
dotnet run --project src/AcademicAdvising.ResultsCommand -- close 2026/2027 First --as admin@demo.example.edu --check
dotnet run --project src/AcademicAdvising.ResultsCommand -- close 2026/2027 First --as admin@demo.example.edu
dotnet run --project src/AcademicAdvising.ResultsCommand -- publish 2026/2027 First --as admin@demo.example.edu
dotnet run --project src/AcademicAdvising.ResultsCommand -- withdraw 2026/2027 First --as admin@demo.example.edu
```

- Closing locks the results and calculates the averages, the level, the standing and the warnings of Art. 22. It is all
  or nothing, and it refuses a semester in which a registration has no result.
- A low CGPA gives the first warning and a repeated one the second. There is no third: `DISMISSAL_RISK` only alerts, and
  the college council decides. `WarningLedger` keeps the warnings equal to the standings, also for loaded history.
- Students and advisors see nothing before `publish`. That also tells the students, and checks the risks. A warning ends
  when the CGPA that ended it is published, because its end would reveal that CGPA.
- `--only Final,SemesterGpa` publishes some types. An average is never visible while the final results are hidden.
  `--program` decides for one program, and wins over what is set for all.
- Every command can run again: nothing is added twice and nobody is told twice. Closing a closed semester calculates
  again, which is how a corrected grade takes effect.

## Distribute the students over the programs

Students save their choices with `PUT /api/v1/streaming/me/choices`. This is open once the summer semester of the
running academic year is in the calendar, and until the distribution of that year. After the summer semester is closed
and the first semester of the next year is in the calendar, an administrator looks first and then saves:

```bash
dotnet run --project src/AcademicAdvising.StreamingCommand -- 2025/2026 --as admin@demo.example.edu --check
dotnet run --project src/AcademicAdvising.StreamingCommand -- 2025/2026 --as admin@demo.example.edu
```

- All first preferences are settled before any second one, then by CGPA, then by capacity (Art. 11-3). The capacity is
  the rule `STREAMING_CAPACITY`, and a row with a `ProgramId` changes it for one program.
- A year is decided once. Running it again shows the same numbers and changes nothing.
- A tie for the last seats keeps those seats reserved, and the choice stays `Pending` with a `DecidedAt`. Advisors see
  ties and used-up choices at `GET /api/v1/advisor/streaming-cases`. The faculty's decision is loaded with
  `students.csv` (`ProgramCode`, `ProgramFrom`).
- It stops, and saves nothing, when a program that receives students has no active study plan.

## Settings

| Setting | Meaning |
| --- | --- |
| `ConnectionStrings:AcademicAdvising` | Required. A secret: User Secrets or an environment variable. |
| `Jwt:SigningKey` | Required. A secret of at least 32 bytes. Changing it signs everybody out of their access token. |
| `Jwt:Issuer`, `Audience`, `AccessTokenMinutes` | Optional. An access token lasts 15 minutes. |
| `Login:MaxFailedAttempts`, `LockMinutes`, `SessionDays`, `MinPasswordLength` | 5 attempts, 15 minutes, 7 days, 8 characters. All temporary, because the documents give no number (OQ-13). |
| `Login:ResetCodeMinutes`, `ResetMaxAttempts`, `ResetResendSeconds` | A reset code works for 15 minutes and 5 wrong guesses, and another one is sent after 60 seconds. Temporary (OQ-13). |
| `Cors:AllowedOrigins` | The addresses of the frontend, without a slash at the end. Development allows `http://localhost:5173`. Set it on every deployment, or browsers are refused. |
| `RateLimiting:Login:PermitLimit`, `WindowSeconds` | Login attempts per address. The documents give no number, so 10 per 60 seconds is temporary (OQ-13). |
| `Email:Host`, `Port`, `Security`, `UserName`, `Password`, `FromAddress`, `FromName`, `TimeoutSeconds` | The mail server. Without a host nothing is sent and every email is recorded as skipped. `Password` is a secret. |
| `Email:MaxAttempts`, `FirstRetryMinutes` | 5 attempts, the first retry after 5 minutes, then twice as long each time. Temporary (OQ-13). |
| `Jobs:Enabled`, `RiskDetectionAt`, `RiskDetectionPollMinutes`, `EmailPollMinutes` | Background jobs. The risk check is due once a day at 00:00 UTC. `Enabled: false` stops all jobs of this process. |

Academic numbers never go here. They are rows in `AcademicRules`.

## Add a use case

1. In Application, write a command or query, its handler (`ICommandHandler` or `IQueryHandler`) and, if it takes input,
   an `AbstractValidator`. They are registered by themselves, and the validator runs before the handler.
2. Return `Result<T>`: a value, or an `Error` such as `Error.NotFound()` or `Error.RuleViolation(...)`. Validators check
   the shape of the input. Academic rules belong to the Domain or the Rules Engine.
3. In Api, derive the controller from `ApiControllerBase`, add `[ApiVersion(1)]` and
   `[Route("api/v{version:apiVersion}/...")]`, and return `Respond(result)`.

4. Every endpoint needs a signed-in user by itself. For staff only, add `[Authorize(AuthPolicies.Staff)]`. A public one
   needs `[AllowAnonymous]` and a line in the list of `AuthGateTests`.
5. A role never proves that somebody may see a student. Every use case about one student first calls
   `IStudentScope.ResolveAsync`, which also understands `me`. Outside the scope the answer is 404.

## Sign in

| Endpoint under `/api/v1/auth` | For |
| --- | --- |
| `POST student/login`, `POST staff/login` | Everyone. Answers an access token, a refresh token and the user. |
| `POST student/code` | Everyone. Shows a student code to whoever knows the national id. |
| `POST refresh` | A new pair. Each refresh token works once: a second use ends the session, so two browser tabs must share one renewal. |
| `POST logout`, `GET me` | Signed-in users. |
| `POST change-password` | Staff. It answers a new session and ends all others. |
| `POST password-reset/request-code` | Staff who forgot the password: `{ email }`. Emails a code of 5 digits. |
| `POST password-reset/verify-code` | `{ email, code }`. Checks the code and does not use it up. |
| `POST password-reset/reset` | `{ email, code, newPassword }`. Sets the password, opens a locked account and ends every session. |

A user with a temporary password gets `mustChangePassword: true`, and 403 `PASSWORD_CHANGE_REQUIRED` everywhere until it
is changed. An access token keeps working for up to 15 minutes after the account is deactivated.

About the password reset:

- `request-code` always answers 204, also for an unknown, inactive or student account, so it never tells who has one.
  Without a mail server it answers everybody 503 `EMAIL_UNAVAILABLE`.
- The code goes only to the university email, and only when `Users.EmailVerifiedAt` is set. The loader sets it. The
  alternate email is for contact and never receives a code.
- `PasswordResetCodes` holds one row per user with the hash of the code. It is a technical table like `RefreshTokens`.
  The email with the code waits in memory (`IEmailQueue`) and never in `Notifications`, so the code is nowhere in the
  database. When the process stops before sending, the user asks again.
- Both steps count wrong codes. After the limit the code stops working, and no other is sent until its time is over.

## Registration

`GET students/{me or id}/eligible-courses?semesterId=` lists the courses of the student's plan, and why each of the
others cannot be taken. The rules live in `Domain/Registration/Rules`, one class each, and read nothing by themselves:
`RegistrationContext` collects the facts. Recommendations must use `RegistrationRules.CheckCourse` with the same facts.

| Endpoint | What it does |
|---|---|
| `GET registration-periods/current` | The open period and its general limits |
| `POST registration-periods/reopen` | Admin only. Opens the registration again for late students: `{ semesterId, closesAt, reason }`. Without a semester: the one in progress |
| `POST registration-periods/{id}/close` | Admin only. Ends an open period before its time |
| `GET students/{me or id}/enrollments?semesterId=` | The registered courses, without results |
| `POST registration-requests` | Opens the draft or starts one. An advisor sends `studentId` and `reason` |
| `GET registration-requests/{id}` | The request with the answer of every rule |
| `PUT registration-requests/{id}/items` | Replaces the courses: `{ courseIds, rowVersion }` |
| `POST registration-requests/{id}/validate` | Checks the rules and stores the results. Always 200 |
| `POST registration-requests/{id}/confirm` | Registers all courses or none: `{ rowVersion }` |
| `POST registration-requests/{id}/cancel` | Closes the draft |

- Every answer has a new `rowVersion`. Send it with the next change, or get 409 `CONFLICT`.
- Confirm answers 422 with the broken rules, or 409 `CAPACITY` when only seats are missing. It locks the student and then
  the offerings in the order of their ids, so the last seat goes to one student and nobody waits in a circle.
- In the regular, late and summer periods a request adds courses. In the add/drop period it is the student's whole
  semester, so a course that is missing from the list is dropped.
- When the advisor and the student work on one draft, whoever called `POST registration-requests` last holds it. The
  other one gets 409 `DRAFT_HELD_BY_OTHER`.
- Hours and prerequisites come from the student's own plan. One course of each prerequisite group is enough. A code that
  the regulations never define gives a `PREREQ` warning, which does not block. A prerequisite outside the plan blocks, and
  the message names it.
- The ordinary registration runs from a week before the semester to a month after its first day
  (`RegistrationPeriod.UsualWindow`). Reopening adds a `Late` period that is open to every student, and both Admin actions
  are in the audit log. Add/drop still ends with the first week.
- A student who needs fewer hours than the minimum to graduate has no minimum (`CreditLimits`). An unpublished result
  counts as passed here.
- The rules use every recorded result, but a reason never reveals one that is not published. A course whose own result is
  not published has the code `ALREADY_REGISTERED` ("مسجل بالفعل"), and nobody can take it again before that. A course that depends on such a result has
  `NOT_AVAILABLE_NOW` and a general message. The answer then leaves out the passed rules that are about results.
- To change a draft from another feature, use `RequestEditor.ChangeAsync`. It checks the scope, the owner and the version.

## Recommended courses

| Endpoint | What it does |
|---|---|
| `GET students/{me or id}/recommendations/system?semesterId=` | The system's plan with a reason for every course. Without a semester: the one whose registration is open, or else the next one |
| `POST registration-requests/{id}/items/from-recommendation` | Adds the plan to the draft and confirms nothing: `{ recommendationSetId, rowVersion }`. 409 `PLAN_CHANGED` when a newer plan replaced it |

- `RecommendationPlanner` in the Domain orders what `RegistrationRules` allow: retakes, then what holds other required
  courses back, then late and current required courses, then electives, up to the student's own maximum.
- A student with a low average needs exactly 14 hours. When the plan stops at 13, one course gives way to a longer one,
  electives first, and an elective never replaces a required course. If no exchange helps, the plan stays short.
- `SystemPlan` compares the stored plan with the rules on every read. Only a difference stores a new set, and the old one
  becomes `Superseded`. Nothing has to be scheduled. A running semester without an open period keeps its last plan.
- Unpublished results are ignored, because a suggestion to repeat a course would reveal them.
- `RecommendedPlanTests` follows the plan through all 28 real programs. Every required
  course and choice must be done in its term.

## Errors and logs

Every error is a ProblemDetails with `type`, `title`, `status`, `traceId`, `code` and, when there is a list, `errors`:
`field` and `message` for 400, `ruleCode`, `severity` and `message` for 422.

Logs hide the values of properties such as `Password`, `Token`, `NationalId` and `StudentCode`, and any number of 14 digits.
Every line of a request carries the id that the response returns in `X-Correlation-Id`.

## Meetings and notes

| Endpoint under `/api/v1` | For |
| --- | --- |
| `GET meetings`, `GET meetings/{id}` | Both sides. Filters: `status`, `studentId`, `page`, `pageSize`. |
| `POST meetings` | A student sends `topic` only. An advisor sends `studentId` and `topic`, and may add `riskId` or `scheduledAt` with `location` and `meetingMode`. |
| `POST meetings/{id}/cancel` | Both sides, with a mandatory `reason`. An advisor refuses a request this way: there is no Rejected status. |
| `PUT meetings/{id}/schedule`, `complete`, `no-show` | The advisor. `schedule` again moves the meeting. |
| `GET notes`, `POST notes` | A student reads the shared notes. The advisor adds and reads all. Notes are never edited or deleted. |

Times carry a zone (`2026-12-24T10:00:00Z`). An advisor reaches only the meetings addressed to them, while the student is
still theirs. 409 `MEETING_CLOSED` or `MEETING_NOT_SCHEDULED` means the page is out of date.
The other side is told through `INotifier`, in the application and by email.

## Risks and notifications

| Endpoint under `/api/v1` | For |
| --- | --- |
| `GET risks?studentId=&isOpen=`, `GET warnings?studentId=` | The student (`me`) and the current advisor. |
| `GET notifications`, `POST notifications/{id}/mark-read`, `POST notifications/mark-all-read` | The user's own. |
| `GET notifications/preferences`, `PUT notifications/preferences` | The user's own. Turning email off does not touch the notifications in the application. |

- The risk check reads published results only (BR-PUB-02), so a risk never reveals a hidden grade. Data that was only
  loaded gives no risk until its results are published.
- `DetectRisks` checks every active student. Running it twice adds nothing. It commits by itself, so call it after the
  publication or the closing of the semester is saved. 409 `RISK_RUN_IN_PROGRESS` means another check is running.
- To notify somebody, call `INotifier.NotifyAsync` before your own save. It adds the rows to the same unit of work, and
  the same `DedupKey` never reaches a user twice. Never put the student code in the text: it is also the password.
- An email goes only to an address with `Users.EmailVerifiedAt`. The loader sets it, because the college itself gives
  the addresses.
- `LOW_MIDTERM` and `HIGH_ABSENCE` are Phase 2. The check neither creates nor resolves them.

## Advisor portal

| Endpoint under `/api/v1` | Answers |
| --- | --- |
| `GET advisor/dashboard` | The numbers, the meetings of the next seven days, the alerts, the students who need follow-up and the latest registrations. |
| `GET advisor/students?search=&level=&programId=&isAtRisk=&page=&pageSize=` | The current students, by name. `programs` fills the program filter. `riskType`, `riskSeverity` and `riskStatus` look for one risk that matches all of them. |
| `GET advisor/profile` | The advisor's own data. 404 `ADVISOR_PROFILE_NOT_FOUND` when the account has no advisor file. |
| `PUT advisor/profile` | The profile with the new phone number and alternate email. |

- For the role `AcademicAdvisor` only. A student's file is under `students/{id}`, as for the student. The settings page
  also uses `notifications`, `notifications/preferences` and `auth/change-password`.
- `stats` holds complete numbers, and the lists hold at most five rows. `alerts` is complete, up to 100 meeting requests:
  an active warning without an active improvement plan, a streaming case nobody was told about, and a meeting request.

- "Needs follow-up" (`isAtRisk`) is an active student with an open risk of any severity or an active warning, whose
  number is in `activeWarning`. Decided on 2026-12-24 and written once, in `AdvisorRepository`.

- The advisor sees published results only, like the student (decided on 2026-12-24). A low CGPA warning counts once the
  CGPA of its semester is published, here and in `GET warnings`.
- `PUT advisor/profile` replaces `phoneNumber` and `alternateEmail`, and an empty or missing one is removed, so send
  both. Everything else belongs to the Admin (decided on 2026-12-24).

## Improvement plans

| Endpoint under `/api/v1` | For |
| --- | --- |
| `GET improvement-plans?studentId=` | The student (`me`) and the current advisor. The active plans come first, then the closed ones. |
| `POST improvement-plans` | The current advisor. It needs `riskId` (open) or `warningId` (active). A student can have several active plans. |
| `PUT improvement-plans/{id}` | The current advisor replaces the text and the steps. 409 `REGISTRATION_CLOSED` once the registration of the semesters it names is over. |
| `POST improvement-plans/{id}/close` | `{ status, outcomeNote }` with `Completed` or `Cancelled`. |
| `PUT improvement-plans/{id}/outcome` | Corrects the result and the note of a closed plan, also after the registration. |

- The advisor writes every plan. The system creates none, and a plan registers nothing and blocks nothing.
- `changeType` holds the difference from the system's plan of `targetSemesterId`. A course outside that plan must be
  `Added`. The rule `IMPROVEMENT_PLAN_MAX_COURSES` allows 2 added and 2 removed courses in a semester, for all active
  plans of the student together.
- An added course passes the same `RegistrationRules` as a registration, and the changed term stays inside the limits of
  the hours. Broken rules answer 422. A semester whose courses do not change is not checked again.
- Registration is over when the `Regular` (or `Summer`) period of the semester ended. Late and add/drop do not extend it.
- Every change is audited as `PlanChange` with the old and new values, and the student is told.
- Manual warnings (`POST warnings`) are Phase 2.

## Student records and catalog

| Endpoint under `/api/v1` | Answers |
| --- | --- |
| `GET students/{student}/dashboard` | The first page: figures, last results, advisor, registration, active risks, next meeting and the five latest notifications. |
| `GET students/{student}/profile` | Personal and academic data, the advisor, and the progress towards graduation. |
| `GET students/{student}/progress` | The hours of each requirement category. |
| `GET students/{student}/transcript` | Every semester and attempt, with the grades and averages. |
| `GET students/{student}/study-plan` | The division plan and the program plan, with the state of each course. |
| `GET students/{student}/advisor` | The current advisor. 404 `ADVISOR_NOT_ASSIGNED` when there is none. |
| `PUT students/me/contact` | The student replaces the own `phoneNumber` and `alternateEmail`. An empty or missing one is removed, so send both. |
| `GET departments`, `divisions`, `programs?divisionId=` | Reference lists. |
| `GET courses?search=&level=&departmentId=&page=&pageSize=` | The active courses, in pages of up to 100. |
| `GET courses/{id}?student=`, `courses/{id}/prerequisites?student=` | One course, by the plan of the student. |
| `GET courses/offerings?semesterId=` | What a semester offers. |
| `GET study-plans/{id}` | A whole plan that is not a draft. |

Hours and prerequisites belong to a plan. The course page takes them from the student's plan and names it in
`studyPlanId`. A student may leave `student` out, and an advisor passes the id. When `studyPlanId` is null, the page shows
the department's hours, and an empty `prerequisites` does not mean that there are none. Course lists and offerings always
show the department's hours. In `prerequisites` every group is needed, and one course of its `oneOf` is enough.
`unknownPrerequisites` holds codes that the regulations never define. Two courses can share one `courseCode`, so link by id.

`{student}` is an id or `me`. The student and the current advisor get the same answer, except that `nationalId` is null
for the advisor: together with the student code it opens the student's account.

The dashboard asks the same parts as the pages behind it, so the numbers agree. `registration.state` is `Closed`,
`NotStarted`, `Draft` or `Registered`, with the student's own limits of hours while a period is open. `courses` is the
semester as it will be once the draft is confirmed. `notifications` is null for the advisor, because they are personal.

A result that is not published looks like a course without a result. Only `StudentRecordReader` turns enrollments and
summaries into an answer, and it removes what `GradePublications` does not show. Use it for every new endpoint about
grades. `trainingCompleted` is always null, because the database has no place for the training yet, so
`eligibleToGraduate` is `false` or null (unknown) and never true. The advisor's list is the
exception: `StudentRowReader` applies the same `ResultVisibility` to a whole page of students at once.

## Tests

The Infrastructure and Api tests need a real SQL Server. They start one in Docker, or use the server named in
`TEST_SQL_CONNECTION` (without a database: each run creates its own and deletes it).

```bash
dotnet test --project tests/AcademicAdvising.Domain.UnitTests                                    # one layer
dotnet test --project tests/AcademicAdvising.Domain.UnitTests --filter-trait "Task=T03.08"       # one task
dotnet test --project tests/AcademicAdvising.Infrastructure.Tests --filter-trait "Gate=T03"      # phase gate
dotnet test --project tests/AcademicAdvising.Api.IntegrationTests --filter-trait "Gate=T05"      # phase gate
dotnet test --project tests/AcademicAdvising.SeedData.Tests                                       # curriculum files, no database
dotnet test                                                                                      # everything
```

## Change the schema

1. Change the data dictionary first. It is the authority for tables and columns.
2. Change the entity and its configuration, and `phase1-schema.tsv` in the Infrastructure tests.
3. Add a migration. Never edit one that has been merged.

```bash
dotnet ef migrations add <Name> -p src/AcademicAdvising.Infrastructure -s src/AcademicAdvising.Api \
  -o Persistence/Migrations -- --environment Development
```
