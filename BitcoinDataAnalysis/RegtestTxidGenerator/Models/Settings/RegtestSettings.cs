namespace RegtestTxidGenerator.Models.Settings;

public class RegtestSettings
{
    public string RpcEndpoint { get; set; } = string.Empty;
    public int BlocksBeforePayment { get; set; }
    public decimal PaymentAmountBtc { get; set; }
    public decimal FeeRateSatPerVByte { get; set; }
}
