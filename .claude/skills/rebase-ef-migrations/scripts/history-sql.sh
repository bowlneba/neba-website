#!/usr/bin/env bash
# Prints PostgreSQL that swaps a database's old migration history rows for one baseline row.
# It only prints; it never connects to a database. The SQL ends in ROLLBACK, so the first run is a dry run.
#
# Usage:
#   history-sql.sh --schema app --table __EFMigrationsHistory \
#     --id-column migration_id --version-column product_version \
#     --new-id 20270101000000_InitialCreate --product-version 11.0.1 \
#     --old-ids old-ids.txt
#
# old-ids.txt holds one old MigrationId per line. Use --schema "" for a table in the default search path.
set -euo pipefail

schema="" table="" id_column="" version_column="" new_id="" product_version="" old_ids=""

while [ $# -gt 0 ]; do
  [ $# -ge 2 ] || { echo "Missing value for $1" >&2; exit 2; }
  case "$1" in
    --schema) schema="$2" ;;
    --table) table="$2" ;;
    --id-column) id_column="$2" ;;
    --version-column) version_column="$2" ;;
    --new-id) new_id="$2" ;;
    --product-version) product_version="$2" ;;
    --old-ids) old_ids="$2" ;;
    *) echo "Unknown argument: $1" >&2; exit 2 ;;
  esac
  shift 2
done

for required in table id_column version_column new_id product_version old_ids; do
  [ -n "${!required}" ] || { echo "Missing --${required//_/-}" >&2; exit 2; }
done
[ -r "$old_ids" ] || { echo "Cannot read $old_ids" >&2; exit 2; }

# Values are pasted into SQL, so accept only the shapes EF produces.
ident='^[A-Za-z_][A-Za-z0-9_]*$'
migration='^[0-9]{14}_[A-Za-z0-9_]+$'
[[ -z "$schema" || "$schema" =~ $ident ]] || { echo "Bad schema: $schema" >&2; exit 2; }
for name in "$table" "$id_column" "$version_column"; do
  [[ "$name" =~ $ident ]] || { echo "Bad identifier: $name" >&2; exit 2; }
done
[[ "$new_id" =~ $migration ]] || { echo "Bad new MigrationId: $new_id" >&2; exit 2; }
[[ "$product_version" =~ ^[0-9]+\.[0-9]+\.[0-9]+[A-Za-z0-9.+-]*$ ]] || { echo "Bad ProductVersion: $product_version" >&2; exit 2; }

list="" count=0
while IFS= read -r id || [ -n "$id" ]; do
  id="${id%$'\r'}"
  [ -n "$id" ] || continue
  [[ "$id" =~ $migration ]] || { echo "Bad old MigrationId: $id" >&2; exit 2; }
  [ "$id" != "$new_id" ] || { echo "The new MigrationId is also in the old list" >&2; exit 2; }
  list="${list:+$list,
      }'$id'"
  count=$((count + 1))
done < "$old_ids"
[ "$count" -gt 0 ] || { echo "No old MigrationIds in $old_ids" >&2; exit 2; }

prefix=""
[ -z "$schema" ] || prefix="\"$schema\"."
history="$prefix\"$table\""
backup="$prefix\"${table}_before_${new_id%%_*}\""
id="\"$id_column\""
version="\"$version_column\""

cat <<SQL
-- Rebase $history onto $new_id
-- Replaces $count rows with 1. Run with: psql -v ON_ERROR_STOP=1 -f <this file>
-- It ends in ROLLBACK. Read the output, then change the last line to COMMIT and run it again.
BEGIN;

LOCK TABLE $history IN ACCESS EXCLUSIVE MODE;

SELECT $id, $version FROM $history ORDER BY $id;

DO \$rebase\$
DECLARE
  old_ids text[] := ARRAY[
      $list];
  found integer;
  unknown text;
BEGIN
  SELECT count(*) INTO found FROM $history WHERE $id = ANY (old_ids);

  IF found = 0 AND EXISTS (SELECT 1 FROM $history WHERE $id = '$new_id') THEN
    RAISE NOTICE 'Already rebased; nothing to do.';
    RETURN;
  END IF;

  IF found <> $count THEN
    RAISE EXCEPTION 'Stop: % of $count old migrations are applied. Bring this database to the last old migration first.', found;
  END IF;

  SELECT string_agg($id, ', ') INTO unknown FROM $history WHERE NOT ($id = ANY (old_ids));
  IF unknown IS NOT NULL THEN
    RAISE EXCEPTION 'Stop: history holds rows this rebase does not know about: %', unknown;
  END IF;

  CREATE TABLE $backup AS TABLE $history;
  DELETE FROM $history WHERE $id = ANY (old_ids);
  INSERT INTO $history ($id, $version) VALUES ('$new_id', '$product_version');
END
\$rebase\$;

-- Expect exactly one row: $new_id
SELECT $id, $version FROM $history ORDER BY $id;

ROLLBACK; -- change to COMMIT after reviewing the output
SQL
