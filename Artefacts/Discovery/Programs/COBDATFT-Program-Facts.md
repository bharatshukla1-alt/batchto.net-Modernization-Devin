# COBDATFT — Assembler routine facts (Gate 1 loop-back G1-002)
Source: input/asm/COBDATFT.asm (HLASM CSECT, standard linkage). Caller: input/cbl/CBACT01C.cbl:231 `CALL 'COBDATFT' USING CODATECN-REC` (layout input/cpy/CODATECN.cpy; asm uses COPY COCDATFT — copybook not in input/ → GAP-ASM-001).
| Rule ID | Evidence | Rule |
| :- | :- | :- |
| BR-COBDATFT-001 | COBDATFT.asm CLI COINTYPE,C'1' / VALIDIN1 | Type 1: input YYYYMMDD → output YYYY-MM-DD; error if input already has '-' at pos 5 or output type is 2. |
| BR-COBDATFT-002 | COBDATFT.asm VALIDIN2 | Type 2: input YYYY-MM-DD → output YYYYMMDD; error if output type is 1. |
| BR-COBDATFT-003 | COBDATFT.asm GOTOERR | Any other type → COERMSG='INVALID INPUT'; RC always 0 (SR R15,R15). |
MVSWAIT.asm: not called by any in-scope program (no CALL 'MVSWAIT' in input/cbl) → out of scope.
