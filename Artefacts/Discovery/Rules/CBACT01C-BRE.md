# CBACT01C — Business Rules (regenerated, Gate 1 loop-back G1-001)
| Rule ID | Pattern | Evidence (file:line) | Rule (target-neutral) |
| :- | :- | :- | :- |
| BR-CBACT01C-001 | SEQUENTIAL_SCAN | input/cbl/CBACT01C.cbl:147-166 | Read every account record until EOF (status 10). |
| BR-CBACT01C-002 | FIELD_MAPPING | input/cbl/CBACT01C.cbl:215-222 | Copy account fields to the fixed output record (open and expiry dates unchanged). |
| BR-CBACT01C-003 | DATE_REFORMAT | input/cbl/CBACT01C.cbl:223-233 | Reissue date converted by COBDATFT with type '2'/outtype '2' (see BR-COBDATFT-002). |
| BR-CBACT01C-004 | DEFAULT_VALUE | input/cbl/CBACT01C.cbl:236-238 | When ACCT-CURR-CYC-DEBIT is zero, OUT-ACCT-CURR-CYC-DEBIT := 2525.00 (hard-coded legacy default; confirm with business). |
| BR-CBACT01C-005 | MULTI_OUTPUT | input/cbl/CBACT01C.cbl:242-305 | Each account writes one fixed record, one array record and two variable-length records (VB types 1 and 2). |
| BR-CBACT01C-006 | ABEND | input/cbl/CBACT01C.cbl:245-246 | Output write status other than 00/10 displays the status and abends (CEE3ABD). |
| BR-CBACT01C-007 | LITERAL_VALUES | input/cbl/CBACT01C.cbl:253-261 | ARRYFILE: occurrence 1 = (ACCT-CURR-BAL, 1005.00), 2 = (ACCT-CURR-BAL, 1525.00), 3 = (-1025.00, -2500.00); occurrences 4-5 stay INITIALIZEd (CBACT01C.cbl:169). |
