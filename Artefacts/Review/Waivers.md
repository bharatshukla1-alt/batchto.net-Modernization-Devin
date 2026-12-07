# Waivers
| Waiver | Gap | Granted by | Date | Scope |
| :- | :- | :- | :- | :- |
| W-001 | GAP-SCHED-001 / G1-003 / S-002 | bharat.shukla1 | 2026-12-07 | Job order READACCT → READCARD → INTCALC used as FRAMEWORK_DEFAULT |
| W-002 | GAP-EXPECTED-OUTPUTS | bharat.shukla1 | 2026-12-07 | Build may proceed; reconciliation stays BLOCKED until outputs are supplied |
| W-003 | GAP-CBACT04C-001 / G1-004 | bharat.shukla1 | 2026-12-07 | No fee logic generated |
| W-004 | GAP-CBACT01C-DEBIT-DEFAULT | bharat.shukla1 | 2026-12-07 | 2525.00 default replicated as-is |
| W-005 | GAP-COCDATFT | bharat.shukla1 | 2026-12-07 | COBDATFT behaviour from .asm only |
| W-006 | SR-001 | bharat.shukla1 | 2026-12-07 | Solution regenerated in step 5 |
| W-007 | SR-002 GAP-CBACT02C-CVV | bharat.shukla1 | 2026-12-07 | Mask CARD-CVV-CD as *** in READCARD log output (intentional deviation from legacy SYSOUT) |
| W-008 | G2-001 / G2-002 | bharat.shukla1 (approved Gate 2 without choosing) | 2026-12-07 | Keep file-backed EBCDIC KSDS stores and in-process coordinator for this release; SQL store + scheduler deferred |
| W-009 | G3-001 GAP-EXPECTED-OUTPUTS | bharat.shukla1 | 2026-12-07 | Final acceptance without legacy-output parity proof; reconciliation stays BLOCKED and must be rerun when input/expected is supplied |
| W-010 | BR-CBACT04C-009 PAR-001 | bharat.shukla1 (proceeded without choosing; parity default) | 2026-12-07 | Replicate CBACT04C quirk: last TCATBALF account is never rewritten; business to confirm or request a fix as a change |
