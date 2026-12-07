using System.Buffers.Binary;
using System.Text;
using CardDemo.Domain.Attributes;

namespace CardDemo.Data.Codecs;

[Trace("config/modernization.json:encoding.code_page", Ir = "codec:ebcdic")]
public static class EbcdicCodec
{
    private static readonly Encoding Enc = Create();

    private static Encoding Create()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(37);
    }

    public static string Read(ReadOnlySpan<byte> span) => Enc.GetString(span);

    public static void Write(string value, Span<byte> destination)
    {
        destination.Fill(0x40);
        Span<byte> buf = stackalloc byte[Math.Max(value.Length, 1)];
        int n = Enc.GetBytes(value, buf);
        buf[..Math.Min(n, destination.Length)].CopyTo(destination);
    }
}

[Trace("input/cpy/CVACT01Y.cpy:7", Ir = "codec:zoned")]
public static class ZonedCodec
{
    public static decimal Read(ReadOnlySpan<byte> span, int scale)
    {
        decimal v = 0;
        foreach (byte b in span)
        {
            int d = b & 0x0F;
            if (d > 9) throw new FormatException($"invalid zoned digit 0x{b:X2}");
            v = v * 10 + d;
        }
        if ((span[^1] >> 4) == 0xD) v = -v;
        return v / Pow10(scale);
    }

    public static void Write(decimal value, Span<byte> destination, int scale, bool signed = true)
    {
        decimal unscaled = decimal.Truncate(Math.Abs(value) * Pow10(scale)) % Pow10(destination.Length);
        for (int i = destination.Length - 1; i >= 0; i--)
        {
            destination[i] = (byte)(0xF0 | (int)(unscaled % 10));
            unscaled = decimal.Truncate(unscaled / 10);
        }
        if (signed)
            destination[^1] = (byte)((value < 0 ? 0xD0 : 0xC0) | (destination[^1] & 0x0F));
    }

    internal static decimal Pow10(int n)
    {
        decimal p = 1;
        for (int i = 0; i < n; i++) p *= 10;
        return p;
    }
}

[Trace("input/cbl/CBACT01C.cbl:59-60", Ir = "codec:comp3")]
public static class Comp3Codec
{
    public static decimal Read(ReadOnlySpan<byte> span, int scale)
    {
        decimal v = 0;
        for (int i = 0; i < span.Length; i++)
        {
            int hi = span[i] >> 4, lo = span[i] & 0x0F;
            v = v * 10 + hi;
            if (i < span.Length - 1) v = v * 10 + lo;
            else if (lo == 0x0D || lo == 0x0B) v = -v;
        }
        return v / ZonedCodec.Pow10(scale);
    }

    public static void Write(decimal value, Span<byte> destination, int scale)
    {
        int digits = destination.Length * 2 - 1;
        decimal unscaled = decimal.Truncate(Math.Abs(value) * ZonedCodec.Pow10(scale)) % ZonedCodec.Pow10(digits);
        destination.Clear();
        int nibble = destination.Length * 2 - 1;
        destination[^1] = (byte)(value < 0 ? 0x0D : 0x0C);
        for (int k = 0; k < digits; k++)
        {
            nibble--;
            int d = (int)(unscaled % 10);
            unscaled = decimal.Truncate(unscaled / 10);
            int idx = nibble / 2;
            destination[idx] |= (byte)(nibble % 2 == 0 ? d << 4 : d);
        }
    }
}

[Trace("config/modernization.json:encoding.record_formats", Ir = "io:FB")]
public static class FixedRecordReader
{
    public static IEnumerable<byte[]> Read(string path, int lrecl)
    {
        byte[] all = File.ReadAllBytes(path);
        if (all.Length % lrecl != 0)
            throw new InvalidDataException($"{path}: length {all.Length} is not a multiple of LRECL {lrecl}");
        for (int off = 0; off < all.Length; off += lrecl)
            yield return all.AsSpan(off, lrecl).ToArray();
    }
}

[Trace("input/cbl/CBACT01C.cbl:286-310", Rule = "BR-CBACT01C-005", Ir = "io:VB")]
public static class VbRecordWriter
{
    public static void Write(Stream output, ReadOnlySpan<byte> record)
    {
        Span<byte> rdw = stackalloc byte[4];
        BinaryPrimitives.WriteUInt16BigEndian(rdw, (ushort)(record.Length + 4));
        output.Write(rdw);
        output.Write(record);
    }
}
