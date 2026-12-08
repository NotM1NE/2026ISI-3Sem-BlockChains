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
}
