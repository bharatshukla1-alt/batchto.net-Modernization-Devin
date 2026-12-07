# COBDATFT — Assembler routine facts (Gate 1 loop-back G1-002)
Source: input/asm/COBDATFT.asm (HLASM CSECT, standard linkage). Caller: input/cbl/CBACT01C.cbl:231 `CALL 'COBDATFT' USING CODATECN-REC` (layout input/cpy/CODATECN.cpy; asm uses COPY COCDATFT at input/asm/COBDATFT.asm:66 — copybook not in input/ → GAP-ASM-001).
| Rule ID | Evidence | Rule |
| :- | :- | :- |
| BR-COBDATFT-001 | input/asm/COBDATFT.asm:30-45 | Type 1: input YYYYMMDD → output YYYY-MM-DD; error if input already has '-' at pos 5 or output type is 2. |
| BR-COBDATFT-002 | input/asm/COBDATFT.asm:32-54 | Type 2: input YYYY-MM-DD → output YYYYMMDD; error if output type is 1. |
| BR-COBDATFT-003 | input/asm/COBDATFT.asm:55-61 | Any other type → COERMSG='INVALID INPUT'; RC always 0 (SR R15,R15). |
MVSWAIT.asm: not called by any in-scope program (no CALL 'MVSWAIT' in input/cbl) → out of scope.
