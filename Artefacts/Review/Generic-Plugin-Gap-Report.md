# Dry run of the batch modernization skills on `batchto.net-Modernization-Devin`, and the changes needed for a generic mainframe-to-.NET plugin

Input: 3 JCL jobs, 3 COBOL programs, 28 copybooks, 2 assembler routines, 12 EBCDIC input datasets. There is no `proc/` folder, no scheduler export and no legacy output data.
Work branch: `devin/1796611392-skill-dry-run`. It is local only and has not been pushed.

## 1. What happened at each step

| Step | Skill | Result | Why |
|---|---|---|---|
| 1 | batch-legacy-discovery | PARTIAL | The rules files had no `BR-` IDs or line citations. No part of the skill covers assembler. The job order has no evidence behind it. Fixed by a loop-back for CBACT04C and COBDATFT. |
| 2 | discovery-review-gate (Gate 1) | REJECTED, then CONDITIONAL | The old report had no `Gate Status:` line. GAP-SCHED-001 (job order) needs either a scheduler export or a waiver from you. |
| 3 | batch-target-planning | NOT COMPLETE | Only INTCALC has an IR file. There are no ADRs and no plan. |
| 3b | Spec Review | NEVER RAN | There was no plan to review. |
| 4 | schema-store-provisioning | HARD-CODED | The CardDemo table and key names are written into the skill. |
| 5 | batch-target-build | FAILED | Every project targeted `net9.0`, but the SDK on this machine is 8.0.428. After retargeting to `net8.0` the build has 0 errors. Only INTCALC was built. |
| 6 | Gate 2 | PASSES WITHOUT TESTING ANYTHING | The test projects are console apps, so `dotnet test` runs 0 tests. |
| 7 | validation-reconciliation | FAKE PASS | `Reconciliation/Program.cs` compares hard-coded constants (`legacyRowCount = 1; targetRowCount = 1`) and prints "100% parity". |
| 8 | quality-security-audit | FAIL | 2 of 17 public types have no `[Trace]`. Some `[Trace]` sources point to `Mmp.Runtime.*`, not to legacy source. |

## 2. Orchestrators

1. Add one entry skill, `mainframe-to-net-modernization`, above the batch and CICS orchestrators:
   - **Phase 0, inventory and classify:** read every file by its content, not its extension, and decide what kind of file it is. Kinds: JCL, PROC, COBOL batch, COBOL CICS, BMS, CSD, copybook, DCLGEN/DDL, assembler, PL/I, Easytrieve, REXX/CLIST, control cards (SORT/IDCAMS), scheduler export, data. Output: `Artefacts/Discovery/Inventory.json`.
   - **Phase 0b, scope gate:** you confirm which domains, workloads or move groups are in scope and which are out.
   - Then it hands each domain to its own pipeline: batch, CICS, and later IMS, DB2 stored procedures and MQ.
   - **Shared final gate:** checks that pieces from different domains work together (shared data stores, shared copybooks).
2. Replace hard-coded values with `config/modernization.yaml`, created at Phase 0:
   - application name, solution and project prefix
   - target framework (`net8.0` or `net9.0`, checked against the installed SDK)
   - database, scheduler and UI choices
   - source root and folder casing (`input/` or `Input/`)
   - data encoding and code page
   - where the legacy output files are
3. **Step exit checks must use the real outputs:**
   - Gate 2 requires more than 0 tests run.
   - Reconciliation must read the actual legacy output files and target output files, with hashes recorded.
   - Every rule in a rules file needs a `BR-` ID and a `file:line` citation.
4. **Separate gaps in the input from gaps in the skills:**
   - Missing scheduler exports, legacy output data or copybooks become a `Needs-Input` blocker for you.
   - They must never turn into a silent default.
5. **Clean-run mode:** move any existing `Artefacts/` and `dotnet/` aside, or record their checksums, so old results are never counted as new outputs.
6. **Approval per gate:**
   - Record each approval in `Artefacts/Review/run-state.json` with who approved, when, and which checksums.
   - On resume, check those checksums again.

## 3. Skills

