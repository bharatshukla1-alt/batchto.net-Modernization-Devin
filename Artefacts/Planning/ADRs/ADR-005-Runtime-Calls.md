# ADR-005: Runtime calls and assembler
Status: Proposed

## Context
CEE3ABD (UTIL-002), COBDATFT assembler (BR-COBDATFT-001..003), FUNCTION CURRENT-DATE (UTIL-004).

## Decision
CEE3ABD → AbendException with exit code. COBDATFT is reimplemented as a pure date-format function covering only input/output types used by callers (type '2' → '2', CBACT01C.cbl:223-225) plus the INVALID INPUT branch. Clock is injected.

## Consequences
COCDATFT copybook missing (GAP-COCDATFT, waived): only the behaviour visible in COBDATFT.asm is reproduced.
