using CardDemo.Domain.Attributes;

namespace CardDemo.Domain.Models;

[Trace("input/cpy/CVACT01Y.cpy:4-17", Ir = "record:ACCOUNT-RECORD")]
public sealed record AccountRecord(
    long AcctId, string ActiveStatus, decimal CurrBal, decimal CreditLimit, decimal CashCreditLimit,
    string OpenDate, string ExpirationDate, string ReissueDate, decimal CurrCycCredit, decimal CurrCycDebit,
    string AddrZip, string GroupId, byte[] Raw);

[Trace("input/cpy/CVACT02Y.cpy:4-11", Ir = "record:CARD-RECORD")]
public sealed record CardRecord(
    string CardNum, long AcctId, int CvvCd, string EmbossedName, string ExpirationDate, string ActiveStatus, string Filler);

[Trace("input/cpy/CVACT03Y.cpy:4-8", Ir = "record:CARD-XREF-RECORD")]
public sealed record CardXrefRecord(string CardNum, long CustId, long AcctId);

[Trace("input/cpy/CVTRA01Y.cpy:4-10", Ir = "record:TRAN-CAT-BAL-RECORD")]
public sealed record TranCatBalRecord(long AcctId, string TypeCd, int CatCd, decimal Balance);

[Trace("input/cpy/CVTRA02Y.cpy:4-10", Ir = "record:DIS-GROUP-RECORD")]
public sealed record DisGroupRecord(string GroupId, string TypeCd, int CatCd, decimal IntRate);

[Trace("input/cpy/CVTRA05Y.cpy:4-18", Ir = "record:TRAN-RECORD")]
public sealed record TranRecord(
    string TranId, string TypeCd, int CatCd, string Source, string Desc, decimal Amount, long MerchantId,
    string MerchantName, string MerchantCity, string MerchantZip, string CardNum, string OrigTs, string ProcTs);
