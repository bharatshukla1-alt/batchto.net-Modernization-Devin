# Golden-Fixture Parity Report (off-host legacy run)
Run: 2026-12-07.

Legacy side: golden outputs in `TCS-Devin-Sandbox/ts-cobol-carddemo` @ `282e30c` (`fixtures/interest`, `fixtures/read-masters`), recorded by running the same CBACT01C/CBACT02C/CBACT04C source (identical to `input/cbl`) under GnuCOBOL 3 `-std=ibm -fsign=EBCDIC`, clock `2022-07-05 10:00:00.00`. Not a z/OS run; COBDATFT in that estate is a stand-in, not the HLASM module.
Overall datasets: PASS (9 cases; SYSOUT differences PAR-003..005 explained below)

Candidate: `CardDemo.Host` via `tools/legacy-fixture-parity/carddemo_candidate.py` (ASCII fixture text <-> IBM037 at the boundary, COMP-3 bytes untouched); comparator: the estate's copybook-driven `tools/parity/compare.py` (field level, COMP-3/zoned/EBCDIC decoded), scoped to READACCT.STEP05, READCARD.STEP05, INTCALC.STEP15.

| Case | Datasets | Records | Fields | SYSOUT | Result |
| :- | :- | -: | -: | :- | :- |
| interest/i01..i07 (7 cases) | ACCTDATA KSDS, SYSTRAN(+1) | 21 | 263 | match | **PASS** |
| read-masters/r01-populated | PSCOMP, ARRYPS, VBPS | 8 | 46 | 2 differences (below) | datasets PASS |
| read-masters/r02-empty | PSCOMP, ARRYPS, VBPS | 0 | 0 | 1 difference (below) | datasets PASS |

## Defects found and fixed in this run
| ID | Evidence | Fix |
| :- | :- | :- |
| PAR-001 | All 7 interest cases: last account's ACCT-CURR-BAL / cycle fields differed. CBACT04C.cbl:188-215 sets END-OF-FILE inside the outer IF, so the ELSE (1050-UPDATE-ACCOUNT) never runs. Discovery rule BR-CBACT04C-009 had said the opposite and Gate 1 accepted it. | BR-CBACT04C-009 corrected; `IntCalcStep` no longer rewrites the last account; contract test updated. Business should confirm the quirk is intended. |
| PAR-002 | i04: missing SYSOUT `DISCLOSURE GROUP RECORD MISSING` / `TRY WITH DEFAULT GROUP CODE` (CBACT04C.cbl:418-419) | `GetInterestRate` now displays both lines before the DEFAULT lookup. |

## Remaining differences (not defects)
| ID | Where | Reason |
| :- | :- | :- |
| PAR-003 | SYSOUT READACCT.STEP05: signed zoned fields show `00000005000{` vs `000000050000+` | GnuCOBOL DISPLAY edits signed zoned items with a separate sign; the .NET output prints the stored overpunch bytes as Enterprise COBOL on z/OS does (inference; confirm with a z/OS SYSOUT). |
| PAR-004 | SYSOUT READACCT.STEP05: 3 `libcob: warning: implicit CLOSE` lines + blank line | GnuCOBOL runtime messages (CBACT01C never closes OUTFILE/ARRYFILE/VBRCFILE); not program output on z/OS. |
| PAR-005 | SYSOUT READCARD.STEP05: card number and CVV masked | Intentional, W-007 / guardrail rule 11. |

## Still open
- z/OS-produced outputs (`input/expected`) for exact SYSOUT and COBDATFT (HLASM) confirmation; the reissue-date field matched the GnuCOBOL stand-in.
- Reproduce: from `ts-cobol-carddemo` root, `CANDIDATE="python3 <repo>/tools/legacy-fixture-parity/carddemo_candidate.py" python3 tools/parity/run_candidate.py --chain interest --steps INTCALC.STEP15` (and `--chain read-masters --steps READACCT.STEP05 READCARD.STEP05`).

## Raw comparator output

### interest / i01-baseline — java (INTCALC.STEP15): **PASS**

Checked 2 datasets, 4 records, 50 decoded fields, 1 SYSOUT files, 0 table snapshots, return codes.


### interest / i02-tie-half-cent — java (INTCALC.STEP15): **PASS**

Checked 2 datasets, 4 records, 50 decoded fields, 1 SYSOUT files, 0 table snapshots, return codes.


### interest / i03-zero-rate-skipped — java (INTCALC.STEP15): **PASS**

