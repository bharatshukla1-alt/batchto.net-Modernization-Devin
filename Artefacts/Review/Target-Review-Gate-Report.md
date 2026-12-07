# Target Review Gate Report (Gate 2, step 6)
Run: 2026-12-07, `target-review-gate` Part B on `dotnet/` (solution regenerated in step 5 for READACCT, READCARD, INTCALC).

Deterministic checks:
| Check | Result |
| :- | :- |
| `mm_check.py sdk` | PASS (net8.0, SDK 8) |
| `dotnet build CardDemo.Modernized.sln --warnaserror` | PASS, 0 warnings, 0 errors |
| `dotnet test` | 31 passed, 0 failed (21 unit, 6 contract on real `input/data` unloads, 4 reconciler) |
| `[Trace]` coverage, public types in `dotnet/src` | 51/51 |
| `float`/`double` in `dotnet/src` | none |
| `mm_check.py sensitive` (rule 11) | PASS; READCARD log masks card number (last 4 kept) and CVV (W-007) |
| `mm_check.py secrets dotnet config` | PASS |
| Restart test: INTCALC crash after 27 SYSOUT lines, rerun | outputs byte-identical to uninterrupted run; no extra GDG generation |
| `mm_check.py tests` | FAIL by design: no legacy expected outputs (W-002), reconciliation BLOCKED |

IR alignment: every BR in the 3 IRs maps to a traced member (BR-CBACT01C-001..007, BR-CBACT02C-001..002, BR-CBACT04C-001..009, BR-COBDATFT-001..003, GAP-CBACT04C-001 as an empty `ComputeFees`).

Gate Status: CONDITIONAL

| ID | Severity | Evidence | Required action | Owning skill |
| :- | :- | :- | :- | :- |
| G2-001 | MEDIUM | ADR-001 says relational store; build uses file-backed `EbcdicKeyedStore` (EBCDIC key order) and `JsonFileCheckpointStore`; migrations 001/002 exist but no SQL `IKeyedStore`. `config/modernization.json` database is still `SqlServer\|PostgreSql\|Sqlite` | User picks database; then add SQL stores, or accept file stores for this release | batch-schema-store-provisioning |
| G2-002 | MEDIUM | `config` scheduler is unresolved; `BatchJobCoordinator` runs READACCT→READCARD→INTCALC in-process (W-001 order) | User picks Quartz, Hangfire or external scheduler | batch-target-build |
| G2-003 | LOW | New GAP-CBACT01C-DEBIT-CARRY: `input/cbl/CBACT01C.cbl:236-238` only moves the debit when zero; OUT-ACCT-REC is never initialised, so other records carry the previous value. Replicated as-is (initial value 0) | Confirm with legacy PSCOMP output | batch-validation-reconciliation |
| G2-004 | LOW | GAP-AIX-DUP-ORDER (first XREF per account in base-key order) and GAP-COCDATFT (COBDATFT output tail assumed spaces) | Confirm with legacy SYSTRAN/PSCOMP output | batch-validation-reconciliation |
| G2-005 | INFO | VBPS written with 4-byte RDW per record | Legacy VB expected output must be downloaded with RDW | user |
| G2-006 | INFO | `Artefacts/Reports/Reconciliation-Report.md` = BLOCKED (no files in `input/expected`); old INTCALC report with hard-coded PASS removed | Supply legacy outputs (W-002) | user |

No BLOCKER/HIGH findings; no waiver needed for CONDITIONAL approval.
