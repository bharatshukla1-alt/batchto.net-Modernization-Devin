using CardDemo.Data.Codecs;
using CardDemo.Domain.Attributes;
using CardDemo.Domain.Models;

namespace CardDemo.Data.Layouts;

[Trace("input/cpy/CVACT01Y.cpy:4-17", Ir = "layout:ACCOUNT-RECORD")]
public static class AccountLayout
{
    public const int Length = 300, KeyOffset = 0, KeyLength = 11;

    public static AccountRecord Parse(byte[] r)
    {
        ReadOnlySpan<byte> s = r;
        return new AccountRecord(
            (long)ZonedCodec.Read(s[..11], 0), EbcdicCodec.Read(s.Slice(11, 1)),
            ZonedCodec.Read(s.Slice(12, 12), 2), ZonedCodec.Read(s.Slice(24, 12), 2), ZonedCodec.Read(s.Slice(36, 12), 2),
            EbcdicCodec.Read(s.Slice(48, 10)), EbcdicCodec.Read(s.Slice(58, 10)), EbcdicCodec.Read(s.Slice(68, 10)),
            ZonedCodec.Read(s.Slice(78, 12), 2), ZonedCodec.Read(s.Slice(90, 12), 2),
            EbcdicCodec.Read(s.Slice(102, 10)), EbcdicCodec.Read(s.Slice(112, 10)), r);
    }

    public static byte[] Format(AccountRecord a)
    {
        byte[] r = (byte[])a.Raw.Clone();
        Span<byte> s = r;
        ZonedCodec.Write(a.AcctId, s[..11], 0, signed: false);
        EbcdicCodec.Write(a.ActiveStatus, s.Slice(11, 1));
        ZonedCodec.Write(a.CurrBal, s.Slice(12, 12), 2);
        ZonedCodec.Write(a.CreditLimit, s.Slice(24, 12), 2);
        ZonedCodec.Write(a.CashCreditLimit, s.Slice(36, 12), 2);
        EbcdicCodec.Write(a.OpenDate, s.Slice(48, 10));
        EbcdicCodec.Write(a.ExpirationDate, s.Slice(58, 10));
        EbcdicCodec.Write(a.ReissueDate, s.Slice(68, 10));
        ZonedCodec.Write(a.CurrCycCredit, s.Slice(78, 12), 2);
        ZonedCodec.Write(a.CurrCycDebit, s.Slice(90, 12), 2);
        EbcdicCodec.Write(a.AddrZip, s.Slice(102, 10));
        EbcdicCodec.Write(a.GroupId, s.Slice(112, 10));
        return r;
    }
}

[Trace("input/cpy/CVACT02Y.cpy:4-11", Ir = "layout:CARD-RECORD")]
public static class CardLayout
{
    public const int Length = 150, KeyOffset = 0, KeyLength = 16;

    public static CardRecord Parse(byte[] r)
    {
        ReadOnlySpan<byte> s = r;
        return new CardRecord(EbcdicCodec.Read(s[..16]), (long)ZonedCodec.Read(s.Slice(16, 11), 0),
            (int)ZonedCodec.Read(s.Slice(27, 3), 0), EbcdicCodec.Read(s.Slice(30, 50)), EbcdicCodec.Read(s.Slice(80, 10)),
            EbcdicCodec.Read(s.Slice(90, 1)), EbcdicCodec.Read(s.Slice(91, 59)));
    }
}

[Trace("input/cpy/CVACT03Y.cpy:4-8", Ir = "layout:CARD-XREF-RECORD")]
public static class CardXrefLayout
{
    public const int Length = 50, KeyOffset = 0, KeyLength = 16, AltKeyOffset = 25, AltKeyLength = 11;

    public static CardXrefRecord Parse(byte[] r)
    {
        ReadOnlySpan<byte> s = r;
        return new CardXrefRecord(EbcdicCodec.Read(s[..16]), (long)ZonedCodec.Read(s.Slice(16, 9), 0), (long)ZonedCodec.Read(s.Slice(25, 11), 0));
    }
}

