# syntax=docker/dockerfile:1

# ---------- Build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG API_PROJECT=src/AcademicAdvising.Api/AcademicAdvising.Api.csproj
WORKDIR /src
COPY . .
RUN dotnet restore "$API_PROJECT"
RUN dotnet publish "$API_PROJECT" -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- EF Core migrations bundle ----------
# ملف تنفيذي واحد بيطبّق كل الـ migrations على الداتابيز (بدل dotnet ef database update)
FROM build AS migrations-build
RUN dotnet tool restore
# dotnet ef بيبني الـ host بتاع الـ API عشان يلاقي الـ DbContext، والـ Infrastructure بترفض تبدأ من غير
# connection string. القيمة دي placeholder للـ build بس (مفيش اتصال)، والحقيقية بتيجي وقت التشغيل.
RUN ConnectionStrings__AcademicAdvising="Server=build-placeholder;Database=AcademicAdvising;TrustServerCertificate=True" \
    dotnet ef migrations bundle \
      -p src/AcademicAdvising.Infrastructure \
      -s src/AcademicAdvising.Api \
      --configuration Release -o /app/efbundle

# ---------- Migrator (بيشتغل مرة واحدة قبل الـ API) ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS migrator
WORKDIR /app
COPY --from=migrations-build /app/efbundle .
USER $APP_UID
ENTRYPOINT ["sh", "-c", "exec ./efbundle --connection \"$ConnectionStrings__AcademicAdvising\""]

# ---------- API runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
ENV ASPNETCORE_HTTP_PORTS=8080
WORKDIR /app
COPY --from=build /app/publish .
# مستخدم غير root موجود جاهز في images بتاعة .NET
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "AcademicAdvising.Api.dll"]
