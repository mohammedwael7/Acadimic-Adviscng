# syntax=docker/dockerfile:1

# ---------- Build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
# لما تقسّموا المشروع (Api / Domain / Infrastructure) غيّروا دول لمسار مشروع الـ API واسم الـ dll بتاعه
ARG API_PROJECT=AcademicAdvisingProject.csproj
WORKDIR /src
COPY . .
RUN dotnet restore "$API_PROJECT"
RUN dotnet publish "$API_PROJECT" -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- Runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
ARG API_DLL=AcademicAdvisingProject.dll
ENV API_DLL=${API_DLL} \
    ASPNETCORE_HTTP_PORTS=8080
WORKDIR /app
COPY --from=build /app/publish .
# مستخدم غير root موجود جاهز في images بتاعة .NET
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["sh", "-c", "exec dotnet \"$API_DLL\""]
