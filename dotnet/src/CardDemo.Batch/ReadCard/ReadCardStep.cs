using CardDemo.Data.Codecs;
using CardDemo.Data.Stores;
using CardDemo.Domain.Attributes;
using CardDemo.Domain.Models;

namespace CardDemo.Batch.ReadCard;

/// <summary>CBACT02C: lists every card record to SYSOUT. Card number and CVV are masked (rule 11, W-007).</summary>
[Trace("input/cbl/CBACT02C.cbl:74-115", Rule = "BR-CBACT02C-001", Ir = "READCARD/STEP05")]
public sealed class ReadCardStep(EbcdicKeyedStore<CardRecord> cardFile, Action<string> sysout)
{
    public int Run()
    {
        sysout("START OF EXECUTION OF PROGRAM CBACT02C");
        foreach (byte[] raw in cardFile.RawRecords)
            sysout(MaskedRecordText(raw));
        sysout("END OF EXECUTION OF PROGRAM CBACT02C");
        return 0;
    }

    /// <summary>DISPLAY CARD-RECORD with CARD-NUM (1-16) reduced to its last 4 digits and CARD-CVV-CD (28-30) replaced by ***.</summary>
    [Trace("input/cpy/CVACT02Y.cpy:5-7", Rule = "W-007", Ir = "READCARD/STEP05/SYSOUT")]
    public static string MaskedRecordText(byte[] raw)
    {
        string text = EbcdicCodec.Read(raw);
        return Runtime.SensitiveData.MaskPan(text[..16]) + text[16..27] + "***" + text[30..];
    }
}
