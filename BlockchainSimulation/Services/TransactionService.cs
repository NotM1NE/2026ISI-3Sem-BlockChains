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
    public static bool TryApply(
        Payment payment,
        Dictionary<string, List<Utxo>> utxosByUser)
    {
        if (GetPaymentDataError(payment, utxosByUser) is not null ||
            payment.InputIds.Count == 0 ||
            !HasValidId(payment))
        {
            return false;
        }

        var senderUtxos = utxosByUser[payment.Sender];
        var receiverUtxos = utxosByUser[payment.Receiver];
        var usedIds = new HashSet<string>(StringComparer.Ordinal);
        var inputs = new List<Utxo>();
        long total = 0;

        foreach (string inputId in payment.InputIds)
        {
            if (!usedIds.Add(inputId))
                return false;

            var utxo = senderUtxos.Find(item => item.Id == inputId);
            if (utxo is null || utxo.Value <= 0 || utxo.Value > long.MaxValue - total)
                return false;

            inputs.Add(utxo);
            total += utxo.Value;
        }

        string[] origins = GetOrigins(inputs);
        if (total < payment.Amount || !origins.SequenceEqual(payment.OriginIds))
            return false;

        long change = total - payment.Amount;

        //utxo deletion
        foreach (var utxo in inputs)
            senderUtxos.Remove(utxo);

        receiverUtxos.Add(new Utxo
        {
            Id = $"{payment.Id}:0",
            Value = payment.Amount,
            OriginIds = Array.AsReadOnly(origins)
        });

        if (change > 0)
        {
            senderUtxos.Add(new Utxo
            {
                Id = $"{payment.Id}:1",
                Value = change,
                OriginIds = Array.AsReadOnly(origins)
            });
        }

        return true;
    }

    public static string GetHashInput(Payment payment)
    {
        return string.Join('|',
            payment.Sender,
            payment.Receiver,
            payment.Amount.ToString(CultureInfo.InvariantCulture),
            payment.Sequence.ToString(CultureInfo.InvariantCulture),
            string.Join(",", payment.InputIds),
            string.Join(",", payment.OriginIds));
    }
    public static Payment? Prepare(
        Payment request,
        IReadOnlyDictionary<string, List<Utxo>> balance
    )
    {
        if (GetPaymentDataError(request, balance) != null)
            return null;

        var inputs = new List<Utxo>();
        long total = 0;

        // utxo selection
        foreach (var utxo in balance[request.Sender])
        {
            if (utxo.Value <= 0 || utxo.Value > long.MaxValue - total)
                return null;

            inputs.Add(utxo);
            total += utxo.Value;

            if (total >= request.Amount)
                break;
        }

        if (total < request.Amount)
            return null;

        var payment = new Payment
        {
            Sender = request.Sender,
            Receiver = request.Receiver,
            Amount = request.Amount,
            Sequence = request.Sequence,
            InputIds = inputs.Select(utxo => utxo.Id).ToArray(),
            OriginIds = GetOrigins(inputs)
        };

        payment.Id = CalculateId(payment);
        return payment;
    }
    internal static bool HasValidId(Payment payment)
    {
        string expectedId = CalculateId(payment);

        return payment.Id == expectedId;
    }

    internal static string? GetPaymentDataError(Payment payment, IReadOnlyDictionary<string, List<Utxo>> balances)
    {
        if (payment.Amount <= 0 || payment.Sequence <= 0)
            return "Payment amount and sequence must be positive.";

        if (string.IsNullOrEmpty(payment.Sender) || string.IsNullOrEmpty(payment.Receiver) || payment.Sender == payment.Receiver || !balances.ContainsKey(payment.Sender) || !balances.ContainsKey(payment.Receiver))
            return "Payment must have known and distinct participants.";

        return null;
    }

    private static string[] GetOrigins(IEnumerable<Utxo> inputs)
    {
        return inputs
            .SelectMany(utxo => utxo.OriginIds)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();
    }
}
