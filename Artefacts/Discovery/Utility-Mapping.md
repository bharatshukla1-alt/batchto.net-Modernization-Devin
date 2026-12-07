# Utility and Runtime Mapping
| ID | Utility/call | Evidence | Parameters | .NET mapping | Notes |
| :- | :- | :- | :- | :- | :- |
| UTIL-001 | IEFBR14 | input/jcl/READACCT.jcl:22-28 | DD01-DD03 DISP=(MOD,DELETE,DELETE) | `File.Delete` of the 3 READACCT outputs before STEP05 | — |
| UTIL-002 | CEE3ABD | input/cbl/CBACT01C.cbl:406-410; input/cbl/CBACT02C.cbl:154-158; input/cbl/CBACT04C.cbl:628-632 | ABCODE 999, TIMING 0 | throw `AbendException(999)`; host exit code 999 | TIMING 0 = immediate |
| UTIL-003 | DISPLAY | input/cbl/CBACT02C.cbl:78 | record images | `ILogger.LogInformation` with the same text | SYSOUT parity is text-level |
| UTIL-004 | FUNCTION CURRENT-DATE | input/cbl/CBACT04C.cbl:613-614 | — | injected `TimeProvider` | GAP-INTCALC-TS |
