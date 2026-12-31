# Smoke QA (GET + POST, all 4 roles)

These scripts exercise every public GET route and every POST action as **Guest**, **Patient**, **Doctor**, and **Admin**.

> Always run against a **copy** of `careconnect.db`, never the live demo database.

## Run

```powershell
# 1. Copy the clean DB to an isolated test file
Copy-Item careconnect.db qa.db -Force
Remove-Item qa.db-wal, qa.db-shm -ErrorAction SilentlyContinue

# 2. Start the app on a separate port with the test DB
$env:DB_PATH = (Resolve-Path qa.db).Path
$env:DP_KEYS_PATH = (Join-Path (Get-Location) "qa_keys")
dotnet run --no-launch-profile --urls "http://127.0.0.1:5081"

# 3. In another terminal, run the smoke tests
python qa/qa_get.py
python qa/qa_post.py
python qa/qa_national.py
```

Optional overrides:

- `QA_BASE` — app URL (default `http://127.0.0.1:5081`)
- `QA_DB` — isolated SQLite DB used by `qa_post.py` to look up created IDs (default `qa/qa.db`)

`qa_post.py` prints `TOTAL BAD: 0` and exits with code `0` when all flows succeed. It uses the seeded demo accounts from `Data/DbSeeder.cs` and creates temporary records in the isolated DB; it does not modify `careconnect.db`.

`qa_national.py` covers the national identity & chronic refill module end-to-end: eligibility → OTP (wrong + correct) → doctor approval → pharmacy + shipment → delivery OTP + signature → duplicate block → 4 fraud-guard codes → capacity-aware slot booking → guardian/medical history → lookup/receipt → oversight/audit CSV/hash chain → Groq chat. It prints `ALL NATIONAL MODULE QA PASSED` on success.
