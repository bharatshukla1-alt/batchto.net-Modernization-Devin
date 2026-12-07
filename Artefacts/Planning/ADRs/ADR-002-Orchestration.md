# ADR-002: Job and step orchestration
Status: Proposed

## Context
3 jobs, 4 steps; order READACCT → READCARD → INTCALC is FRAMEWORK_DEFAULT (GAP-SCHED-001, waived).

## Decision
Generic Host console app runs one job per invocation (`--job <NAME>`); a coordinator runs steps in JCL order and stops on non-zero RC. Inter-job order is owned by the external scheduler (config `scheduler`); an optional Quartz chain reproduces the default order for test runs only.

## Consequences
When a scheduler export arrives, re-derive the chain; no code change except the chain config.
