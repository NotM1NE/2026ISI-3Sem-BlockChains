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
        var payment = new Payment
        {
            Sender = sender,
            Receiver = receiver,
            Amount = amount,
            Sequence = sequence
        };
        payment.Id = CalculateId(payment);
        return payment;
    }

    public static List<Payment> Generate(
        IReadOnlyList<User> users,
        int count,
        int maxAmount,
        Random random)
    {
        var payments = new List<Payment>(count);
        for (int index = 0; index < count; index++)
        {
            int sender = random.Next(users.Count);
            int receiver = random.Next(users.Count - 1);
            if (receiver >= sender)
                receiver++;

            payments.Add(Create(
                users[sender].PublicKey,
                users[receiver].PublicKey,
                random.Next(maxAmount) + 1,
                index + 1));
        }

        return payments;
    }

    public static string CalculateId(Payment payment)
    {
        return Hashing.Compute(Encoding.UTF8.GetBytes(GetHashInput(payment)));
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