Checked 2 datasets, 2 records, 25 decoded fields, 1 SYSOUT files, 0 table snapshots, return codes.


### interest / i04-default-group-fallback — java (INTCALC.STEP15): **PASS**

Checked 2 datasets, 2 records, 25 decoded fields, 1 SYSOUT files, 0 table snapshots, return codes.


### interest / i05-multi-category — java (INTCALC.STEP15): **PASS**

Checked 2 datasets, 3 records, 38 decoded fields, 1 SYSOUT files, 0 table snapshots, return codes.


### interest / i06-negative-balance — java (INTCALC.STEP15): **PASS**

Checked 2 datasets, 2 records, 25 decoded fields, 1 SYSOUT files, 0 table snapshots, return codes.


### interest / i07-nontie-rounding — java (INTCALC.STEP15): **PASS**

Checked 2 datasets, 4 records, 50 decoded fields, 1 SYSOUT files, 0 table snapshots, return codes.


### read-masters / r01-populated — java (READACCT.STEP05, READCARD.STEP05): **FAIL (2 differences)**

Checked 3 datasets, 8 records, 46 decoded fields, 2 SYSOUT files, 0 table snapshots, return codes.

| Where | Field | Expected (legacy) | Actual (candidate) |
|---|---|---|---|
| SYSOUT READACCT.STEP05 | `(text)` |  | @@ -4,3 +4,3 @@<br>-ACCT-CURR-BAL           :000000050000+<br>-ACCT-CREDIT-LIMIT       :000000500000+<br>-ACCT-CASH-CREDIT-LIMIT  :000000250000+<br>+ACCT-CURR-BAL           :00000005000{<br>+ACCT-CREDIT-LIMIT       :00000050000{<br>+ACCT-CASH-CREDIT-LIMIT  :00000025000{<br>@@ -10,2 +10,2 @@<br>-ACCT-CURR-CYC-CREDIT    :000000000000+<br>-ACCT-CURR-CYC-DEBIT     :000000000000+<br>+ACCT-CURR-CYC-CREDIT    :00000000000{<br>+ACCT-CURR-CYC-DEBIT     :00000000000{<br>@@ -19,3 +19,3 @@<br>-ACCT-CURR-BAL           :000000120050+<br>-ACCT-CREDIT-LIMIT       :000000300000+<br>-ACCT-CASH-CREDIT-LIMIT  :000000150000+<br>+ACCT-CURR-BAL           :00000012005{<br>+ACCT-CREDIT-LIMIT       :00000030000{<br>+ACCT-CASH-CREDIT-LIMIT  :00000015000{<br>@@ -25,2 +25,2 @@<br>-ACCT-CURR-CYC-CREDIT    :000000000000+<br>-ACCT-CURR-CYC-DEBIT     :000000000000+<br>+ACCT-CURR-CYC-CREDIT    :00000000000{<br>+ACCT-CURR-CYC-DEBIT     :00000000000{<br>@@ -33,4 +32,0 @@<br>-<br>-libcob: warning: implicit CLOSE of VBRC-FILE ('VBRCFILE')<br>-libcob: warning: implicit CLOSE of ARRY-FILE ('ARRYFILE')<br>-libcob: warning: implicit CLOSE of OUT-FILE ('OUTFILE') |
| SYSOUT READCARD.STEP05 | `(text)` |  | @@ -2,2 +2,2 @@<br>-400000000000100100000001001000TEST CUSTOMER 1001                                2026-12-31Y                                                           <br>-400000000000100200000001002000TEST CUSTOMER 1002                                2026-12-31Y                                                           <br>+************100100000001001***TEST CUSTOMER 1001                                2026-12-31Y                                                           <br>+************100200000001002***TEST CUSTOMER 1002                                2026-12-31Y                                                            |

Fields differing: `(text)`

### read-masters / r02-empty — java (READACCT.STEP05, READCARD.STEP05): **FAIL (1 difference)**

Checked 3 datasets, 0 records, 0 decoded fields, 2 SYSOUT files, 0 table snapshots, return codes.

| Where | Field | Expected (legacy) | Actual (candidate) |
|---|---|---|---|
| SYSOUT READACCT.STEP05 | `(text)` |  | @@ -3,4 +2,0 @@<br>-<br>-libcob: warning: implicit CLOSE of VBRC-FILE ('VBRCFILE')<br>-libcob: warning: implicit CLOSE of ARRY-FILE ('ARRYFILE')<br>-libcob: warning: implicit CLOSE of OUT-FILE ('OUTFILE') |

Fields differing: `(text)`

