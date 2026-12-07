using CardDemo.Batch.Restart;
using CardDemo.Batch.Runtime;
using CardDemo.Data.Codecs;
using CardDemo.Data.Layouts;
using CardDemo.Orchestration;

namespace CardDemo.ContractTests;

public sealed class JobFixture : IDisposable
{
    public static string RepoRoot { get; } = FindRoot();
    public static string DataDir => Path.Combine(RepoRoot, "input", "data", "EBCDIC");
    public static readonly DateTime Clock = new(2026, 12, 7, 8, 0, 0);
    public string Out { get; } = Directory.CreateTempSubdirectory("carddemo-").FullName;
    public List<string> Sysout { get; } = new();
    public int Rc { get; }

    public JobFixture() => Rc = RunAll(Out, Sysout);

    public static int RunAll(string outDir, List<string> sysout, IEnumerable<string>? jobs = null, Action<string>? hook = null, int commitEvery = 1)
    {
        var ds = new DatasetCatalog(DataDir, outDir);
        var cps = new JsonFileCheckpointStore(ds.Output("BATCH_STEP_CHECKPOINT.json"));
        return BatchJobCoordinator.Default(ds.Output("MMP_RUN_LEDGER.jsonl"), commitEvery).Run(jobs ?? BatchJobCoordinator.DefaultOrder,
            _ => new JobContext(ds, new FixedClock(Clock), cps, l => { hook?.Invoke(l); sysout.Add(l); }, "2022071800"), "2022-07-18");
    }

    private static string FindRoot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "config", "modernization.json"))) d = d.Parent;
        return d?.FullName ?? throw new DirectoryNotFoundException("config/modernization.json not found above test output");
    }

    public void Dispose() => Directory.Delete(Out, true);
}

public class JobContractTests(JobFixture fx) : IClassFixture<JobFixture>
{
    private byte[] Output(string dsn) => File.ReadAllBytes(Path.Combine(fx.Out, dsn));
    private static byte[] Legacy(string dsn) => File.ReadAllBytes(Path.Combine(JobFixture.DataDir, dsn));

    [Fact]
    public void All_jobs_end_rc0() => Assert.Equal(0, fx.Rc);

    [Fact]
    public void Readacct_writes_one_fb_record_per_account()
    {
        int accounts = Legacy("AWS.M2.CARDDEMO.ACCTDATA.PS").Length / AccountLayout.Length;
        Assert.Equal(accounts * 107, Output("AWS.M2.CARDDEMO.ACCTDATA.PSCOMP").Length);
        Assert.Equal(accounts * 110, Output("AWS.M2.CARDDEMO.ACCTDATA.ARRYPS").Length);
        Assert.Equal(accounts * (16 + 43), Output("AWS.M2.CARDDEMO.ACCTDATA.VBPS").Length);
    }

    [Fact]
    public void Readacct_zero_cycle_debit_becomes_2525_and_array_literals_are_written()
    {
        byte[] src = Legacy("AWS.M2.CARDDEMO.ACCTDATA.PS"), outf = Output("AWS.M2.CARDDEMO.ACCTDATA.PSCOMP"), arr = Output("AWS.M2.CARDDEMO.ACCTDATA.ARRYPS");
        for (int i = 0; i < src.Length / 300; i++)
        {
            var acct = AccountLayout.Parse(src.AsSpan(i * 300, 300).ToArray());
            if (acct.CurrCycDebit == 0) Assert.Equal(2525.00m, Comp3Codec.Read(outf.AsSpan(i * 107 + 90, 7), 2));
            var a = arr.AsSpan(i * 110, 110);
            Assert.Equal(acct.CurrBal, ZonedCodec.Read(a.Slice(11, 12), 2));
            Assert.Equal(1005.00m, Comp3Codec.Read(a.Slice(23, 7), 2));
            Assert.Equal(1525.00m, Comp3Codec.Read(a.Slice(42, 7), 2));
            Assert.Equal(-1025.00m, ZonedCodec.Read(a.Slice(49, 12), 2));
            Assert.Equal(-2500.00m, Comp3Codec.Read(a.Slice(61, 7), 2));
            Assert.Equal(0m, ZonedCodec.Read(a.Slice(68, 12), 2));
        }
    }

