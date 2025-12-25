#!/bin/bash
set -e

psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" <<-EOSQL
DO \$\$
BEGIN
   IF NOT EXISTS (SELECT FROM pg_database WHERE datname = '$USER_DB_NAME') THEN
      CREATE DATABASE "$USER_DB_NAME";
   END IF;

   IF NOT EXISTS (SELECT FROM pg_database WHERE datname = '$FILE_DB_NAME') THEN
      CREATE DATABASE "$FILE_DB_NAME";
   END IF;
END
\$\$;
EOSQL

echo "✅ Databases initialized: $USER_DB_NAME, $FILE_DB_NAME"
echo "   PostgreSQL server is ready for use."