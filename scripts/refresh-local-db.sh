#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

usage() {
  cat <<'EOF'
Usage: ./scripts/refresh-local-db.sh <resource-group> <sql-server> <database>

Copies an Azure SQL database on the same server, exports the copy, and imports
it into a new local SQL Server database. The temporary Azure copy incurs charges
until deleted. The active Azure CLI subscription is used.

Requires az login, SqlPackage, Docker Compose, and nc. The Azure identity needs
permission to create/delete database copies and export the copy's schema and data.
The local SQL Server sa password is read from the terminal.
EOF
}

if [[ "${1:-}" == "-h" || "${1:-}" == "--help" ]]; then
  usage
  exit 0
fi

if [[ $# -ne 3 ]]; then
  usage >&2
  exit 1
fi

RESOURCE_GROUP="$1"
SERVER="$2"
DATABASE="$3"
if [[ -z "$RESOURCE_GROUP" || ! "$SERVER" =~ ^[a-zA-Z0-9-]+$ || ! "$DATABASE" =~ ^[a-zA-Z0-9_-]+$ ]]; then
  echo "Invalid resource group, server, or database name." >&2
  exit 1
fi

for command in az sqlpackage docker nc; do
  if ! command -v "$command" >/dev/null 2>&1; then
    echo "Missing required command: $command" >&2
    exit 1
  fi
done

docker compose version >/dev/null
SUBSCRIPTION="$(az account show --query id --output tsv)"
if [[ -z "$SUBSCRIPTION" ]]; then
  echo "No active Azure subscription. Run az login first." >&2
  exit 1
fi
SERVER_FQDN="$(az sql server show --resource-group "$RESOURCE_GROUP" --name "$SERVER" \
  --subscription "$SUBSCRIPTION" --query fullyQualifiedDomainName --output tsv)"
if [[ ! "$SERVER_FQDN" =~ ^[a-zA-Z0-9.-]+$ ]]; then
  echo "Could not determine the Azure SQL server hostname." >&2
  exit 1
fi

printf 'Local SQL Server sa password: ' >&2
IFS= read -r -s LOCAL_PASSWORD </dev/tty
printf '\n' >&2
if [[ -z "$LOCAL_PASSWORD" ]]; then
  echo "A local SQL Server password is required." >&2
  exit 1
fi

umask 077
WORKDIR="$(mktemp -d "${TMPDIR:-/tmp}/perfi-refresh.XXXXXXXX")"
TOKEN="${WORKDIR##*.}"
AZURE_COPY="perfi-refresh-${TOKEN}"
LOCAL_DATABASE="PerFi_Copy_$(date -u +%Y%m%d%H%M%S)_${TOKEN}"
BACPAC="${WORKDIR}/database.bacpac"
COPY_REQUESTED=false
COPY_COMPLETED=false
IMPORT_STARTED=false

cleanup() {
  local result=$?
  local existing owner
  trap - EXIT
  if [[ "$result" -ne 0 && "$IMPORT_STARTED" == true ]]; then
    echo "The local database ${LOCAL_DATABASE} may be incomplete; inspect it before using it." >&2
  fi
  if [[ "$COPY_REQUESTED" == true ]]; then
    if existing="$(az sql db list --resource-group "$RESOURCE_GROUP" --server "$SERVER" \
      --subscription "$SUBSCRIPTION" --query "[?name=='${AZURE_COPY}'].name | [0]" --output tsv)"; then
      if [[ -n "$existing" ]]; then
        if owner="$(az sql db show --resource-group "$RESOURCE_GROUP" --server "$SERVER" \
          --name "$AZURE_COPY" --subscription "$SUBSCRIPTION" \
          --query 'tags.PerFiTemporaryRefresh' --output tsv)" && [[ "$owner" == "$TOKEN" ]]; then
          echo "Deleting temporary Azure database ${AZURE_COPY}..."
          if ! az sql db delete --resource-group "$RESOURCE_GROUP" --server "$SERVER" \
            --name "$AZURE_COPY" --subscription "$SUBSCRIPTION" --yes --output none; then
            echo "ERROR: Delete Azure database ${AZURE_COPY} manually in subscription ${SUBSCRIPTION}." >&2
            result=1
          fi
        else
          echo "ERROR: Could not verify ownership of Azure database ${AZURE_COPY}; inspect and delete it manually if appropriate." >&2
          result=1
        fi
      elif [[ "$COPY_COMPLETED" != true ]]; then
        echo "WARNING: The Azure copy request did not complete; check for a delayed ${AZURE_COPY} in subscription ${SUBSCRIPTION}." >&2
      fi
    else
      echo "ERROR: Could not check Azure database ${AZURE_COPY}; inspect and delete it manually if present." >&2
      result=1
    fi
  fi
  if ! rm -f "$BACPAC" || ! rmdir "$WORKDIR"; then
    echo "ERROR: Could not remove temporary data in ${WORKDIR}; remove it securely." >&2
    result=1
  fi
  exit "$result"
}
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

echo "Azure subscription: ${SUBSCRIPTION}"
echo "Source: ${SERVER_FQDN}/${DATABASE}"
echo "Temporary Azure database: ${AZURE_COPY}"
echo "New local database: ${LOCAL_DATABASE}"

existing="$(az sql db list --resource-group "$RESOURCE_GROUP" --server "$SERVER" \
  --subscription "$SUBSCRIPTION" --query "[?name=='${AZURE_COPY}'].name | [0]" --output tsv)"
if [[ -n "$existing" ]]; then
  echo "Temporary Azure database name already exists; no changes made." >&2
  exit 1
fi

echo "Starting local SQL Server..."
docker compose -f "${ROOT}/docker-compose.yml" up -d sqlserver
container_id="$(docker compose -f "${ROOT}/docker-compose.yml" ps -q sqlserver)"
if [[ -z "$container_id" ]]; then
  echo "Local SQL Server container did not start." >&2
  exit 1
fi
ready=false
for ((attempt = 0; attempt < 120; attempt++)); do
  if [[ "$(docker inspect --format '{{.State.Running}}' "$container_id")" != "true" ]]; then
    echo "Local SQL Server container is not running." >&2
    exit 1
  fi
  if nc -z 127.0.0.1 1433; then
    ready=true
    break
  fi
  sleep 1
done
if [[ "$ready" != true ]]; then
  echo "Local SQL Server did not become ready on port 1433." >&2
  exit 1
fi

echo "Checking local SQL Server and destination..."
destination_exists="$(docker compose -f "${ROOT}/docker-compose.yml" exec -T \
  -e "SQLCMDPASSWORD=${LOCAL_PASSWORD}" sqlserver /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -C -b -h -1 -W -l 15 \
  -Q "SET NOCOUNT ON; SELECT CASE WHEN DB_ID(N'${LOCAL_DATABASE}') IS NULL THEN 0 ELSE 1 END;")"
if [[ "$destination_exists" != "0" ]]; then
  echo "Local destination ${LOCAL_DATABASE} already exists or could not be checked." >&2
  exit 1
fi

echo "Creating consistent Azure database copy..."
COPY_REQUESTED=true
az sql db copy --resource-group "$RESOURCE_GROUP" --server "$SERVER" --name "$DATABASE" \
  --dest-name "$AZURE_COPY" --tags "PerFiTemporaryRefresh=${TOKEN}" \
  --subscription "$SUBSCRIPTION" --output none
COPY_COMPLETED=true

echo "Exporting Azure copy..."
sqlpackage /Action:Export "/TargetFile:${BACPAC}" \
  "/SourceConnectionString:Server=tcp:${SERVER_FQDN},1433;Initial Catalog=${AZURE_COPY};Authentication=Active Directory Default;Encrypt=True;TrustServerCertificate=False;"

echo "Importing into local database ${LOCAL_DATABASE}..."
IMPORT_STARTED=true
sqlpackage /Action:Import "/SourceFile:${BACPAC}" \
  /TargetServerName:localhost,1433 "/TargetDatabaseName:${LOCAL_DATABASE}" \
  /TargetUser:sa "/TargetPassword:${LOCAL_PASSWORD}" \
  /TargetEncryptConnection:Optional /TargetTrustServerCertificate:True

echo "Verifying the local database..."
verified_database="$(docker compose -f "${ROOT}/docker-compose.yml" exec -T \
  -e "SQLCMDPASSWORD=${LOCAL_PASSWORD}" sqlserver /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -C -d "$LOCAL_DATABASE" -b -h -1 -W \
  -Q 'SET NOCOUNT ON; SELECT DB_NAME();')"
if [[ "$verified_database" != "$LOCAL_DATABASE" ]]; then
  echo "Could not verify local database ${LOCAL_DATABASE}." >&2
  exit 1
fi
unset LOCAL_PASSWORD

echo "Imported and verified ${LOCAL_DATABASE}. Existing local databases were not changed."
echo "Set Database__UseLocalConnection=true and point ConnectionStrings__LocalConnection"
echo "at localhost,1433 with Initial Catalog=${LOCAL_DATABASE} before starting the API."
