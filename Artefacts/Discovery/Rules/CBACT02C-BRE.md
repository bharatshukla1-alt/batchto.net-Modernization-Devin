# CBACT02C — Business Rules (regenerated, Gate 1 loop-back G1-001)
| Rule ID | Pattern | Evidence (file:line) | Rule (target-neutral) |
| :- | :- | :- | :- |
| BR-CBACT02C-001 | SEQUENTIAL_SCAN | input/cbl/CBACT02C.cbl:74-115 | Read every card record until EOF and DISPLAY it; no data is changed. |
| BR-CBACT02C-002 | ABEND | input/cbl/CBACT02C.cbl:154-158 | Any I/O status other than 00/10 abends via CEE3ABD. |