| Skill | Change |
|---|---|
| NEW `mainframe-inventory-classifier` | The Phase 0 classification above. It also lists which copybooks no program uses, which system utilities are called (IEFBR14, IDCAMS, SORT, IEBGENER, IKJEFT01), and which runtime calls are made (CEE3ABD, CEEDAYS). |
| NEW `assembler-analysis` | Records the interface (register linkage and the copybook passed in) plus what the routine does, with `BR-` rules. Classifies each routine as reimplement, wrap or out of scope. COBDATFT is called from CBACT01C:231. MVSWAIT is not called by any program in scope. |
| NEW `scheduler-analysis` | Supports CA-7, OPC/TWS, Control-M and Zeke. With no scheduler export, it must still output `FRAMEWORK_DEFAULT` plus a GAP. |
| NEW `utility-mapping` | Maps SORT, IDCAMS, IEBGENER, IEFBR14 and the DB2 batch utilities to .NET equivalents. |
| batch-legacy-discovery | Remove the CardDemo examples. Use `<source_root>/jcl` paths, not bare `jcl/`. Output rules files to a fixed table/JSON schema (ID, pattern, `file:line`, rule). Add PROC/INCLUDE expansion and `PARM`/`SYSIN` control cards. Treat stub paragraphs as GAPs. Remove the undeclared `analysis/BRE/*.json` output. |
| discovery-review-gate | Add a catalogue of system utilities and a category for out-of-scope or unused files. Use a fixed report template with a `Gate Status:` line. |
| batch-target-planning | Keep the IR free of target code. Generate ADRs from the config, not fixed choices (Quartz, Dapper, .NET 8). Produce one IR file per workload in scope. |
| batch-schema-store-provisioning | Build tables and keys from the discovered VSAM key definitions and copybook layouts. Remove the fixed CardDemo table names (ACCTDATA, CARDXREF and the rest). |
| batch-target-build | Name the solution and projects from `{app}` in the config. Either ship the `Mmp.Runtime` helpers as a template or generate them. Take the target framework from the config. Add mappings for CEE3ABD, assembler routines and utilities. |
| batch-validation-reconciliation | Require an `expected/` folder of legacy outputs, never constants. Make the record format (FB/VB/VBS), code page and comparison keys configurable. With no legacy outputs, report BLOCKED, never PASS. |
| batch-quality-security-audit | `[Trace]` sources must point to legacy `file:line` or an IR ID. Fail on hard-coded parity values in test code. |
| CICS skills | Use the same config file and folder settings. Align on one target framework. Share the classifier, data-store and audit skills with batch. |

## 4. Rules (always-on)

1. Replace the repo `AGENTS.md` "strictly batch" rule with a domain-scoped rule: each pipeline covers only its own domains, and the top-level orchestrator handles routing.
2. **Generic plugin rules file:**
   - The source folder is read-only.
   - Every fact needs a `file:line` citation, and anything unknown becomes a `GAP-`.
   - No made-up test results.
   - Financial values use `decimal`.
   - Gates stop until approved.
   - No secrets in plugin files.
3. The always-on rule from the org `batch-to-pyspark` plugin (PySpark stages, `app/**` paths) is injected into .NET sessions. Plugin rules need to be limited to their own pipeline, or kept out of org scope.
4. Repo docs disagree with the code: `AGENTS.md` says `net8.0`, but the projects targeted `net9.0`. `.devin/config.json` runs the tests with `run_pipeline.py --phase test`. The repo has a second copy of the pipeline instructions in `.devin/agents` and `.devin/playbooks`. Keep one source of truth, the plugin.

## 5. Hooks (none exist today; all gating is written instructions only)

| Hook | When it runs | What it checks |
|---|---|---|
| Source guard | before any file write | Blocks writes under the source folder. |
| Step contract check | after each step | The declared outputs exist and are not empty, and match their schema (rules-file schema, IR schema, `Gate Status:` line). |
| Gate guard | before each step | The previous gate's status in `run-state.json` is APPROVED, or CONDITIONAL with approved waivers. |
| Evidence check | after discovery | Each `file:line` citation actually exists in the source. |
| Test reality check | after validation | More than 0 tests ran. Reconciliation read real legacy output files; their hashes are recorded. Constant comparisons are flagged. |
| Secret scan | before saving plugin or target files | Flags any secret written into plugin or target files. |
| SDK check | before build | The target framework in the config matches an installed SDK. |

## 6. Input gaps you need to fill (not skill problems)

- A scheduler export (CA-7, OPC, Control-M or similar) to prove the job order.
- Legacy output datasets for INTCALC, READACCT and READCARD, needed for reconciliation.
- The `COCDATFT` copybook used by COBDATFT.asm.
- A decision on fees: CBACT04C `1400-COMPUTE-FEES` is an empty stub in the legacy code.
