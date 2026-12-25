#!/usr/bin/env bash
set -euo pipefail
export MSSQL_SA_PASSWORD="Aa7!$(openssl rand -hex 24)"
echo "::add-mask::$MSSQL_SA_PASSWORD"
docker run -d --name rh-db -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD -p 127.0.0.1:1433:1433 mcr.microsoft.com/mssql/server:2022-latest
trap 'if [[ -n "${api_pid:-}" ]]; then kill "$api_pid" || true; fi; docker rm -f rh-db >/dev/null' EXIT
for i in {1..60}; do
  if docker logs rh-db 2>&1 | grep 'ready for client connections' >/dev/null; then break; fi
  sleep 2
done
export ConnectionStrings__DefaultConnection="Server=127.0.0.1;Database=RestaurantHubCI;User Id=sa;Password=$MSSQL_SA_PASSWORD;TrustServerCertificate=True"
export Jwt__Key="$(openssl rand -base64 48)" Jwt__Issuer=ci Jwt__Audience=ci
export Database__ApplyMigrations=true ASPNETCORE_ENVIRONMENT=Production
cd artifacts/site
./RestaurantHub.API --urls http://127.0.0.1:5099 &
api_pid=$!
url=http://127.0.0.1:5099
curl --retry 35 --retry-delay 2 --retry-connrefused --max-time 10 -fsS "$url/health/ready" | grep -q '"ready"'
curl -fsS "$url/api/restaurants" | grep -Fx '[]'
curl -fsS "$url/restaurants/1" | grep -q 'id="root"'
test "$(curl -s -o /dev/null -w '%{http_code}' "$url/api/manager/orders")" = 401
test "$(curl -s -o /dev/null -w '%{http_code}' "$url/api/unknown")" = 404