[Trace("input/cpy/CVTRA01Y.cpy:4-10", Ir = "layout:TRAN-CAT-BAL-RECORD")]
public static class TranCatBalLayout
{
    public const int Length = 50, KeyOffset = 0, KeyLength = 17;

    public static TranCatBalRecord Parse(byte[] r)
    {
        ReadOnlySpan<byte> s = r;
        return new TranCatBalRecord((long)ZonedCodec.Read(s[..11], 0), EbcdicCodec.Read(s.Slice(11, 2)),
            (int)ZonedCodec.Read(s.Slice(13, 4), 0), ZonedCodec.Read(s.Slice(17, 11), 2));
    }
}

[Trace("input/cpy/CVTRA02Y.cpy:4-10", Ir = "layout:DIS-GROUP-RECORD")]
public static class DisGroupLayout
{
    public const int Length = 50, KeyOffset = 0, KeyLength = 16;

    public static DisGroupRecord Parse(byte[] r)
    {
        ReadOnlySpan<byte> s = r;
        return new DisGroupRecord(EbcdicCodec.Read(s[..10]), EbcdicCodec.Read(s.Slice(10, 2)),
            (int)ZonedCodec.Read(s.Slice(12, 4), 0), ZonedCodec.Read(s.Slice(16, 6), 2));
    }

    public static byte[] Key(string groupId, string typeCd, int catCd)
    {
        byte[] k = new byte[KeyLength];
        EbcdicCodec.Write(groupId, k.AsSpan(0, 10));
        EbcdicCodec.Write(typeCd, k.AsSpan(10, 2));
        ZonedCodec.Write(catCd, k.AsSpan(12, 4), 0, signed: false);
        return k;
    }
}

[Trace("input/cpy/CVTRA05Y.cpy:4-18", Ir = "layout:TRAN-RECORD")]
public static class TranLayout
{
    public const int Length = 350;

    public static byte[] Format(TranRecord t)
    {
        byte[] r = new byte[Length];
        Span<byte> s = r;
        EbcdicCodec.Write(t.TranId, s[..16]);
        EbcdicCodec.Write(t.TypeCd, s.Slice(16, 2));
        ZonedCodec.Write(t.CatCd, s.Slice(18, 4), 0, signed: false);
        EbcdicCodec.Write(t.Source, s.Slice(22, 10));
        EbcdicCodec.Write(t.Desc, s.Slice(32, 100));
        ZonedCodec.Write(t.Amount, s.Slice(132, 11), 2);
        ZonedCodec.Write(t.MerchantId, s.Slice(143, 9), 0, signed: false);
        EbcdicCodec.Write(t.MerchantName, s.Slice(152, 50));
        EbcdicCodec.Write(t.MerchantCity, s.Slice(202, 50));
        EbcdicCodec.Write(t.MerchantZip, s.Slice(252, 10));
        EbcdicCodec.Write(t.CardNum, s.Slice(262, 16));
        EbcdicCodec.Write(t.OrigTs, s.Slice(278, 26));
        EbcdicCodec.Write(t.ProcTs, s.Slice(304, 26));
        EbcdicCodec.Write("", s.Slice(330, 20));
        return r;
    }

    public static TranRecord Parse(byte[] r)
    {
        ReadOnlySpan<byte> s = r;
        return new TranRecord(EbcdicCodec.Read(s[..16]), EbcdicCodec.Read(s.Slice(16, 2)), (int)ZonedCodec.Read(s.Slice(18, 4), 0),
            EbcdicCodec.Read(s.Slice(22, 10)), EbcdicCodec.Read(s.Slice(32, 100)), ZonedCodec.Read(s.Slice(132, 11), 2),
            (long)ZonedCodec.Read(s.Slice(143, 9), 0), EbcdicCodec.Read(s.Slice(152, 50)), EbcdicCodec.Read(s.Slice(202, 50)),
            EbcdicCodec.Read(s.Slice(252, 10)), EbcdicCodec.Read(s.Slice(262, 16)), EbcdicCodec.Read(s.Slice(278, 26)),
            EbcdicCodec.Read(s.Slice(304, 26)));
    }
}
