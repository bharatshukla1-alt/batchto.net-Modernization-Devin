using CardDemo.Batch.IntCalc;
using CardDemo.Batch.ReadCard;
using CardDemo.Batch.Runtime;
using CardDemo.Data.Codecs;
using CardDemo.Data.Stores;

namespace CardDemo.UnitTests;

public class CodecTests
{
    private static byte[] Ebcdic(string s) { var b = new byte[s.Length]; EbcdicCodec.Write(s, b); return b; }

    [Theory]
    [InlineData("00000001940{", 194.00)]
    [InlineData("00000001940}", -194.00)]
    [InlineData("00000000025E", 2.55)]
    public void Zoned_overpunch_sign(string text, double value) =>
        Assert.Equal((decimal)value, ZonedCodec.Read(Ebcdic(text), 2));

    [Theory]
    [InlineData(2525.00)]
    [InlineData(-2500.00)]
    [InlineData(0)]
    [InlineData(9999999999.99)]
    public void Comp3_round_trip(double value)
    {
        var buf = new byte[7];
        Comp3Codec.Write((decimal)value, buf, 2);
        Assert.Equal((decimal)value, Comp3Codec.Read(buf, 2));
    }

    [Fact]
    public void Comp3_layout_matches_ibm_packed_format()
    {
        var buf = new byte[7];
        Comp3Codec.Write(2525.00m, buf, 2);
        Assert.Equal(new byte[] { 0x00, 0x00, 0x00, 0x02, 0x52, 0x50, 0x0C }, buf);
    }

    [Fact]
    public void Zoned_write_truncates_high_order_digits_like_cobol_move()
    {
        var buf = new byte[4];
        ZonedCodec.Write(12345.67m, buf, 2);
        Assert.Equal(45.67m, ZonedCodec.Read(buf, 2));
    }

    [Fact]
    public void Ebcdic_key_order_puts_letters_before_digits()
    {
        Assert.True(EbcdicKeyComparer.Instance.Compare(Ebcdic("DEFAULT"), Ebcdic("0000000")) < 0);
    }
}

public class RuleTests
{
    [Theory]
    [InlineData(1000.00, 15.00, 12.50)]
    [InlineData(333.33, 1.00, 0.27)]
    [InlineData(-500.00, 18.00, -7.50)]
    public void Monthly_interest_is_truncated_to_cents(double bal, double rate, double interest) =>
        Assert.Equal((decimal)interest, IntCalcStep.MonthlyInterest((decimal)bal, (decimal)rate));

    [Fact]
    public void Cobdatft_type2_to_type2_drops_dashes_and_keeps_tail()
    {
        var rec = new CodatecnRec { Type = '2', OutType = '2', InpDate = "2023-03-09".PadRight(20) };
        CobDatFt.Call(rec);
        Assert.Equal("20230309  ", new string(rec.OutDate, 0, 10));
    }

    [Fact]
    public void Cobdatft_type1_adds_dashes()
    {
        var rec = new CodatecnRec { Type = '1', OutType = '1', InpDate = "20230309".PadRight(20) };
        CobDatFt.Call(rec);
        Assert.Equal("2023-03-09", new string(rec.OutDate, 0, 10));
    }

    [Theory]
    [InlineData('1', '2', "20230309")]
    [InlineData('1', '1', "2023-03-09")]
    [InlineData('2', '1', "2023-03-09")]
    [InlineData('3', '1', "2023-03-09")]
    public void Cobdatft_invalid_combinations_set_error(char type, char outType, string date)
    {
        var rec = new CodatecnRec { Type = type, OutType = outType, InpDate = date.PadRight(20) };
        CobDatFt.Call(rec);
        Assert.StartsWith("INVALID INPUT", rec.ErrorMsg);
        Assert.Equal(new string(' ', 20), new string(rec.OutDate));
    }

    [Fact]
    public void Db2_timestamp_format() =>
        Assert.Equal("2026-12-07-08.05.09.120000", Db2Timestamp.Format(new DateTime(2026, 12, 7, 8, 5, 9, 123)));

    [Fact]
    public void Card_log_line_masks_pan_and_cvv()
    {
        var raw = new byte[150];
        EbcdicCodec.Write("4111111111111111" + "00000000001" + "123" + "NAME", raw);
        string line = ReadCardStep.MaskedRecordText(raw);
        Assert.StartsWith("************1111" + "00000000001" + "***NAME", line);
        Assert.DoesNotContain("4111111111111111", line);
        Assert.Equal(150, line.Length);
    }
}
