# Source Inventory

Source root: `input` — 48 files

| Kind | Count |
|---|---|
| assembler | 2 |
| cobol | 3 |
| copybook | 28 |
| data-binary | 1 |
| data-ebcdic | 11 |
| jcl | 3 |

COBOL features: {'batch': 3}
Pipelines to run: ['batchto-net-modernization']
Unsupported domains: none
Utilities: ['IEFBR14']
Runtime calls: ['CEE3ABD']
Assembler called: ['COBDATFT']; uncalled: ['MVSWAIT']
Unreferenced copybooks (21): ['COADM02Y', 'COCOM01Y', 'COMEN02Y', 'COSTM01', 'COTTL01Y', 'CSDAT01Y', 'CSLKPCDY', 'CSMSG01Y', 'CSMSG02Y', 'CSSETATY', 'CSSTRPFY', 'CSUSR01Y', 'CSUTLDPY', 'CSUTLDWY', 'CUSTREC', 'CVCRD01Y', 'CVCUS01Y', 'CVTRA03Y', 'CVTRA04Y', 'CVTRA06Y', 'CVTRA07Y']

## Gaps

| ID | Severity | Text |
|---|---|---|
| GAP-INV-CALL-CEE3ABD | MEDIUM | CALL 'CEE3ABD' has no source (runtime/system API: map in utility-mapping) |
| GAP-INV-SCHED | HIGH | JCL present but no scheduler export: job order cannot be proven |
