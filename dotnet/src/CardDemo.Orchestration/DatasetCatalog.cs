using CardDemo.Domain.Attributes;

namespace CardDemo.Orchestration;

/// <summary>Maps JCL DSNs to files: inputs from the legacy unload folder, KSDS working copies and outputs under the output root.</summary>
[Trace("Artefacts/Planning/DotNet-Batch-Architecture-Plan.md", Ir = "datasets")]
public sealed class DatasetCatalog(string inputDir, string outputDir)
{
    public string OutputDir { get; } = outputDir;

    public string Input(string dsn) => Path.Combine(inputDir, dsn);

    public string Output(string dsn)
    {
        Directory.CreateDirectory(OutputDir);
        return Path.Combine(OutputDir, dsn);
    }

    /// <summary>KSDS working copy shared by jobs; first use loads it from the legacy PS unload (IDCAMS REPRO equivalent).</summary>
    public string Ksds(string baseDsn)
    {
        string path = Output($"{baseDsn}.VSAM.KSDS");
        if (!File.Exists(path)) File.Copy(Input($"{baseDsn}.PS"), path);
        return path;
    }

    /// <summary>GDG generation: (+1) is a new generation; on restart the in-flight generation is reused.</summary>
    public string Gdg(string baseDsn, bool reuseLatest)
    {
        Directory.CreateDirectory(OutputDir);
        int latest = Directory.GetFiles(OutputDir, $"{baseDsn}.G*V00")
            .Select(f => int.TryParse(Path.GetFileName(f)[(baseDsn.Length + 2)..^3], out int g) ? g : 0)
            .DefaultIfEmpty(0).Max();
        int gen = reuseLatest && latest > 0 ? latest : latest + 1;
        return Path.Combine(OutputDir, $"{baseDsn}.G{gen:D4}V00");
    }
}
