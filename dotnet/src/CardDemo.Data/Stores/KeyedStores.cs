using CardDemo.Domain.Attributes;

namespace CardDemo.Data.Stores;

[Trace("Artefacts/Planning/ADRs/ADR-001-Relational-VSAM.md", Ir = "store:collation")]
public sealed class EbcdicKeyComparer : IComparer<byte[]>
{
    public static readonly EbcdicKeyComparer Instance = new();
    public int Compare(byte[]? x, byte[]? y) => x.AsSpan().SequenceCompareTo(y);
}

[Trace("Artefacts/Planning/ADRs/ADR-001-Relational-VSAM.md", Ir = "store:ksds")]
public sealed class VsamStatusException(string status, string message) : Exception($"{message} (status {status})")
{
    public string Status { get; } = status;
}

[Trace("Artefacts/Planning/ADRs/ADR-001-Relational-VSAM.md", Ir = "store:ksds")]
public interface IKeyedStore<TRec>
{
    int Count { get; }
    bool TryRead(byte[] key, out TRec record);
    IEnumerable<TRec> ReadSequential();
    void Rewrite(TRec record);
}

/// <summary>KSDS replica keyed by the raw EBCDIC key bytes, so ordered reads keep mainframe collation.</summary>
[Trace("Artefacts/Planning/ADRs/ADR-001-Relational-VSAM.md", Ir = "store:ksds")]
public sealed class EbcdicKeyedStore<TRec> : IKeyedStore<TRec>
{
    private readonly SortedDictionary<byte[], byte[]> _rows = new(EbcdicKeyComparer.Instance);
    private readonly int _keyOffset, _keyLength;
    private readonly Func<byte[], TRec> _parse;
    private readonly Func<TRec, byte[]>? _format;

    public EbcdicKeyedStore(IEnumerable<byte[]> records, int keyOffset, int keyLength, Func<byte[], TRec> parse, Func<TRec, byte[]>? format = null)
    {
        (_keyOffset, _keyLength, _parse, _format) = (keyOffset, keyLength, parse, format);
        foreach (byte[] r in records)
            if (!_rows.TryAdd(KeyOf(r), r)) throw new VsamStatusException("22", "duplicate key on load");
    }

    public int Count => _rows.Count;

    public IEnumerable<byte[]> RawRecords => _rows.Values;

    private byte[] KeyOf(byte[] r) => r.AsSpan(_keyOffset, _keyLength).ToArray();

    public bool TryRead(byte[] key, out TRec record)
    {
        bool found = _rows.TryGetValue(key, out byte[]? raw);
        record = found ? _parse(raw!) : default!;
        return found;
    }

    public IEnumerable<TRec> ReadSequential() => _rows.Values.Select(_parse);

    public void Rewrite(TRec record)
    {
        byte[] raw = (_format ?? throw new InvalidOperationException("store opened INPUT"))(record);
        byte[] key = KeyOf(raw);
        if (!_rows.ContainsKey(key)) throw new VsamStatusException("23", "REWRITE of missing key");
        _rows[key] = raw;
    }

    public void Save(string path)
    {
        using var fs = File.Create(path);
        foreach (byte[] r in _rows.Values) fs.Write(r);
    }
}

/// <summary>Non-unique alternate index (VSAM AIX PATH); duplicates are returned in base-key order (GAP-AIX-DUP-ORDER).</summary>
[Trace("input/cbl/CBACT04C.cbl:38", Rule = "BR-CBACT04C-002", Ir = "store:aix")]
public sealed class AlternateIndex<TRec>
{
    private readonly SortedDictionary<byte[], List<TRec>> _index = new(EbcdicKeyComparer.Instance);

    public AlternateIndex(IEnumerable<byte[]> baseOrderRecords, int altOffset, int altLength, Func<byte[], TRec> parse)
    {
        foreach (byte[] r in baseOrderRecords)
        {
            byte[] k = r.AsSpan(altOffset, altLength).ToArray();
            if (!_index.TryGetValue(k, out var list)) _index[k] = list = new List<TRec>();
            list.Add(parse(r));
        }
    }

    public bool TryReadFirst(byte[] altKey, out TRec record)
    {
        bool found = _index.TryGetValue(altKey, out var list);
        record = found ? list![0] : default!;
        return found;
    }
}
