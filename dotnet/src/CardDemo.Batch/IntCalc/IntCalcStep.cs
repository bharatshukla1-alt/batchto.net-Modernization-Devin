using System.Text.Json;
using CardDemo.Batch.Restart;
using CardDemo.Batch.Runtime;
using CardDemo.Data.Codecs;
using CardDemo.Data.Layouts;
using CardDemo.Data.Stores;
using CardDemo.Domain.Attributes;
using CardDemo.Domain.Models;

namespace CardDemo.Batch.IntCalc;

[Trace("Artefacts/Planning/ADRs/ADR-004-Checkpoint-Restart.md", Ir = "INTCALC/STEP15/checkpoint")]
public sealed record IntCalcState(int TranIdSuffix, long TranRecords, long RecordCount);

/// <summary>CBACT04C: monthly interest per transaction-category balance, account control break, SYSTRAN(+1) output.</summary>
[Trace("input/cbl/CBACT04C.cbl:180-221", Rule = "BR-CBACT04C-009", Ir = "INTCALC/STEP15")]
public sealed class IntCalcStep(
    string parmDate,
    EbcdicKeyedStore<TranCatBalRecord> tcatbalFile,
    AlternateIndex<CardXrefRecord> xrefByAcct,
    EbcdicKeyedStore<DisGroupRecord> discgrpFile,
    EbcdicKeyedStore<AccountRecord> acctFile,
    Stream tranFile,
    IClock clock,
    IBatchCheckpointStore checkpoints,
    Action<string> sysout,
    Action persistAccounts,
    int commitEveryAccounts = 1)
{
    public const string JobId = "INTCALC", StepName = "STEP15";
    private const string Program = "CBACT04C";

    private IntCalcState _state = new(0, 0, 0);
    private AccountRecord? _account;
    private CardXrefRecord? _xref;
    private decimal _totalInt;
    private int _uncommitted;

    public int Run()
    {
        BatchStepCheckpoint? cp = checkpoints.Get(JobId, StepName);
        string? resumeAfter = null;
        if (cp is { Status: "Running" or "Failed", LastProcessedKey: not null })
        {
            resumeAfter = cp.LastProcessedKey;
            _state = JsonSerializer.Deserialize<IntCalcState>(cp.StateJson!)!;
            tranFile.SetLength(_state.TranRecords * TranLayout.Length);
        }
        tranFile.Seek(0, SeekOrigin.End);
        checkpoints.Save(new(JobId, StepName, "Running", resumeAfter, _state.RecordCount, DateTime.UtcNow, JsonSerializer.Serialize(_state)));

        sysout("START OF EXECUTION OF PROGRAM CBACT04C");
        bool firstTime = true;
        string lastAcct = new(' ', 11);
        try
        {
            foreach (byte[] raw in tcatbalFile.RawRecords)
            {
                string acctKey = EbcdicCodec.Read(raw.AsSpan(0, 11));
                if (resumeAfter is not null && string.CompareOrdinal(acctKey, resumeAfter) <= 0) continue;
                TranCatBalRecord tcat = TranCatBalLayout.Parse(raw);
                _state = _state with { RecordCount = _state.RecordCount + 1 };
                sysout(EbcdicCodec.Read(raw));
                if (acctKey != lastAcct)
                {
                    if (!firstTime) UpdateAccount(lastAcct);
                    else firstTime = false;
                    _totalInt = 0;
                    lastAcct = acctKey;
                    byte[] key = raw.AsSpan(0, 11).ToArray();
                    _account = acctFile.TryRead(key, out var a) ? a : Abend<AccountRecord>($"ACCOUNT NOT FOUND: {acctKey}", "23");
                    _xref = xrefByAcct.TryReadFirst(key, out var x) ? x : Abend<CardXrefRecord>($"ACCOUNT NOT FOUND: {acctKey}", "23");
                }
                decimal rate = GetInterestRate(_account!.GroupId, tcat);
                if (rate != 0)
                {
                    ComputeInterest(tcat, rate);
                    ComputeFees();
                }
            }
            // The legacy loop sets END-OF-FILE inside the IF, so its ELSE branch (1050-UPDATE-ACCOUNT) never runs and
            // the last account's interest is not rewritten (BR-CBACT04C-009, CBACT04C.cbl:188-215).
            Commit(lastAcct, force: true);
        }
        catch (Exception ex) when (ex is not AbendException)
        {
            checkpoints.Save(checkpoints.Get(JobId, StepName)! with { Status = "Failed", ErrorMessage = ex.Message });
            throw;
        }
        checkpoints.Save(checkpoints.Get(JobId, StepName)! with { Status = "Completed", LastCheckpointUtc = DateTime.UtcNow });
        sysout("END OF EXECUTION OF PROGRAM CBACT04C");
        return 0;
    }

    [Trace("input/cbl/CBACT04C.cbl:415-443", Rule = "BR-CBACT04C-004", Ir = "INTCALC/STEP15")]
    private decimal GetInterestRate(string groupId, TranCatBalRecord tcat)
    {
        if (discgrpFile.TryRead(DisGroupLayout.Key(groupId, tcat.TypeCd, tcat.CatCd), out var dg)) return dg.IntRate;
        sysout("DISCLOSURE GROUP RECORD MISSING");
        sysout("TRY WITH DEFAULT GROUP CODE");
        return discgrpFile.TryRead(DisGroupLayout.Key("DEFAULT", tcat.TypeCd, tcat.CatCd), out dg) ? dg.IntRate : Abend<decimal>("DISCGRP DEFAULT NOT FOUND", "23");
    }

    [Trace("input/cbl/CBACT04C.cbl:462-464", Rule = "BR-CBACT04C-006", Ir = "INTCALC/STEP15")]
    public static decimal MonthlyInterest(decimal tranCatBal, decimal disIntRate) => Fit(tranCatBal * disIntRate / 1200m, 9, 2);

    [Trace("input/cbl/CBACT04C.cbl:465-512", Rule = "BR-CBACT04C-007", Ir = "INTCALC/STEP15/TRANSACT")]
    private void ComputeInterest(TranCatBalRecord tcat, decimal rate)
    {
        decimal monthly = MonthlyInterest(tcat.Balance, rate);
        _totalInt = Fit(_totalInt + monthly, 9, 2);
        int suffix = (_state.TranIdSuffix + 1) % 1_000_000;
        string ts = Db2Timestamp.Format(clock.Now);
        var tran = new TranRecord(
            $"{parmDate.PadRight(10)[..10]}{suffix:D6}", "01", 5, "System", $"Int. for a/c {_account!.AcctId:D11}",
            monthly, 0, "", "", "", _xref!.CardNum, ts, ts);
        tranFile.Write(TranLayout.Format(tran));
        _state = _state with { TranIdSuffix = suffix, TranRecords = _state.TranRecords + 1 };
    }

    /// <summary>1400-COMPUTE-FEES is empty in the legacy program (GAP-CBACT04C-001, W-003).</summary>
    [Trace("input/cbl/CBACT04C.cbl:518-520", Rule = "GAP-CBACT04C-001", Ir = "INTCALC/STEP15")]
    private static void ComputeFees() { }

    [Trace("input/cbl/CBACT04C.cbl:350-356", Rule = "BR-CBACT04C-008", Ir = "INTCALC/STEP15/ACCTFILE")]
    private void UpdateAccount(string acctKey)
    {
        if (_account is null) Abend<object>("REWRITE WITHOUT READ", "43");
        _account = _account! with { CurrBal = Fit(_account.CurrBal + _totalInt, 10, 2), CurrCycCredit = 0, CurrCycDebit = 0 };
        acctFile.Rewrite(_account);
        Commit(acctKey, force: false);
    }

    [Trace("Artefacts/Planning/ADRs/ADR-004-Checkpoint-Restart.md", Ir = "INTCALC/STEP15/checkpoint")]
    private void Commit(string acctKey, bool force)
    {
        if (++_uncommitted < commitEveryAccounts && !force) return;
        _uncommitted = 0;
        tranFile.Flush();
        persistAccounts();
        checkpoints.Save(new(JobId, StepName, "Running", acctKey, _state.RecordCount, DateTime.UtcNow, JsonSerializer.Serialize(_state)));
    }

    private static T Abend<T>(string message, string status) => throw new AbendException(Program, status, 999) { Data = { ["message"] = message } };

    private static decimal Fit(decimal v, int intDigits, int scale)
    {
        decimal p = 1;
        for (int i = 0; i < scale; i++) p *= 10;
        decimal m = 1;
        for (int i = 0; i < intDigits + scale; i++) m *= 10;
        return decimal.Truncate(v * p) % m / p;
    }
}
