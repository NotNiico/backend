#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"

DB=BUSINESS_MANAGEMENT_DB
MODE="${1:-}"

if [ "$MODE" != "install" ] && [ "$MODE" != "reset" ]; then
  echo "Uso: ./db.sh install   crea la base y carga los datos de la entrega"
  echo "     ./db.sh reset     borra la base y las imágenes subidas, y la vuelve a cargar"
  exit 1
fi

sq() {
  docker compose exec -T sql bash -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -I -W -f 65001 "$@"' sqlcmd "$@"
}

printf "Esperando a SQL Server"
for _ in $(seq 1 60); do
  sq -Q "SELECT 1" >/dev/null 2>&1 && break
  printf "."
  sleep 2
done
echo

EXISTS=$(sq -h -1 -W -Q "SET NOCOUNT ON; SELECT CASE WHEN DB_ID('$DB') IS NULL THEN 0 ELSE 1 END" | tr -d '[:space:]')

if [ "$MODE" = "install" ] && [ "$EXISTS" = "1" ]; then
  echo "La base $DB ya existe. Para borrarla y cargarla de nuevo: ./db.sh reset"
  exit 1
fi

if [ "$MODE" = "reset" ]; then
  docker compose stop api
  if [ "$EXISTS" = "1" ]; then
    sq -Q "ALTER DATABASE $DB SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE $DB;"
  fi
  docker compose run --rm --no-deps --entrypoint sh api -c 'rm -rf /app/wwwroot/uploads/*'
fi

sq -Q "CREATE DATABASE $DB COLLATE Modern_Spanish_CI_AS"

for f in db/schema.sql \
         migrations/18_payouts.sql \
         migrations/19_payout_notices.sql \
         migrations/23_google_sign_in.sql \
         migrations/24_organization_archive.sql \
         migrations/26_target_archive.sql \
         migrations/27_payout_notice_nothing_due.sql \
         db/seed_roles.sql \
         db/seed_entrega.sql; do
  echo "-> $f"
  sq -d "$DB" -i "/optimeet/$f" >/tmp/optimeet-db.log 2>&1 || { cat /tmp/optimeet-db.log; exit 1; }
done

tail -n 12 /tmp/optimeet-db.log
docker compose up -d api
echo "Base $DB lista."
