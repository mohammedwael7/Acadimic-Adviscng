# Deploy (Docker)

> **مهم:** `backend/` رجع للنسخة القديمة (models بس، من غير database ولا migrations)، فـ `docker compose up` للمشروع كامل **مش هيشتغل** دلوقتي.
> الفرونت لوحده بيشتغل على الـ mock بـ `npm run dev` من فولدر `frontend`. النسخة الكاملة محفوظة في الفرع `backup/main-before-backend-revert-2026-12-24`.

الفولدر ده بيشغّل المشروع كامل على جهازك بأمر واحد: **SQL Server + Backend (ASP.NET Core) + Frontend (React على nginx)**.

## المتطلبات
- Docker Desktop (أو Docker Engine + Compose v2.17 أو أحدث)

## التشغيل
```bash
cd deploy
cp .env.example .env        # أول مرة بس، وغيّري MSSQL_SA_PASSWORD و JWT_SIGNING_KEY
docker compose up -d --build
```

| الخدمة | العنوان |
|---|---|
| Frontend | http://localhost:3000 |
| Backend | http://localhost:5084 (فحص: `/health/live` و `/health/ready`) |
| SQL Server | `localhost,1433` — user `sa` والباسورد من `.env` |

## أوامر مفيدة
```bash
docker compose logs -f backend     # متابعة logs الباك
docker compose up -d --build backend   # إعادة بناء الباك بس بعد تعديل
docker compose down                # إيقاف (الداتابيز بتفضل محفوظة)
docker compose down -v             # إيقاف ومسح الداتابيز
```

## إزاي الأجزاء مربوطة ببعض
- **`db`**: SQL Server. الداتابيز محفوظة في volume اسمه `sqldata`.
- **`migrate`**: بيطبّق الـ EF Core migrations (من `AcademicAdvising.Infrastructure`) وبيقفل. الـ API مش بيبدأ غير لما يخلص بنجاح، فمش محتاجة `dotnet ef database update`.
- **`backend`**: مشروع `src/AcademicAdvising.Api`. بياخد `ConnectionStrings:AcademicAdvising` و `Jwt:SigningKey` من `.env`، فمش محتاجة User Secrets جوه Docker.
- **`frontend`**: الفرونت بيطلب `/api/v1/...` على نفس العنوان (`src/api/client.js`)، و nginx بيبعته للباك زي ما هو.
- `VITE_USE_MOCK=true` في `.env` معناه إن الفرونت شغال على الـ mock data. خليها `false` عشان يكلم الباك الحقيقي، وبعدها اعملي build تاني: `docker compose up -d --build frontend`.

## تحميل الداتا
الداتابيز بتبدأ فاضية (الجداول بس). عشان تحمّلي الداتا شغّلي الـ DataLoader من فولدر `backend` على SQL Server اللي جوه Docker، زي ما هو مكتوب في `backend/README.md`. الـ connection string بيبقى:
`Server=localhost,1433;Database=AcademicAdvising;User Id=sa;Password=<الباسورد اللي في .env>;TrustServerCertificate=True`

## CI
`.github/workflows/docker-ci.yml` بيبني image الفرونت بس ويختبرها، مع كل push أو PR بيعدّل في `frontend/` أو `deploy/`.
