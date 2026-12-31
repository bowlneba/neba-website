---
name: rebase-ef-migrations
description: Squash (rebase) the EF Core migrations of one chosen DbContext into a single new baseline, then produce the SQL that lets existing databases treat it as already applied. Use whenever the user wants to squash, rebase, collapse, flatten, reset or "start over" migrations, clean up a long migration history, or re-baseline a DbContext, even if they do not say "squash". Not for adding one migration (add-ef-migration) or fixing a merge conflict in a model snapshot.
---

# Rebase EF migrations

A squash deletes a context's migrations and generates one that builds the whole model. New databases run it. Existing databases must not: they get its history row by hand. Two things go wrong, and both are silent until later:

- A database that had **not** applied every old migration is marked as up to date and never gets the missing changes.
- Anything the old migrations did that the EF model does not describe is missing from every new database.

The steps below exist to catch those two. Work one `DbContext` at a time. Do not run anything against a shared or production database; hand the user the SQL.

## When it ships

A squash goes in one of two release slots. Which one depends on whether the major release changes the database:

| The major release (say `2.0.0`) | Squash ships in | Why |
| --- | --- | --- |
| Has schema migrations | A dedicated cleanup patch, `2.0.1`, with no other change | `2.0.0` must reach and be verified in every environment first; only then is there one known state to baseline |
| Has no DB changes | `2.0.0` itself | Every database is already at the last migration |

Settle the slot during discovery. If the request fits neither (a squash in a minor release, or bundled with new migrations), say why it is unsafe or unusual and ask before going on. The patch goes through the normal `release/vX.Y.Z` pipeline, never `hotfix.yml`, and carries no schema change: the baseline describes what `2.0.0` already deployed.

Scripts are in `scripts/` beside this file. Put working files in the session scratchpad.

## 1. Discover, then ask

Find the contexts and where their migrations live. Do not assume there is one, or that folders are separate.

```bash
dotnet ef dbcontext list
grep -rl --include='*ModelSnapshot.cs' 'DbContext(typeof(' src
grep -rn 'MigrationsHistoryTable\|HasDefaultSchema\|IDesignTimeDbContextFactory' src --include='*.cs'
```

A file belongs to a context if its `.Designer.cs` or snapshot says `[DbContext(typeof(X))]`. The folder alone does not tell you: here `Database/Migrations/Security` (`SecurityDbContext`) is nested inside `Database/Migrations` (`AppDbContext`).

Show the user each context with its folder, migration count, history table and provider. Then ask, in one question set:

