# Scope Gate Report (Phase 0b)
Source: `Artefacts/Discovery/Inventory.md` (48 files under `input/`).

Gate Status: CONDITIONAL

| ID | Severity | Finding | Decision |
| :- | :- | :- | :- |
| S-001 | INFO | 3 JCL, 3 batch COBOL, 28 copybooks, 2 assembler, 12 data files; no CICS/BMS/DB2/IMS | Run `batchto-net-modernization` only |
| S-002 | HIGH | GAP-INV-SCHED: no scheduler export | Waived by user 2026-12-07; job order stays FRAMEWORK_DEFAULT |
| S-003 | MEDIUM | GAP-INV-CALL-CEE3ABD runtime call | Map via utility-mapping (abend → non-zero exit) |
| S-004 | LOW | MVSWAIT.asm not called; 21 copybooks unreferenced | Out of scope |

Scope: workloads INTCALC, READACCT, READCARD; programs CBACT01C, CBACT02C, CBACT04C, COBDATFT.
