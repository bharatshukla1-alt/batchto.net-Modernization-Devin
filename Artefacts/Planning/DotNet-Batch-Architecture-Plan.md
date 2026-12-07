# DotNet Batch Architecture Plan
Inputs: `Artefacts/Planning/{READACCT,READCARD,INTCALC}-IR.json`, ADR-001..005, `Artefacts/Discovery/Utility-Mapping.md`. Names from `config/modernization.json` (`<APP>` = CardDemo, `net8.0`).

## Solution layout
| Project | Contents |
| :- | :- |
| `<APP>.Domain` | records for CVACT01Y, CVACT02Y, CVACT03Y, CVTRA01Y, CVTRA02Y, CVTRA05Y, CODATECN + READACCT output layouts |
| `<APP>.Data` | EBCDIC zoned/COMP-3 codecs (spans), FB/VB record readers/writers, keyed stores (ADR-001) |
| `<APP>.Batch` | one step class per program: Cbact01cStep, Cbact02cStep, Cbact04cStep; CobDatFt; AbendException |
| `<APP>.Orchestration` | job definitions READACCT, READCARD, INTCALC; step coordinator; checkpoint store (ADR-002/004) |
| `<APP>.Host` | `--job`, `--parm`, `--restart-from-step`; exit code = RC or abend code |
| tests | xUnit: `<APP>.UnitTests`, `<APP>.ContractTests`, `<APP>.Reconciliation` (reads `legacy_expected_outputs`) |

## READACCT
| Step | Lowering | Rules |
| :- | :- | :- |
| PREDEL | delete 3 outputs (UTIL-001) | — |
| STEP05 | scan ACCTFILE in key order; per record write OUTFILE (FB 107, cyc-debit COMP-3), ARRYFILE (FB 110), VBRCFILE (VB: 12 + 39 bytes, RDW) | BR-CBACT01C-001..007, BR-COBDATFT-001..003 |

## READCARD
| STEP05 | scan CARDFILE in key order; log each 150-byte record image | BR-CBACT02C-001..002 |
| :- | :- | :- |

## INTCALC
| Step | Lowering | Rules |
| :- | :- | :- |
| STEP15 | scan TCATBALF in key order; control break on TRANCAT-ACCT-ID; DISCGRP lookup with DEFAULT fallback; interest = bal × rate / 1200 truncated to S9(09)V99; write TRAN-RECORD (350 bytes) to new GDG generation; rewrite account (bal += total, cyc credit/debit := 0); chunk commit at account breaks | BR-CBACT04C-001..009 |

## Test and reconciliation plan
- Unit tests per BR row (each test carries the BR id).
- Contract tests: zero rate skip, DEFAULT group fallback, negative balance, overflow, EOF flush.
- Reconciliation compares against files under `input/expected/<WORKLOAD>/`; absent today → BLOCKED (GAP-EXPECTED-OUTPUTS). TRAN-ORIG-TS/TRAN-PROC-TS excluded (GAP-INTCALC-TS).

## GAP register
| ID | Severity | Status |
| :- | :- | :- |
| GAP-SCHED-001 | HIGH | Waived (Gate 1) |
| GAP-EXPECTED-OUTPUTS | HIGH | Waived (Gate 1); reconciliation BLOCKED |
| GAP-CBACT04C-001 fee stub | MEDIUM | Waived; no fee code |
| GAP-CBACT01C-DEBIT-DEFAULT 2525.00 | MEDIUM | Waived; replicate |
| GAP-CBACT01C-ARRAY-LITERALS | MEDIUM | Open; replicate |
| GAP-COCDATFT | MEDIUM | Waived |
| GAP-CBACT02C-CVV | MEDIUM | Decided W-007: mask CVV in log |
| GAP-INTCALC-TS | MEDIUM | Open; clock injected |
| GAP-COLLATION | LOW | Open; verify key order on load |
