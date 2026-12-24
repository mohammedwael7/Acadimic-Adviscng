# Academic Advising frontend

React 19 and Vite. The student and advisor portals, in Arabic, from right to left.

## Run it

```bash
npm install
npm run dev        # http://localhost:5173
npm test           # Vitest and React Testing Library, on the mock backend
npm run lint
npm run build
```

## Mock or real backend

| Variable | Meaning |
| --- | --- |
| `VITE_USE_MOCK` | `true` answers every request inside the browser with demo data. This is the value in `.env`. |
| `VITE_API_URL` | The address of the API, without a slash at the end. Development uses `http://localhost:5084`. |

For the real API, put this in `.env.local` (never committed):

```
VITE_USE_MOCK=false
VITE_API_URL=http://localhost:5084
```

With the real API only sign-in works today: login, get the code, change password, token renewal and logout. The other
pages show an error with a retry button until their endpoints are connected (see the last section).

The mock lives in `src/mock`. It keeps its changes in memory, so a page reload starts the demo again. Its rules are
only good enough for the screens to react. **The real academic rules belong to the backend**, and no page calculates one:
limits, eligibility and messages all come from the answers.

### Demo accounts (mock only, no real person)

| Account | Sign in with | Shows |
| --- | --- | --- |
| Level 3 student | `29901011234567` / `ZAG-2025-00421` | Open registration, an improvement plan |
| Low GPA student | `30501011234501` / `ZAG-2025-00502` | A warning, risks, a 14 hour limit |
| Level 1 student | `30701011234502` / `ZAG-2026-00503` | Streaming choices |
| Summer student | `30501011234503` / `ZAG-2025-00504` | Summer registration |
| Late student | `30501011234504` / `ZAG-2025-00505` | A closed registration period |
| Advisor | `advisor.demo@zagazig-university.test` / `AdvisorDemo123!` | The advisor portal |
| New advisor | `new.advisor@zagazig-university.test` / `Temp-12345` | A temporary password that must be changed |

The code of the "forgot password" page is `73104`.

## Where things are

The code is grouped by feature. A feature folder holds its pages, its styles, and the services and hooks only it uses.
What both portals use lives in `shared`.

| Folder | Holds |
| --- | --- |
| `src/app` | `App.jsx` (every route), `routes/` (the guard and each role's first screen) |
| `src/features/auth` | Sign-in of both roles, the code, password reset and change, `AuthContext`, `authService.js` |
| `src/features/landing` | The public first page (`/`). Its button opens the student login at `/login`. A new screen is added to `features.js` and `FeaturePreview.jsx` |
| `src/features/student` | The student portal: its layout and menu, then one folder per feature (`dashboard`, `profile`, `study-plan`, `streaming`, `courses`, `registration`, `transcript`, `advising`, `risks`, `settings`) |
| `src/features/advisor` | The advisor portal: its layout, menu and `advisorService.js`, then `dashboard`, `students` (the student's file and the improvement plan), `meetings`, `notifications`, `settings` |
| `src/shared/api` | `client.js` (address, token, renewal), `session.js`, `errors.js` (one `ApiError` for every failure) |
| `src/shared/services` | The endpoints both portals call: `students.js`, `followUp.js`, `notifications.js`. Pages never call the client directly. |
| `src/shared/hooks` | `useApi` loads, `useAction` changes |
| `src/shared/ui` | Card, Table, Button, Modal and the other shared pieces |
| `src/shared/academic` | Pieces that know the subject, shared by both portals (transcript, study plan, follow-up) |
| `src/shared/components`, `layout` | Shared dialogs and forms; the portal frame, header and sidebar |
| `src/shared/utils/labels.js` | The only place that turns the enum names of the API into Arabic |
| `src/mock` | The mock backend (`server.js` answers the API paths, `db.js` holds the demo data) |
| `src/tests` | Tests of whole screens |

A feature may use `shared` and its own portal's folders. When a second portal needs a piece, it moves to `shared`.

## Rules to keep

- Streaming choices are saved only when every possible choice is ranked: all the programs of the division, up to the
  most the period allows. The mock refuses a shorter list (`STREAMING_INCOMPLETE`); the backend must refuse it too.
- The student code is the student's password, and the national id is enough to get the code. Advisor screens show the
  university number (the student code, `studentNumber`), as the design does, and never the national id.
- The registration has no approval step. The advisor only reads it.
- Course withdrawal does not exist in this faculty.

## Connecting the rest of the API

The mock answers the paths of the API document (`/api/v1`). The backend branches that are being built use some other field
names, for example `courseCode`, `titleAr` and `creditHours` where the pages read `code`, `name` and `credits`. Translate
them in the services (`src/shared/services` or the feature's own service), one feature at a time, so that the pages do not change.

These are used here and are **not in the API document yet**. The backend has to confirm them:

- `PUT /students/me/contact`: phone number and alternate email
- `GET` and `PUT /advisor/profile`: the advisor's own data and phone number
- `POST /auth/password-reset/request-code`, `verify-code` and `reset`
- `request` and `editableUntil` in the current registration period
- `suggestions` in the improvement plans of a student, for the advisor only
- `studentNumber` in each row of `GET /advisor/students` and in every meeting (the profile already returns it)
- `PUT /improvement-plans/{id}/outcome`: the advisor corrects the result (`Completed` or `Cancelled`) and the note of a
  plan that is already closed
- `studentId` and `meetingId` in a notification, to open its subject
- The fields of the two dashboards
