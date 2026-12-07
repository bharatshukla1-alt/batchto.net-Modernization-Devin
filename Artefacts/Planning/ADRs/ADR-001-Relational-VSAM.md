# ADR-001: VSAM KSDS → relational keyed store
Status: Proposed

## Context
KSDS resources ACCTFILE, CARDFILE, TCATBALF, XREFFILE (+AIX on XREF-ACCT-ID), DISCGRP (see *-IR.json resources kind=KEYED).

## Decision
Each KSDS becomes a table keyed by its RECORD KEY; alternate key → unique/non-unique index. Provider from config `database` (SqlServer|PostgreSql|Sqlite; Sqlite for tests). Sequential-access reads use ORDER BY primary key to keep KSDS key order.

## Consequences
Key order must match EBCDIC collation for X() keys: GAP-COLLATION (all current keys are digits or uppercase/digit X fields; verify on load).
