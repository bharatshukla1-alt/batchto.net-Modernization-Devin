# CBACT04C — Business Rules (regenerated, Gate 1 loop-back G1-001)
| Rule ID | Pattern | Evidence (file:line) | Rule (target-neutral) |
| :- | :- | :- | :- |
| BR-CBACT04C-001 | PARAMETER | input/cbl/CBACT04C.cbl:180; input/jcl/INTCALC.jcl:22 | Business date comes from PARM (EXTERNAL-PARMS), e.g. `2022071800`. |
| BR-CBACT04C-002 | CONTROL_BREAK | input/cbl/CBACT04C.cbl:194-206 | When TRANCAT-ACCT-ID ≠ WS-LAST-ACCT-NUM: if not first record, update previous account (1050); then load account + xref for new account. |
| BR-CBACT04C-003 | GROUP_TOTAL_RESET | input/cbl/CBACT04C.cbl:200 | WS-TOTAL-INT := 0 at each account break. |
| BR-CBACT04C-004 | FALLBACK_LOOKUP | input/cbl/CBACT04C.cbl:415-443 | Rate key (ACCT-GROUP-ID, TYPE, CAT); if not found (status 23) retry with ACCT-GROUP-ID='DEFAULT'. |
| BR-CBACT04C-005 | GUARD | input/cbl/CBACT04C.cbl:214-217 | Interest and fees computed only when DIS-INT-RATE ≠ 0. |
| BR-CBACT04C-006 | CALCULATION | input/cbl/CBACT04C.cbl:462-464 | WS-MONTHLY-INT = (TRAN-CAT-BAL × DIS-INT-RATE) / 1200; COBOL truncation to target PIC (no ROUNDED). |
| BR-CBACT04C-007 | ACCUMULATE + TRANSACTION_ID_GENERATION | input/cbl/CBACT04C.cbl:465-512 | Add monthly interest to WS-TOTAL-INT; write one interest transaction per category to TRANSACT. |
| BR-CBACT04C-008 | ACCOUNT_UPDATE | input/cbl/CBACT04C.cbl:350-356 | ACCT-CURR-BAL += WS-TOTAL-INT; ACCT-CURR-CYC-CREDIT := 0; ACCT-CURR-CYC-DEBIT := 0; REWRITE account. |
| BR-CBACT04C-009 | EOF_NO_FLUSH | input/cbl/CBACT04C.cbl:188-215 | The last account is never updated: 1000-TCATBALF-GET-NEXT sets END-OF-FILE inside the outer IF, so the ELSE (1050-UPDATE-ACCOUNT, line 213-215) never runs and the loop ends. Its interest transactions are written but ACCT-CURR-BAL and cycle fields stay unchanged. Legacy quirk: replicate, raise to business (corrected 2026-12-07 after golden-fixture parity). |
| GAP-CBACT04C-001 | STUB | input/cbl/CBACT04C.cbl:518-520 | 1400-COMPUTE-FEES "To be implemented": no fee rule exists; do not invent one. |