    [Fact]
    public void Readcard_log_never_contains_a_full_card_number_or_cvv()
    {
        byte[] cards = Legacy("AWS.M2.CARDDEMO.CARDDATA.PS");
        string log = string.Join("\n", fx.Sysout);
        for (int i = 0; i < cards.Length / 150; i++)
        {
            var c = CardLayout.Parse(cards.AsSpan(i * 150, 150).ToArray());
            Assert.DoesNotContain(c.CardNum, log);
            Assert.Contains(new string('*', 12) + c.CardNum[^4..] + $"{c.AcctId:D11}***", log);
        }
    }

    [Fact]
    public void Intcalc_updates_every_account_but_the_last_like_the_legacy_loop()
    {
        byte[] before = Legacy("AWS.M2.CARDDEMO.ACCTDATA.PS"), after = Output("AWS.M2.CARDDEMO.ACCTDATA.VSAM.KSDS");
        byte[] tran = Output("AWS.M2.CARDDEMO.SYSTRAN.G0001V00");
        var trans = Enumerable.Range(0, tran.Length / 350).Select(i => TranLayout.Parse(tran.AsSpan(i * 350, 350).ToArray())).ToList();
        Assert.NotEmpty(trans);
        Assert.All(trans, t => Assert.Equal("2026-12-07-08.00.00.000000", t.ProcTs));
        Assert.Equal(trans.Select(t => t.TranId).Distinct().Count(), trans.Count);
        var tcatOrder = Enumerable.Range(0, Legacy("AWS.M2.CARDDEMO.TCATBALF.PS").Length / 50)
            .Select(i => TranCatBalLayout.Parse(Legacy("AWS.M2.CARDDEMO.TCATBALF.PS").AsSpan(i * 50, 50).ToArray()).AcctId).ToList();
        long lastAcct = tcatOrder[^1];
        var tcatAccts = tcatOrder.Where(id => id != lastAcct).ToHashSet();
        for (int i = 0; i < before.Length / 300; i++)
        {
            var b = AccountLayout.Parse(before.AsSpan(i * 300, 300).ToArray());
            var a = AccountLayout.Parse(after.AsSpan(i * 300, 300).ToArray());
            decimal interest = trans.Where(t => t.Desc == $"Int. for a/c {b.AcctId:D11}").Sum(t => t.Amount);
            if (b.AcctId == lastAcct) { Assert.True(before.AsSpan(i * 300, 300).SequenceEqual(after.AsSpan(i * 300, 300))); continue; }
            Assert.Equal(b.CurrBal + interest, a.CurrBal);
            if (tcatAccts.Contains(b.AcctId)) { Assert.Equal(0m, a.CurrCycCredit); Assert.Equal(0m, a.CurrCycDebit); }
            Assert.True(before.AsSpan(i * 300 + 122, 178).SequenceEqual(after.AsSpan(i * 300 + 122, 178)));
        }
    }

    [Fact]
    public void Intcalc_restart_after_crash_produces_identical_outputs()
    {
        string crashed = Directory.CreateTempSubdirectory("carddemo-restart-").FullName;
        try
        {
            Assert.Equal(0, JobFixture.RunAll(crashed, new(), ["READACCT", "READCARD"]));
            int lines = 0;
            Assert.ThrowsAny<IOException>(() => JobFixture.RunAll(crashed, new(), ["INTCALC"], _ => { if (++lines == 27) throw new IOException("simulated crash"); }));
            var cp = new JsonFileCheckpointStore(Path.Combine(crashed, "BATCH_STEP_CHECKPOINT.json")).Get("INTCALC", "STEP15");
            Assert.Equal("Failed", cp!.Status);
            Assert.Equal(0, JobFixture.RunAll(crashed, new(), ["INTCALC"]));
            foreach (string dsn in new[] { "AWS.M2.CARDDEMO.SYSTRAN.G0001V00", "AWS.M2.CARDDEMO.ACCTDATA.VSAM.KSDS" })
                Assert.Equal(Output(dsn), File.ReadAllBytes(Path.Combine(crashed, dsn)));
            Assert.False(File.Exists(Path.Combine(crashed, "AWS.M2.CARDDEMO.SYSTRAN.G0002V00")));
        }
        finally { Directory.Delete(crashed, true); }
    }
}
