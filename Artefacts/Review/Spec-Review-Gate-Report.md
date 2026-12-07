# Spec Review Gate Report (Step 3b)
Run: 2026-12-07, `target-review-gate` Part A, on `Artefacts/Planning/` (3 IRs, ADR-001..005, DotNet-Batch-Architecture-Plan.md).
Deterministic checks: `contracts batch 3` PASS; `evidence` PASS (22 rule rows); 21/21 BR ids mapped to an IR step; gate 1 CONDITIONAL approved.

Gate Status: CONDITIONAL

| ID | Severity | Evidence | Required action | Owning skill |
| :- | :- | :- | :- | :- |
| SR-001 | HIGH | dotnet/src has only IntCalcStep; no READACCT/READCARD steps, no COBDATFT, no VB writer; old INTCALC IR was a PySpark design (replaced) | Regenerate the solution from the new plan in step 5 | batch-target-build |
| SR-002 | MEDIUM | GAP-CBACT02C-CVV: input/cbl/CBACT02C.cbl:78 logs full card record incl. CVV | User decides: replicate (parity) or mask (PCI) | user |
| SR-003 | MEDIUM | GAP-CBACT01C-ARRAY-LITERALS: input/cbl/CBACT01C.cbl:253-261 | Replicate literals; confirm with business | batch-target-build |
| SR-004 | MEDIUM | GAP-INTCALC-TS: input/cbl/CBACT04C.cbl:613-614 | Inject clock; exclude TS fields from reconciliation | batch-target-build / batch-validation-reconciliation |
| SR-005 | LOW | GAP-COLLATION: ADR-001 | Verify key order when loading EBCDIC data | batch-schema-store-provisioning |
| SR-006 | INFO | ADR-001 alternate key XREF-ACCT-ID (input/cbl/CBACT04C.cbl:38) | Covered: non-unique index | — |
| SR-007 | INFO | ADR-003 truncation; ADR-004 commit at account breaks with BATCH_STEP_CHECKPOINT | Covered | — |

HIGH/BLOCKER waivers needed for CONDITIONAL approval: SR-001 (it is resolved by step 5 itself).
Prior waivers: `Artefacts/Review/Waivers.md` W-001..W-005.