1. Which context?
2. Baseline name? Default `InitialCreate`; use their name exactly if they give one.
3. Which release version will carry this, and does the major release have DB changes?
4. Confirm the history table and schema, and the provider. Read both from the code. EF's default is `__EFMigrationsHistory`; here each context has its own in its own schema (`app`, `security`).
5. Which databases exist (production, staging, each developer's local one)?

## 2. Gate: prerequisites

Stop and report if any of these fail. A squash is easy to postpone and hard to undo once a database is re-marked.

- **Clean tree, own branch.** `git status --porcelain` is empty. Create a branch if on a release or main branch.
- **No unshipped migrations.** Compare the context's folder with what production runs: `git diff --name-only origin/main -- <folder>` (or the latest release tag). Any migration that production lacks means production cannot be at the last old migration. Recommend squashing after that release deploys.
- **No open migrations elsewhere.** Other branches and PRs that add a migration for this context must merge first or regenerate after.
- **Every database is at the last old migration.** Give the user this query (column names from step 3) and wait for the answers: `SELECT migration_id FROM <schema>."<table>" ORDER BY 1 DESC LIMIT 1;`
- **No pending model changes.** `dotnet ef migrations has-pending-model-changes --context <X>` must pass, or the baseline quietly includes a change that existing databases will never get.

## 3. Record what exists, before deleting anything

`dotnet ef` needs a connection string at design time, but none of these commands connects. Set a dummy one in the environment (here `ConnectionStrings__bowlneba='Host=localhost;Database=dummy'`), which also overrides any user secret that points somewhere real. Never run `dotnet ef database update` in this procedure.

`dotnet ef` builds the project, so restore first. In a copy without a `.git` folder, set `HUSKY=0` or the build fails.

```bash
dotnet ef migrations script --context <X> --output <scratch>/old.sql
```

- **Old IDs:** one per line into `<scratch>/old-ids.txt`, taken from the `VALUES ('<id>', ...)` history inserts in `old.sql`.
- **History column names:** read them from the `CREATE TABLE` at the top of `old.sql`. Naming conventions rename them: here they are `migration_id` and `product_version`, not `"MigrationId"` and `"ProductVersion"`.
- **Hand-written work:** read every migration's `Up()` (and `Down()`) for `migrationBuilder.Sql`, `InsertData`, `UpdateData`, `DeleteData`, and any hand edit such as a custom index, collation or annotation.

  ```bash
  grep -n 'migrationBuilder\.\(Sql\|InsertData\|UpdateData\|DeleteData\)' <the context's migration files>
  grep -rn 'HasData\|HasPostgresExtension\|HasCheckConstraint\|HasSequence' <project> --include='*.cs' --exclude-dir=Migrations
  ```

Sort each hit and show the user the list:

| Kind | Survives a fresh model? | What to do |
| --- | --- | --- |
| Declared in the model (`HasData`, `HasCheckConstraint`, `HasPostgresExtension`, ...) | Yes | Nothing; confirm it appears in the new migration |
| Constraint, index, sequence, extension or collation made by raw SQL or a hand edit | **No** | Add it to the entity's configuration file (step 5) |
| Function, trigger, view, grant, or anything else EF cannot describe | **No** | Copy it into the new `Up()`/`Down()` |
| Rows inserted by raw SQL or hand-written `InsertData` that a new database needs | **No** | Copy into the new `Up()` |
| Column default left by `AddColumn(..., defaultValue:)` but not configured in the model | **No** (the parity diff in step 6 shows it) | Add it to the entity's configuration file (step 5), unless the user says new databases should not have it |
| One-time backfill or cleanup of existing rows | No, and not needed | Drop it: a new database has no rows to fix |

Grants and other scripts run by hand outside migrations (`data-migration/`) are not part of the baseline; tell the user a new database still needs them.

## 4. Preflight: get confirmation

Nothing above changes a file in the repo. Before modifying or deleting any migration file, show the user what you found (context, last old migration, what step 2 verified, the hand-written list, the release slot) and ask them to confirm all three with `AskUserQuestion`:

1. Every environment, **including production**, has applied the latest existing migration of this context.
2. No model change is pending or unmerged that they mean to keep out of this baseline: it must capture the schema as released, nothing more.
3. Every in-flight branch that added a migration on the old chain is accounted for: merged and released first, or to be regenerated after.

Ask even if step 2 passed. You can check the repo, not their databases or their plans. Anything short of yes on all three means stop; offer the query or branch list that would settle it. A general "go ahead" given before this summary does not count.

To help with the third, list branches that touch the folder: `git log --all --not HEAD --oneline --decorate -- <folder>`.

## 5. Delete and regenerate

**First, put what would be lost into the model.** A constraint or default that lives only in an old migration will be lost again at the next squash; one declared in `Database/Configurations` is carried by every baseline from now on. Make these edits after the preflight and before `migrations add`, and tell the user each one. They are the only model changes allowed in a squash, and they must describe what existing databases already have, because those databases will never run them.

- **Check constraint:** `builder.ToTable(t => t.HasCheckConstraint("<exact old name>", "<exact old expression>"))`, merged into the existing `ToTable` call. `SeriesFieldEntryConfiguration.cs` has the pattern.
- **Column default:** `.HasDefaultValue(<value>)`. This also changes inserts: EF leaves the column out when the property equals its sentinel (the CLR default unless set), so the database fills it in. If the default differs from the CLR default, add `.HasSentinel(<the default>)` or an explicit `0` or `false` would be replaced.
- **Index, sequence, extension, collation:** `HasIndex(...).HasDatabaseName(...)`, `HasSequence`, `HasPostgresExtension`, `UseCollation`, with the old names.

Look up any other API in the EF Core docs before using it. If EF cannot describe the object, leave it for the new `Up()`.

Then delete the old files. Delete only files tied to the chosen context: every `.Designer.cs` and snapshot with `[DbContext(typeof(X))]`, plus the `.cs` migration beside each designer file. Never delete the folder recursively. List the files first; if a `.cs` file is left in the folder that no designer claims, ask.

```bash
grep -rl 'DbContext(typeof(<X>))' <project>   # then add each designer's sibling .cs
```

```bash
dotnet ef migrations add <Name> --context <X> --output-dir <folder, relative to the project> \
  --project <project> --startup-project <startup>
```

Pass the old folder as `--output-dir` so the namespace stays the same. Here `.config/dotnet-ef.json` supplies both project flags; the folders are `Database/Migrations` and `Database/Migrations/Security`.

EF 11 names the class `_<timestamp>_<Name>`, which this repo's analyzer (S101) rejects. Rename the class to `<Name>` in both the `.cs` and `.Designer.cs` files, leaving the `[Migration("...")]` ID and the file names alone. Do it before the next `dotnet ef` command: every one of them builds first. Then run `dotnet build`. `.editorconfig` marks only `Database/Migrations/*.cs` as generated, so a `Security` migration fails analyzers (CA1062) until its `.cs` file starts with `// <autogenerated />`, as the old `Security_Init` did.

Check that each configuration edit appears in the new migration. Then copy the remaining hand-written items from step 3 into it, ordering `CreateTable` columns as `add-ef-migration` describes. Do not hand-edit the snapshot. Check that the other contexts' files are untouched with `git status`.

## 6. Prove schema parity

This is the test that the baseline equals the history it replaces. Do it on a throwaway server of the same major version as production, never the dev database.

```bash
dotnet ef migrations script --context <X> --output <scratch>/new.sql

docker run -d --name ef-rebase-check -e POSTGRES_PASSWORD=check postgres:<major>
until docker exec ef-rebase-check pg_isready -h localhost -q; do sleep 1; done
for db in old new; do
  docker exec ef-rebase-check createdb -U postgres $db
  docker exec -i ef-rebase-check psql -X -q -v ON_ERROR_STOP=1 -U postgres -d $db < <scratch>/$db.sql
  docker exec -i ef-rebase-check psql -X -A -t -U postgres -d $db < <skill>/scripts/schema-inventory.sql > <scratch>/$db.inventory
done
diff <scratch>/old.inventory <scratch>/new.inventory
```

The inventory ignores column order. Also compare seeded rows (`pg_dump --data-only --inserts <db> | grep '^INSERT' | grep -v __EFMigrationsHistory | sort` for both); backfills matched no rows in an empty database, so any difference is real. Explain or fix every line of both diffs. A missing constraint, default or index is fixed in its configuration file, not only in the migration: then delete the new baseline files, regenerate, and compare again. One harmless kind: PostgreSQL 18 names `NOT NULL` constraints, and a renamed column keeps the old name, so only the name differs. Keep the container for step 7, then remove it with `docker rm -f ef-rebase-check`.

Grants are not in the inventory. If the old migrations granted anything, compare it by hand.

## 7. Production SQL

Take the new MigrationId from the `[Migration("...")]` attribute in the new designer file, and `ProductVersion` from its `HasAnnotation("ProductVersion", ...)`. Read them; do not compose the timestamp.

```bash
bash <skill>/scripts/history-sql.sh --schema <schema> --table __EFMigrationsHistory \
  --id-column <col> --version-column <col> \
  --new-id <id> --product-version <version> --old-ids <scratch>/old-ids.txt > <scratch>/rebase-<X>.sql
```

The SQL checks that all old rows and no unknown rows are present, backs up the table, swaps the rows, and ends in `ROLLBACK` so the first run changes nothing. Rehearse it on the `old` database from step 6 with `ROLLBACK` changed to `COMMIT`: it should succeed, leave one row, and say "Already rebased" if run again.

The script is PostgreSQL only. For another provider, write the same checks in that dialect.

Show the user the SQL, and save it where it will outlive the scratchpad and can be reviewed with the change (here the release's `docs/go-live/vX.Y.Z.md` or the PR description).

## 8. Tidy up and hand over

- **Tests that migrate to an old migration by name** now fail. Find them (`grep -rn '<old id>' tests`), and tell the user which ones you will delete; they tested migrations that no longer exist. Keep any assertion about the current schema by moving it to a configuration test. Then run `dotnet build` and the integration tests.
- Ask the user to read the new migration and the model snapshot before committing. Do not commit for them.
- Give the deploy order, and do not soften it: **run the SQL on each existing database before the baseline code reaches it.** Here `cd.yml` runs `MigrateAsync` on deploy, which would try to create tables that already exist. Between the SQL and that deploy, run no migration from the old code (it would see every old migration as pending). A hotfix cannot carry this change.
- After deploy, verify each existing database: one history row, and `dotnet ef migrations list --context <X> --connection <that database>` shows nothing pending (the user runs this). Drop the `_before_` backup table once satisfied.
- Developers with local databases run the same SQL or recreate them.
- To undo before deploying: revert the commit, and if the SQL already ran, restore the history rows from the `_before_` table.

## Report

End with the release reminder first, filled in with real versions, followed by the production SQL itself in a code block:

> **Ship in `<version>`**: a dedicated no-op patch after `<major>` is verified everywhere / bundled into `<major>`, which has no DB changes. Run this SQL on each existing database before that release deploys.

Then: context and baseline name; new MigrationId and ProductVersion; old migrations removed; hand-written items carried over, dropped, and why; parity result; path to the SQL; what is still the user's to do.
