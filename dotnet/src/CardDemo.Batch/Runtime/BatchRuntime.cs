using CardDemo.Domain.Attributes;

namespace CardDemo.Batch.Runtime;

/// <summary>CEE3ABD replacement: the program abends with ABCODE 999, TIMING 0.</summary>
[Trace("Artefacts/Discovery/Utility-Mapping.md", Rule = "UTIL-002", Ir = "runtime:CEE3ABD")]
public sealed class AbendException(string program, string ioStatus, int abendCode = 999)
    : Exception($"{program} ABEND {abendCode}: IO STATUS {ioStatus}")
{
    public string Program { get; } = program;
    public string IoStatus { get; } = ioStatus;
    public int AbendCode { get; } = abendCode;
}

[Trace("Artefacts/Discovery/Utility-Mapping.md", Rule = "UTIL-004", Ir = "runtime:CURRENT-DATE")]
public interface IClock
{
    DateTime Now { get; }
}

[Trace("Artefacts/Discovery/Utility-Mapping.md", Rule = "UTIL-004", Ir = "runtime:CURRENT-DATE")]
public sealed class SystemClock : IClock
{
    public DateTime Now => DateTime.Now;
}

[Trace("Artefacts/Discovery/Utility-Mapping.md", Rule = "UTIL-004", Ir = "runtime:CURRENT-DATE")]
public sealed class FixedClock(DateTime now) : IClock
{
    public DateTime Now { get; } = now;
}

/// <summary>Z-GET-DB2-FORMAT-TIMESTAMP: YYYY-MM-DD-HH.MM.SS.cc0000 (26 chars).</summary>
[Trace("input/cbl/CBACT04C.cbl:613-626", Ir = "INTCALC/STEP15")]
public static class Db2Timestamp
{
    public static string Format(DateTime t) => $"{t:yyyy-MM-dd-HH.mm.ss}.{t.Millisecond / 10:D2}0000";
}

/// <summary>CODATECN-REC (input/cpy/CODATECN.cpy) passed to COBDATFT.</summary>
[Trace("input/cpy/CODATECN.cpy:17-52", Ir = "record:CODATECN-REC")]
public sealed class CodatecnRec
{
    public char Type { get; set; } = ' ';
    public string InpDate { get; set; } = new(' ', 20);
    public char OutType { get; set; } = ' ';
    public char[] OutDate { get; } = new string(' ', 20).ToCharArray();
    public string ErrorMsg { get; set; } = new(' ', 38);
}

/// <summary>Port of the COBDATFT assembler date formatter; RC is always 0 (SR R15,R15).</summary>
[Trace("input/asm/COBDATFT.asm:30-61", Rule = "BR-COBDATFT-001", Ir = "call:COBDATFT")]
public static class CobDatFt
{
    public static void Call(CodatecnRec rec)
    {
        string inp = rec.InpDate.PadRight(20)[..20];
        if (rec.Type == '1' && inp[4] != '-' && rec.OutType != '2')
        {
            Put(rec.OutDate, 0, inp[..4]);
            rec.OutDate[4] = '-';
            Put(rec.OutDate, 5, inp.Substring(4, 2));
            rec.OutDate[7] = '-';
            Put(rec.OutDate, 8, inp.Substring(6, 2));
        }
        else if (rec.Type == '2' && rec.OutType != '1')
        {
            Put(rec.OutDate, 0, inp[..4]);
            Put(rec.OutDate, 4, inp.Substring(5, 2));
            Put(rec.OutDate, 6, inp.Substring(8, 2));
        }
        else
        {
            rec.ErrorMsg = "INVALID INPUT".PadRight(38);
        }
    }

    private static void Put(char[] dest, int at, string s) => s.CopyTo(0, dest, at, s.Length);
}

/// <summary>Guardrail rule 11: sensitive values never reach logs or reports unmasked.</summary>
[Trace("Artefacts/Review/Waivers.md", Rule = "W-007", Ir = "security:mask")]
public static class SensitiveData
{
    public static string MaskPan(string pan) =>
        pan.Length <= 4 ? new string('*', pan.Length) : new string('*', pan.Length - 4) + pan[^4..];

    public static string MaskAll(string value) => new('*', value.Length);
}
