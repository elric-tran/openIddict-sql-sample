#!/bin/sh
set -eu

PROJECT_PATH="${IDENTITYSERVER_PROJECT_PATH:-src/IdentityServer/IdentityServer.csproj}"
START_APP="${1:-}"

echo "Running IdentityServer EF Core migrations for ${PROJECT_PATH}"
echo "Using SQL connection target from ConnectionStrings__DefaultConnection or appsettings.json"
echo "Note: Docker/Linux containers require SQL authentication; Windows Integrated Security causes Kerberos/GSSAPI errors unless Kerberos is configured."
dotnet restore "${PROJECT_PATH}"
dotnet run --project "${PROJECT_PATH}" -- --migrate-only

if [ "${START_APP}" = "--run-app" ]; then
  echo "Starting IdentityServer"
  exec dotnet run --project "${PROJECT_PATH}" --urls http://0.0.0.0:5000
fi
