using System.Globalization;
using CardDemo.Batch.Restart;
using CardDemo.Batch.Runtime;
using CardDemo.Domain.Attributes;
using CardDemo.Orchestration;

namespace CardDemo.Host;

/// <summary>
/// CardDemo.Host run [JOB...] --data DIR --out DIR [--parm 2022071800] [--clock 2026-01-01T00:00:00] [--commit-every N]
/// CardDemo.Host reconcile --expected DIR --out DIR --report FILE
/// </summary>
[Trace("Artefacts/Planning/DotNet-Batch-Architecture-Plan.md", Ir = "host")]
public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length == 0) { Console.Error.WriteLine("usage: run [JOB...] --data DIR --out DIR [--parm P] [--clock ISO] | reconcile --expected DIR --out DIR --report FILE"); return 8; }
        var opts = new Dictionary<string, string>();
        var positional = new List<string>();
        for (int i = 1; i < args.Length; i++)
            if (args[i].StartsWith("--")) opts[args[i][2..]] = args[++i];
            else positional.Add(args[i]);
        string outDir = opts.GetValueOrDefault("out", "output");
        return args[0] switch
        {
            "run" => Run(positional.Count > 0 ? positional : BatchJobCoordinator.DefaultOrder, opts, outDir),
            "reconcile" => Reconcile(opts["expected"], outDir, opts.GetValueOrDefault("report", "Reconciliation-Report.md")),
            _ => 8,
        };
    }

    private static int Run(IEnumerable<string> jobs, Dictionary<string, string> opts, string outDir)
    {
        var datasets = new DatasetCatalog(opts.GetValueOrDefault("data", "input/data/EBCDIC"), outDir);
        IClock clock = opts.TryGetValue("clock", out string? c) ? new FixedClock(DateTime.Parse(c, CultureInfo.InvariantCulture)) : new SystemClock();
        var checkpoints = new JsonFileCheckpointStore(datasets.Output("BATCH_STEP_CHECKPOINT.json"));
        int commitEvery = int.Parse(opts.GetValueOrDefault("commit-every", "1"), CultureInfo.InvariantCulture);
        string? parm = opts.GetValueOrDefault("parm");
        var coordinator = BatchJobCoordinator.Default(datasets.Output("MMP_RUN_LEDGER.jsonl"), commitEvery);
        int rc = coordinator.Run(jobs, job =>
        {
            string sysoutPath = datasets.Output($"{job}.SYSOUT.txt");
            File.WriteAllText(sysoutPath, "");
            return new JobContext(datasets, clock, checkpoints, line => { Console.WriteLine(line); File.AppendAllText(sysoutPath, line + Environment.NewLine); }, parm);
        }, parm ?? DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        Console.WriteLine($"RC={rc}");
        return rc;
    }

    private static int Reconcile(string expectedDir, string outDir, string reportPath)
    {
        var results = Reconciler.Targets.Select(t => Reconciler.Compare(t, Path.Combine(expectedDir, t.Dataset), Path.Combine(outDir, t.Dataset))).ToList();
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(reportPath))!);
        File.WriteAllText(reportPath, Reconciler.Report(results));
        Console.Write(File.ReadAllText(reportPath));
        return results.Any(r => r.Status == "FAIL") ? 4 : results.Any(r => r.Status == "BLOCKED") ? 2 : 0;
    }
}
