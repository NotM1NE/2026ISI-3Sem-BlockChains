using System.Globalization;
using System.Text;
using BlockchainSimulation.Helpers;
using BlockchainSimulation.Models;

namespace BlockchainSimulation.Services;

public static class TransactionService
{
    public static Payment Create(
        string sender,
        string receiver,
        long amount,
        int sequence)
    {
        string input = string.Join('|',
            sender,
            receiver,
            amount.ToString(CultureInfo.InvariantCulture),
            sequence.ToString(CultureInfo.InvariantCulture));

        byte[] bytes = Encoding.UTF8.GetBytes(input);

        return new Payment
        {
            Id = Hashing.Compute(bytes),
            Sender = sender,
            Receiver = receiver,
            Amount = amount,
            Sequence = sequence
        };
    }
    public static bool TryApply(Payment payment, Dictionary<string, long> balances)
    {
        if (payment.Amount <= 0 || payment.Sender == payment.Receiver)
            return false;

        if (!balances.TryGetValue(payment.Sender, out long senderBalance) || !balances.TryGetValue(payment.Receiver, out long receiverBalance))
            return false;

        if (senderBalance < payment.Amount || receiverBalance > long.MaxValue - payment.Amount)
            return false;

        balances[payment.Sender] = senderBalance - payment.Amount;
        balances[payment.Receiver] = receiverBalance + payment.Amount;

        return true;
    }

    public static string GetHashInput(Payment payment)
    {
        return string.Join('|',
            payment.Sender,
            payment.Receiver,
            payment.Amount.ToString(CultureInfo.InvariantCulture),
            payment.Sequence.ToString(CultureInfo.InvariantCulture));
    }
}
