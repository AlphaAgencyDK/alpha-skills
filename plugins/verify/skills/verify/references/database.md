# Rung 3 — rehearsing against real data

A migration that "looks right" and a migration that applies to the rows that
exist are different claims. The gap between them is where constraint
violations, empty backfills and half-dropping joins live.

The method: **run it for real, inside a transaction, then roll back.**

---

## The rehearsal

```bash
{ echo "begin;"
  cat supabase/migrations/20260911_the_change.sql
  cat <<'SQL'
-- assert, in SQL, the things you believe
select count(*) as backfilled from public.new_table;
select count(*) as should_be_zero from public.old_table where the_old_column is not null;
-- and read one row you can recognise by name
select * from public.the_view where client_id = '<a real id>' order by created_at desc limit 5;
rollback;
SQL
} | psql "$CONN" -v ON_ERROR_STOP=1
```

`ON_ERROR_STOP=1` matters: without it psql carries on after a failed statement
and the tail looks fine.

### What to assert

- **Counts before and after.** A backfill whose `where` matches nothing succeeds
  silently. Know the number you expect *before* you run it.
- **The thing you removed is gone** — a dropped column, a NULLed field.
- **One row you can recognise.** A count of 28 is a number; twenty-eight company
  names you can read tell you whether the rule caught the right rows. This is
  the single highest-value assertion in the file.
- **For a view: per-source totals.** `select source, count(*) from the_view
  group by source` immediately exposes a join that dropped a whole branch.

### Back up first

Anything a migration drops or overwrites goes to a file **before** the real run,
even when it is four rows:

```bash
psql "$CONN" -tAc "copy (select * from t where col is not null) to stdout with (format csv, header true)" \
  > .handover/backup-t-col.csv
```

Cheap, and it turns "irreversible" into "recoverable", which changes what you
are allowed to do without asking.

---

## Finding the connection

The credentials are usually in `.env` (gitignored) and the region usually is
not written down anywhere.

**Supabase pooler:** the host is `aws-1-<region>.pooler.supabase.com`, user
`postgres.<project-ref>`, port 5432, password `SUPABASE_DB_PASSWORD`. The region
is not in `config.toml` — probe for it:

```bash
export PGPASSWORD='...'
for r in eu-west-1 eu-central-1 eu-north-1 us-east-1; do
  echo -n "$r => "
  psql -h aws-1-$r.pooler.supabase.com -U postgres.$REF -d postgres -tAc "select 1" 2>&1 | head -1
done
```

A wrong region says `FATAL: (ENOTFOUND) tenant/user … not found`, which is
distinguishable from a wrong password. **Write the working one into project
memory** once you find it.

**Encoding:** set `PGCLIENTENCODING=UTF8`, or non-ASCII in a query throws
`invalid byte sequence for encoding "UTF8"`. When the shell mangles it anyway,
`chr(229)` / `chr(248)` for å / ø sidesteps the problem entirely.

---

## Applying for real

Migrations are usually **not** part of an automatic deploy even when code is.
If the new code reads a table or view the migration creates, the two have to
land together — committing first ships a broken screen.

Check the gap before you push:

```bash
npm run db:status      # or: supabase migration list
```

And after applying, verify at rung 4 as well: a view that exists in Postgres
still has to be exposed and permitted through the API.

```bash
curl -s -o /dev/null -w "%{http_code}\n" "$API/rest/v1/the_new_view?select=*&limit=1" -H "apikey: $KEY"
```

`404` means the schema cache has not reloaded or the grant is missing — a
distinction psql cannot show you.

---

## Views and row-level security

A view is read with its **owner's** rights unless you say otherwise, which
quietly hands out rows the caller cannot read:

```sql
alter view public.the_view set (security_invoker = on);
grant select on public.the_view to authenticated;
```

Verify it landed rather than assuming:

```sql
select relname, reloptions from pg_class where relname = 'the_view';
-- expect: {security_invoker=on}
```

---

## Destructive changes

Dropping a column, deleting rows, rewriting a field on a live client database
is the category that needs the user's explicit go-ahead, even when it is
obviously correct — and *especially* when it is obviously correct, because that
is when it is tempting to skip asking.

Bring them the finished rehearsal, not the plan: the counts, the backup path,
and the rows by name. It makes the answer a decision rather than a leap.
