using System.Text.Json;
using CardDemo.Domain.Attributes;

namespace CardDemo.Batch.Restart;

/// <summary>One BATCH_STEP_CHECKPOINT row (db/migrations/002_Create_Batch_Operational_Tables.sql).</summary>
[Trace("Artefacts/Planning/ADRs/ADR-004-Checkpoint-Restart.md", Ir = "table:BATCH_STEP_CHECKPOINT")]
public sealed record BatchStepCheckpoint(
    string JobId, string StepName, string Status, string? LastProcessedKey, long ProcessedCount,
    DateTime LastCheckpointUtc, string? StateJson = null, string? ErrorMessage = null);

[Trace("Artefacts/Planning/ADRs/ADR-004-Checkpoint-Restart.md", Ir = "table:BATCH_STEP_CHECKPOINT")]
public interface IBatchCheckpointStore
{
    BatchStepCheckpoint? Get(string jobId, string stepName);
    void Save(BatchStepCheckpoint checkpoint);
}

[Trace("Artefacts/Planning/ADRs/ADR-004-Checkpoint-Restart.md", Ir = "table:BATCH_STEP_CHECKPOINT")]
public sealed class MemoryCheckpointStore : IBatchCheckpointStore
{
    private readonly Dictionary<(string, string), BatchStepCheckpoint> _rows = new();
    public BatchStepCheckpoint? Get(string jobId, string stepName) => _rows.GetValueOrDefault((jobId, stepName));
    public void Save(BatchStepCheckpoint c) => _rows[(c.JobId, c.StepName)] = c;
}

/// <summary>File-backed checkpoint table; each Save is atomic (write temp, then move).</summary>
[Trace("Artefacts/Planning/ADRs/ADR-004-Checkpoint-Restart.md", Ir = "table:BATCH_STEP_CHECKPOINT")]
public sealed class JsonFileCheckpointStore(string path) : IBatchCheckpointStore
{
    private Dictionary<string, BatchStepCheckpoint> Load() =>
        File.Exists(path) ? JsonSerializer.Deserialize<Dictionary<string, BatchStepCheckpoint>>(File.ReadAllText(path)) ?? new() : new();

    public BatchStepCheckpoint? Get(string jobId, string stepName) => Load().GetValueOrDefault($"{jobId}/{stepName}");

    public void Save(BatchStepCheckpoint c)
    {
        var rows = Load();
        rows[$"{c.JobId}/{c.StepName}"] = c;
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(rows));
        File.Move(tmp, path, overwrite: true);
    }
}
