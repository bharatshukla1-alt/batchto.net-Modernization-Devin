# ADR-004: Checkpoint and restart
Status: Proposed

## Context
CBACT04C updates ACCTFILE in place per account (CBACT04C.cbl:350-356) and writes a GDG (+1).

## Decision
Chunked step runner commits every N accounts (config, default 1000) together with a BATCH_STEP_CHECKPOINT row (last TRANCAT key + WS-TRANID-SUFFIX). Restart resumes after the last committed account; the GDG generation is written to a temp file and renamed on step success. READACCT/READCARD are read-only scans: restart = rerun the step (outputs pre-deleted per UTIL-001).

## Consequences
A control break must never split across a chunk boundary: commit only at account breaks.
