#!/usr/bin/env bash
# الفحوصات اللي لازم تعدي قبل أي Merge على main.
# بيستخدمها الـ Workflow في الفحص العادي، وبعد إصلاح Claude عشان نتأكد إن الإصلاح نجح.
# تقدروا تشغلوها محليًا من أول الريبو: bash .github/scripts/ci-checks.sh
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$ROOT"

echo "::group::Frontend: install"
(cd frontend && npm ci --no-audit --no-fund)
echo "::endgroup::"

echo "::group::Frontend: lint"
(cd frontend && npm run lint)
echo "::endgroup::"

echo "::group::Frontend: build"
(cd frontend && npm run build)
echo "::endgroup::"

echo "::group::Frontend: tests"
# بيشتغل بس لما يتضاف سكربت "test" في package.json
(cd frontend && npm run test --if-present)
echo "::endgroup::"

echo "::group::Backend: build"
dotnet build backend/AcademicAdvisingProject.slnx --configuration Release
echo "::endgroup::"

echo "::group::Backend: tests"
# بيشتغل بس لما يكون فيه مشروع اختبارات (*Tests.csproj)
if find . -name "*Tests.csproj" -not -path "*/node_modules/*" | grep -q .; then
  dotnet test backend/AcademicAdvisingProject.slnx --configuration Release --no-build
else
  echo "No test projects yet, skipping."
fi
echo "::endgroup::"

echo "All checks passed."
