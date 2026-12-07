# Discovery Review Gate Report (GATE 1)
Run: 2026-12-07, skill `batch-modernization-skills:discovery-review-gate`, against existing `Artefacts/Discovery/**` (commit c54cf66).

Gate Status: CONDITIONAL (loop-back 2: G1-001 fixed for all 3 programs, G1-002 fixed; G1-003 scheduler and G1-004 fee stub waived by user; added GAP-CBACT01C-DEBIT-DEFAULT 2525.00 and GAP-EXPECTED-OUTPUTS, waived)

| ID | Severity | Evidence | Required action | Owning skill |
| :- | :- | :- | :- | :- |
| G1-001 | HIGH | `Artefacts/Discovery/Rules/*-BRE.md` have no `BR-<PROGRAM>-NNN` ids; evidence cites paragraphs, not lines (e.g. `input/cbl/CBACT04C.cbl:462-464` COMPUTE WS-MONTHLY-INT uncited by line) | Regenerate BRE with ids + file:line | batch-legacy-discovery Part 3 |
| G1-002 | HIGH | `input/asm/COBDATFT.asm` called from `input/cbl/CBACT01C.cbl:231`; no facts/BRE for the assembler date-format logic | Add assembler facts/BRE | batch-legacy-discovery (no part covers asm) |
| G1-003 | HIGH | `Batch-Schedule-Graph.json` edges READACCT→READCARD→INTCALC have no scheduler/JCL evidence or provenance; no `input/ca7/` | Mark edges `FRAMEWORK_DEFAULT` + GAP, ask user for scheduler export | batch-legacy-discovery Part 4 |
| G1-004 | MEDIUM | `input/cbl/CBACT04C.cbl:518-520` 1400-COMPUTE-FEES is a stub ("To be implemented") | Record as GAP (no fee rule) | batch-legacy-discovery Part 3 |
| G1-005 | LOW | 21 of 28 copybooks unreferenced by batch programs (CICS copybooks e.g. COMEN02Y, COADM02Y) | Classify out-of-scope | discovery-review-gate |
| G1-006 | LOW | IEFBR14 (READACCT PREDEL) is a system utility, not a missing program | Utility catalogue | discovery-review-gate |
| G1-007 | LOW | CEE3ABD (LE abend) called by all 3 programs; no target mapping | Map to exception/exit code | batch-target-planning |

Coverage: 3/3 JCL → Jcl-Facts; 3/3 programs → Program-Facts + BRE; 0 missing copybooks.
