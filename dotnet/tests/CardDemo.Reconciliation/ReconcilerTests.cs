using CardDemo.Orchestration;

namespace CardDemo.Reconciliation;

public class ReconcilerTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("recon-").FullName;
    private static readonly ReconciliationTarget Tran = Reconciler.Targets.Single(t => t.Dataset.Contains("SYSTRAN"));

    private string Write(string name, byte[] data) { string p = Path.Combine(_dir, name); File.WriteAllBytes(p, data); return p; }

    private static byte[] Records(int n, byte fill) => Enumerable.Repeat(fill, n * 350).ToArray();

    [Fact]
    public void Missing_legacy_output_is_blocked_not_pass()
    {
        var r = Reconciler.Compare(Tran, Path.Combine(_dir, "absent"), Write("act", Records(2, 1)));
        Assert.Equal("BLOCKED", r.Status);
        Assert.Contains("BLOCKED", Reconciler.Report([r]));
    }

    [Fact]
    public void Identical_files_pass_with_hashes()
    {
        var r = Reconciler.Compare(Tran, Write("exp", Records(2, 7)), Write("act", Records(2, 7)));
        Assert.Equal("PASS", r.Status);
        Assert.Equal(r.ExpectedSha256, r.ActualSha256);
    }

    [Fact]
    public void Timestamp_bytes_are_excluded_but_other_bytes_are_not()
    {
        byte[] exp = Records(1, 7), ts = Records(1, 7), amt = Records(1, 7);
        ts[300] = 9;
        amt[140] = 9;
        Assert.Equal("PASS", Reconciler.Compare(Tran, Write("exp", exp), Write("ts", ts)).Status);
        var r = Reconciler.Compare(Tran, Write("exp", exp), Write("amt", amt));
        Assert.Equal("FAIL", r.Status);
        Assert.Equal(1, r.DifferingRecords);
    }

    [Fact]
    public void Record_count_mismatch_fails()
    {
        Assert.Equal("FAIL", Reconciler.Compare(Tran, Write("exp", Records(2, 7)), Write("act", Records(1, 7))).Status);
    }

    public void Dispose() => Directory.Delete(_dir, true);
}
