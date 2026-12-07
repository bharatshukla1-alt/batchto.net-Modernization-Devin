# Quality & Security Audit Report (Gate 3, step 8)
Run: 2026-12-07, `batch-quality-security-audit` on `dotnet/src` and `dotnet/tests` (commit after Gate 2, waivers W-001..W-008).

| Check | Result |
| :- | :- |
| Build `--warnaserror` | PASS, 0 warnings |
| Tests executed | 31 passed, 0 failed |
| `[Trace]` on public types | 51/51 |
| Financial types | `decimal` only; no `float`/`double` in `dotnet/src` |
| Codecs | `Span<byte>`/`ReadOnlySpan<byte>`; one `byte[]` copy per record in `FixedRecordReader` |
| Sensitive data (rule 11, `mm_check.py sensitive`) | PASS: card number masked to last 4, CVV `***` in READCARD SYSOUT (W-007) |
| Secrets (`mm_check.py secrets dotnet config`) | PASS |
| Vulnerable NuGet packages (`dotnet list package --vulnerable`) | none |
| Restart | INTCALC crash/rerun byte-identical (contract test) |
| `mm_check.py tests` | FAIL: 0 z/OS expected-output files under `input/expected` |
| Golden-fixture parity (GnuCOBOL run of the same COBOL, 9 cases) | All datasets match field by field; INTCALC SYSOUT matches; 2 defects found and fixed (PAR-001, PAR-002); see `Artefacts/Reports/Golden-Fixture-Parity-Report.md` |

Gate Status: CONDITIONAL

| ID | Severity | Evidence | Required action | Owning skill |
| :- | :- | :- | :- | :- |
| G3-001 | BLOCKER (waived W-009; reduced by off-host golden parity) | `Artefacts/Reports/Reconciliation-Report.md` = BLOCKED; `input/expected` empty (GAP-EXPECTED-OUTPUTS, W-002) | Supply legacy PSCOMP, ARRYPS, VBPS (with RDW), updated ACCTDATA and SYSTRAN(+1) from a mainframe run of the same input data, then rerun `CardDemo.Host reconcile`; or waive and accept without parity proof | user / batch-validation-reconciliation |
| G3-002 | LOW | `CardDemo.Host` takes `--data`/`--out` paths unchecked and deletes the 3 READACCT outputs under `--out` before writing | Run under a service account limited to the batch folders | ops |
| G3-003 | LOW | Unconfirmed legacy behaviour replicated: GAP-CBACT01C-DEBIT-CARRY, GAP-AIX-DUP-ORDER, GAP-COCDATFT | Closed by G3-001 reconciliation | batch-validation-reconciliation |
| G3-004 | INFO | Deferred by W-008: SQL `IKeyedStore` and Quartz/Hangfire scheduler | Next release | batch-schema-store-provisioning / batch-target-build |
