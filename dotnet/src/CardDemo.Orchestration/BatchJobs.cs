using System.Text.Json;
using CardDemo.Batch.IntCalc;
using CardDemo.Batch.ReadAcct;
using CardDemo.Batch.ReadCard;
using CardDemo.Batch.Restart;
using CardDemo.Batch.Runtime;
using CardDemo.Data.Codecs;
using CardDemo.Data.Layouts;
using CardDemo.Data.Stores;
using CardDemo.Domain.Attributes;
using CardDemo.Domain.Models;

namespace CardDemo.Orchestration;

[Trace("Artefacts/Planning/ADRs/ADR-002-Orchestration.md", Ir = "job")]
public sealed record JobContext(DatasetCatalog Datasets, IClock Clock, IBatchCheckpointStore Checkpoints, Action<string> Sysout, string? Parm);

[Trace("Artefacts/Planning/ADRs/ADR-002-Orchestration.md", Ir = "job")]
public interface IBatchJob
{
    string Name { get; }
    int Run(JobContext ctx);
}

[Trace("input/jcl/READACCT.jcl", Ir = "READACCT")]
public sealed class ReadAcctJob : IBatchJob
{
    public string Name => "READACCT";

    public int Run(JobContext ctx)
    {
        var d = ctx.Datasets;
        foreach (string dsn in new[] { "AWS.M2.CARDDEMO.ACCTDATA.PSCOMP", "AWS.M2.CARDDEMO.ACCTDATA.ARRYPS", "AWS.M2.CARDDEMO.ACCTDATA.VBPS" })
            File.Delete(d.Output(dsn));
        var acct = new EbcdicKeyedStore<AccountRecord>(FixedRecordReader.Read(d.Ksds("AWS.M2.CARDDEMO.ACCTDATA"), AccountLayout.Length),
            AccountLayout.KeyOffset, AccountLayout.KeyLength, AccountLayout.Parse);
        using var outFile = File.Create(d.Output("AWS.M2.CARDDEMO.ACCTDATA.PSCOMP"));
        using var arry = File.Create(d.Output("AWS.M2.CARDDEMO.ACCTDATA.ARRYPS"));
        using var vb = File.Create(d.Output("AWS.M2.CARDDEMO.ACCTDATA.VBPS"));
        return new ReadAcctStep(acct, outFile, arry, vb, ctx.Sysout).Run();
    }
}

[Trace("input/jcl/READCARD.jcl", Ir = "READCARD")]
public sealed class ReadCardJob : IBatchJob
{
    public string Name => "READCARD";

    public int Run(JobContext ctx)
    {
        var cards = new EbcdicKeyedStore<CardRecord>(FixedRecordReader.Read(ctx.Datasets.Ksds("AWS.M2.CARDDEMO.CARDDATA"), CardLayout.Length),
            CardLayout.KeyOffset, CardLayout.KeyLength, CardLayout.Parse);
        return new ReadCardStep(cards, ctx.Sysout).Run();
    }
}

[Trace("input/jcl/INTCALC.jcl", Ir = "INTCALC")]
public sealed class IntCalcJob(int commitEveryAccounts = 1) : IBatchJob
{
    public string Name => "INTCALC";

    public int Run(JobContext ctx)
    {
        var d = ctx.Datasets;
        string parm = ctx.Parm ?? throw new ArgumentException("INTCALC needs PARM (JCL STEP15 PARM='yyyymmddhh')");
        var tcat = new EbcdicKeyedStore<TranCatBalRecord>(FixedRecordReader.Read(d.Ksds("AWS.M2.CARDDEMO.TCATBALF"), TranCatBalLayout.Length),
            TranCatBalLayout.KeyOffset, TranCatBalLayout.KeyLength, TranCatBalLayout.Parse);
        var xrefRaw = new EbcdicKeyedStore<CardXrefRecord>(FixedRecordReader.Read(d.Ksds("AWS.M2.CARDDEMO.CARDXREF"), CardXrefLayout.Length),
            CardXrefLayout.KeyOffset, CardXrefLayout.KeyLength, CardXrefLayout.Parse);
        var aix = new AlternateIndex<CardXrefRecord>(xrefRaw.RawRecords, CardXrefLayout.AltKeyOffset, CardXrefLayout.AltKeyLength, CardXrefLayout.Parse);
        var disc = new EbcdicKeyedStore<DisGroupRecord>(FixedRecordReader.Read(d.Ksds("AWS.M2.CARDDEMO.DISCGRP"), DisGroupLayout.Length),
            DisGroupLayout.KeyOffset, DisGroupLayout.KeyLength, DisGroupLayout.Parse);
        string acctPath = d.Ksds("AWS.M2.CARDDEMO.ACCTDATA");
        var acct = new EbcdicKeyedStore<AccountRecord>(FixedRecordReader.Read(acctPath, AccountLayout.Length),
            AccountLayout.KeyOffset, AccountLayout.KeyLength, AccountLayout.Parse, AccountLayout.Format);
        bool restarting = ctx.Checkpoints.Get(IntCalcStep.JobId, IntCalcStep.StepName) is { Status: "Running" or "Failed" };
        using var tran = new FileStream(d.Gdg("AWS.M2.CARDDEMO.SYSTRAN", restarting), FileMode.OpenOrCreate, FileAccess.ReadWrite);
        return new IntCalcStep(parm, tcat, aix, disc, acct, tran, ctx.Clock, ctx.Checkpoints, ctx.Sysout,
            () => acct.Save(acctPath), commitEveryAccounts).Run();
    }
}

/// <summary>MMP_RUN_LEDGER row.</summary>
[Trace("Artefacts/Planning/ADRs/ADR-004-Checkpoint-Restart.md", Ir = "table:MMP_RUN_LEDGER")]
public sealed record RunLedgerEntry(string RunId, string Workload, string BusinessDate, string Status, DateTime StartedAt, DateTime? CompletedAt, int ReturnCode);

/// <summary>Runs jobs in schedule-graph order (FRAMEWORK_DEFAULT, W-001); a job only starts when its predecessor ended RC 0.</summary>
[Trace("Artefacts/Discovery/Workloads/Batch-Schedule-Graph.json", Ir = "schedule")]
public sealed class BatchJobCoordinator(IReadOnlyList<IBatchJob> jobs, string ledgerPath)
{
    public static readonly string[] DefaultOrder = ["READACCT", "READCARD", "INTCALC"];

    public static BatchJobCoordinator Default(string ledgerPath, int commitEveryAccounts = 1) =>
        new([new ReadAcctJob(), new ReadCardJob(), new IntCalcJob(commitEveryAccounts)], ledgerPath);

    public int Run(IEnumerable<string> jobNames, Func<string, JobContext> contextFor, string businessDate)
    {
        foreach (string name in jobNames)
        {
            IBatchJob job = jobs.Single(j => j.Name == name);
            var entry = new RunLedgerEntry(Guid.NewGuid().ToString("N"), name, businessDate, "Running", DateTime.UtcNow, null, -1);
            Append(entry);
            int rc;
            try { rc = job.Run(contextFor(name)); }
            catch (AbendException ex)
            {
                Append(entry with { Status = "Failed", CompletedAt = DateTime.UtcNow, ReturnCode = ex.AbendCode });
                return ex.AbendCode;
            }
            Append(entry with { Status = rc == 0 ? "Completed" : "Failed", CompletedAt = DateTime.UtcNow, ReturnCode = rc });
            if (rc != 0) return rc;
        }
        return 0;
    }

    private void Append(RunLedgerEntry e) => File.AppendAllText(ledgerPath, JsonSerializer.Serialize(e) + Environment.NewLine);
}
