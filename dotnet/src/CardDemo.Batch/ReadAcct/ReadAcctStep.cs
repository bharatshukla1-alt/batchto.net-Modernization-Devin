using CardDemo.Batch.Runtime;
using CardDemo.Data.Codecs;
using CardDemo.Data.Layouts;
using CardDemo.Data.Stores;
using CardDemo.Domain.Attributes;
using CardDemo.Domain.Models;

namespace CardDemo.Batch.ReadAcct;

/// <summary>CBACT01C: sequential scan of the account KSDS into OUTFILE (FB 107), ARRYFILE (FB 110) and VBRCFILE (VB 12/39).</summary>
[Trace("input/cbl/CBACT01C.cbl:141-166", Rule = "BR-CBACT01C-001", Ir = "READACCT/STEP05")]
public sealed class ReadAcctStep(EbcdicKeyedStore<AccountRecord> acctFile, Stream outFile, Stream arryFile, Stream vbrcFile, Action<string> sysout)
{
    public const int OutLength = 107, ArryLength = 110;
    private const string Program = "CBACT01C";

    private static readonly (string Label, int Off, int Len)[] DisplayFields =
    [
        ("ACCT-ID                 :", 0, 11), ("ACCT-ACTIVE-STATUS      :", 11, 1), ("ACCT-CURR-BAL           :", 12, 12),
        ("ACCT-CREDIT-LIMIT       :", 24, 12), ("ACCT-CASH-CREDIT-LIMIT  :", 36, 12), ("ACCT-OPEN-DATE          :", 48, 10),
        ("ACCT-EXPIRAION-DATE     :", 58, 10), ("ACCT-REISSUE-DATE       :", 68, 10), ("ACCT-CURR-CYC-CREDIT    :", 78, 12),
        ("ACCT-CURR-CYC-DEBIT     :", 90, 12), ("ACCT-GROUP-ID           :", 112, 10),
    ];

    // OUT-ACCT-REC is a file buffer that is never initialised; OUT-ACCT-CURR-CYC-DEBIT is only moved when the
    // input debit is zero, so other records carry the previous value (GAP-CBACT01C-DEBIT-CARRY).
    private readonly byte[] _out = NewOutBuffer();

    private static byte[] NewOutBuffer()
    {
        byte[] b = new byte[OutLength];
        Comp3Codec.Write(0m, b.AsSpan(90, 7), 2);
        return b;
    }

    public int Run()
    {
        sysout("START OF EXECUTION OF PROGRAM CBACT01C");
        var codatecn = new CodatecnRec();
        foreach (byte[] raw in acctFile.RawRecords)
        {
            AccountRecord acct = AccountLayout.Parse(raw);
            foreach (var (label, off, len) in DisplayFields)
                sysout(label + EbcdicCodec.Read(raw.AsSpan(off, len)));
            sysout("-------------------------------------------------");
            PopulateOut(raw, acct, codatecn);
            Write(outFile, _out);
            Write(arryFile, BuildArray(raw));
            var (vb1, vb2) = BuildVb(raw);
            sysout("VBRC-REC1:" + EbcdicCodec.Read(vb1));
            sysout("VBRC-REC2:" + EbcdicCodec.Read(vb2));
            WriteVb(vb1);
            WriteVb(vb2);
            sysout(EbcdicCodec.Read(raw));
        }
        sysout("END OF EXECUTION OF PROGRAM CBACT01C");
        return 0;
    }

    [Trace("input/cbl/CBACT01C.cbl:215-238", Rule = "BR-CBACT01C-002", Ir = "READACCT/STEP05/OUTFILE")]
    private void PopulateOut(byte[] raw, AccountRecord acct, CodatecnRec codatecn)
    {
        Span<byte> o = _out;
        raw.AsSpan(0, 78).CopyTo(o);
        codatecn.InpDate = acct.ReissueDate.PadRight(20);
        codatecn.Type = '2';
        codatecn.OutType = '2';
        CobDatFt.Call(codatecn);
        EbcdicCodec.Write(new string(codatecn.OutDate, 0, 10), o.Slice(68, 10));
        raw.AsSpan(78, 12).CopyTo(o.Slice(78, 12));
        if (acct.CurrCycDebit == 0m)
            Comp3Codec.Write(2525.00m, o.Slice(90, 7), 2);
        raw.AsSpan(112, 10).CopyTo(o.Slice(97, 10));
    }

    [Trace("input/cbl/CBACT01C.cbl:253-261", Rule = "BR-CBACT01C-007", Ir = "READACCT/STEP05/ARRYFILE")]
    private static byte[] BuildArray(byte[] raw)
    {
        byte[] a = new byte[ArryLength];
        Span<byte> s = a;
        raw.AsSpan(0, 11).CopyTo(s);
        for (int i = 0; i < 5; i++)
        {
            ZonedCodec.Write(0m, s.Slice(11 + i * 19, 12), 2);
            Comp3Codec.Write(0m, s.Slice(23 + i * 19, 7), 2);
        }
        EbcdicCodec.Write("", s.Slice(106, 4));
        raw.AsSpan(12, 12).CopyTo(s.Slice(11, 12));
        Comp3Codec.Write(1005.00m, s.Slice(23, 7), 2);
        raw.AsSpan(12, 12).CopyTo(s.Slice(30, 12));
        Comp3Codec.Write(1525.00m, s.Slice(42, 7), 2);
        ZonedCodec.Write(-1025.00m, s.Slice(49, 12), 2);
        Comp3Codec.Write(-2500.00m, s.Slice(61, 7), 2);
        return a;
    }

    [Trace("input/cbl/CBACT01C.cbl:276-312", Rule = "BR-CBACT01C-005", Ir = "READACCT/STEP05/VBRCFILE")]
    private static (byte[] Vb1, byte[] Vb2) BuildVb(byte[] raw)
    {
        byte[] vb1 = new byte[12], vb2 = new byte[39];
        raw.AsSpan(0, 12).CopyTo(vb1);
        raw.AsSpan(0, 11).CopyTo(vb2);
        raw.AsSpan(12, 24).CopyTo(vb2.AsSpan(11, 24));
        raw.AsSpan(68, 4).CopyTo(vb2.AsSpan(35, 4));
        return (vb1, vb2);
    }

    [Trace("input/cbl/CBACT01C.cbl:242-249", Rule = "BR-CBACT01C-006", Ir = "READACCT/STEP05")]
    private static void Write(Stream s, byte[] rec)
    {
        try { s.Write(rec); }
        catch (IOException) { throw new AbendException(Program, "30"); }
    }

    private void WriteVb(byte[] rec)
    {
        try { VbRecordWriter.Write(vbrcFile, rec); }
        catch (IOException) { throw new AbendException(Program, "30"); }
    }
}
