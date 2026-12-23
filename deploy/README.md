# Deploy (Docker)

الفولدر ده بيشغّل المشروع كامل على جهازك بأمر واحد: **SQL Server + Backend (ASP.NET Core) + Frontend (React على nginx)**.

## المتطلبات
- Docker Desktop (أو Docker Engine + Compose v2.17 أو أحدث)

## التشغيل
```bash
cd deploy
cp .env.example .env        # أول مرة بس، وغيّري MSSQL_SA_PASSWORD
docker compose up -d --build
```

| الخدمة | العنوان |
|---|---|
| Frontend | http://localhost:3000 |
| Backend | http://localhost:5084 (فحص: `/health`) |
| SQL Server | `localhost,1433` — user `sa` والباسورد من `.env` |

## أوامر مفيدة
```bash
docker compose logs -f backend     # متابعة logs الباك
docker compose up -d --build backend   # إعادة بناء الباك بس بعد تعديل
docker compose down                # إيقاف (الداتابيز بتفضل محفوظة)
docker compose down -v             # إيقاف ومسح الداتابيز
```

## إزاي الأجزاء مربوطة ببعض
- الفرونت بيتبني بـ `VITE_API_URL=/api`، و nginx بيبعت أي request بيبدأ بـ `/api/` للباك **من غير ما يشيل `/api`**.
  يعني `api.get("/student/transcript")` بيوصل للباك على `/api/student/transcript`، فالـ controllers لازم يكون الـ route بتاعها بيبدأ بـ `api/` (مثلاً `[Route("api/student")]`).
- الباك بياخد الـ connection string من `ConnectionStrings:DefaultConnection`، والـ compose بيحطه أوتوماتيك على السيرفر `db`.
- `VITE_USE_MOCK=true` في `.env` معناه إن الفرونت شغال على الـ mock data. لما الـ endpoints تبقى جاهزة خليها `false` واعملي build تاني للفرونت.

## لما تقسّموا الباك لمشاريع (Api / Domain / Infrastructure)
في `backend.Dockerfile` غيّري `API_PROJECT` و `API_DLL` لمسار واسم مشروع الـ API. باقي المشاريع بتتبني معاه أوتوماتيك لأنها references.

## CI
`.github/workflows/docker-ci.yml` بيبني الـ images ويشغّل الـ stack كامل ويختبره مع كل push أو PR بيعدّل في `backend/` أو `frontend/` أو `deploy/`.
