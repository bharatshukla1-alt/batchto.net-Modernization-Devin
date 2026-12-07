# ADR-003: Numeric fidelity
Status: Proposed

## Context
PIC S9(10)V99, S9(09)V99, S9(04)V99, COMP-3 fields; COMPUTE without ROUNDED (CBACT04C.cbl:464-465).

## Decision
All amounts are `decimal`. COBOL truncation is reproduced by truncating to the receiving PIC scale (toward zero) and checking integer-digit overflow. Zoned and COMP-3 codecs use `ReadOnlySpan<byte>`; code page from config `encoding.code_page` (IBM037).

## Consequences
float/double are forbidden (audit check).
