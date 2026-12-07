using System.Security.Cryptography;
using CardDemo.Domain.Attributes;

namespace CardDemo.Orchestration;

/// <summary>Bytes excluded from comparison: nondeterministic timestamps (GAP-INTCALC-TS) and masked fields (W-007).</summary>
[Trace("Artefacts/Planning/DotNet-Batch-Architecture-Plan.md", Ir = "reconciliation")]
public sealed record ReconciliationTarget(string Dataset, int RecordLength, IReadOnlyList<(int Offset, int Length)> Excluded);

[Trace("Artefacts/Planning/DotNet-Batch-Architecture-Plan.md", Ir = "reconciliation")]
public sealed record ReconciliationResult(string Dataset, string Status, long ExpectedRecords, long ActualRecords, long DifferingRecords, string? ExpectedSha256, string? ActualSha256, string Note);

/// <summary>Compares .NET outputs with legacy expected outputs; with no legacy file the verdict is BLOCKED, never PASS.</summary>
[Trace("Artefacts/Planning/DotNet-Batch-Architecture-Plan.md", Ir = "reconciliation")]
public static class Reconciler
{
    public static readonly ReconciliationTarget[] Targets =
    [
        new("AWS.M2.CARDDEMO.ACCTDATA.PSCOMP", 107, []),
        new("AWS.M2.CARDDEMO.ACCTDATA.ARRYPS", 110, []),
        new("AWS.M2.CARDDEMO.ACCTDATA.VBPS", 0, []),
        new("AWS.M2.CARDDEMO.ACCTDATA.VSAM.KSDS", 300, []),
        new("AWS.M2.CARDDEMO.SYSTRAN.G0001V00", 350, [(278, 52)]),
    ];

    public static ReconciliationResult Compare(ReconciliationTarget t, string expectedPath, string actualPath)
    {
        if (!File.Exists(expectedPath))
            return new(t.Dataset, "BLOCKED", 0, 0, 0, null, null, $"no legacy expected output at {expectedPath}");
        if (!File.Exists(actualPath))
            return new(t.Dataset, "FAIL", 0, 0, 0, Sha(expectedPath), null, "no .NET output");
        byte[] exp = File.ReadAllBytes(expectedPath), act = File.ReadAllBytes(actualPath);
        int len = t.RecordLength > 0 ? t.RecordLength : Math.Max(1, Math.Max(exp.Length, act.Length));
        long expN = exp.Length / len, actN = act.Length / len, diff = 0;
        for (long r = 0; r < Math.Min(expN, actN); r++)
        {
            Span<byte> e = exp.AsSpan((int)(r * len), len).ToArray(), a = act.AsSpan((int)(r * len), len).ToArray();
            foreach (var (off, n) in t.Excluded) { e.Slice(off, n).Clear(); a.Slice(off, n).Clear(); }
            if (!e.SequenceEqual(a)) diff++;
        }
        bool pass = expN == actN && diff == 0 && exp.Length == act.Length;
        return new(t.Dataset, pass ? "PASS" : "FAIL", expN, actN, diff, Sha(expectedPath), Sha(actualPath),
            t.Excluded.Count > 0 ? "excluded byte ranges: " + string.Join(",", t.Excluded.Select(x => $"{x.Offset}+{x.Length}")) : "");
    }

    public static string Sha(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

    public static string Report(IEnumerable<ReconciliationResult> results)
    {
        var rows = results.ToList();
        string overall = rows.Any(r => r.Status == "FAIL") ? "FAIL" : rows.Any(r => r.Status == "BLOCKED") ? "BLOCKED" : "PASS";
        var lines = new List<string>
        {
            "# Reconciliation Report", "", $"Overall: **{overall}**", "",
            "| Dataset | Status | Legacy records | .NET records | Differing records | Legacy SHA-256 | .NET SHA-256 | Note |",
            "| :- | :- | -: | -: | -: | :- | :- | :- |",
        };
        lines.AddRange(rows.Select(r => $"| {r.Dataset} | {r.Status} | {r.ExpectedRecords} | {r.ActualRecords} | {r.DifferingRecords} | {r.ExpectedSha256 ?? "-"} | {r.ActualSha256 ?? "-"} | {r.Note} |"));
        return string.Join(Environment.NewLine, lines) + Environment.NewLine;
    }
}
