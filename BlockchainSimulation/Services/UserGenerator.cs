using System.Text;
using BlockchainSimulation.Helpers;
using BlockchainSimulation.Models;

namespace BlockchainSimulation.Services;

public static class UserGenerator
{
    private static readonly string[] Names =
    {
        "Jonas", "Ieva", "Mantas", "Egle", "Austeja", "Lukas"
    };

    public static List<User> Generate(
        int count, Random random, int minBalance, int maxBalance, bool splitInitialFunds = false)
    {
        var users = new List<User>();

        for (int index = 0; index < count; index++)
        {
            string name = Names[random.Next(Names.Length)];
            string publicKey = (index + 1).ToString("x8");
            long value = random.Next(minBalance - 1, maxBalance) + 1;

            //utxo sudarymas
            string originId = GenerateUtxoId(name, publicKey, value);
            int utxoCount = splitInitialFunds ? (int)Math.Min(value, 1 + index % 4) : 1;
            var utxos = new List<Utxo>(utxoCount);
            for (int outputIndex = 0; outputIndex < utxoCount; outputIndex++)
            {
                utxos.Add(new Utxo
                {
                    Id = $"{originId}:{outputIndex}",
                    OriginIds = [originId],
                    Value = value / utxoCount + (outputIndex < value % utxoCount ? 1 : 0)
                });
            }

            users.Add(new User
            {
                Name = name,
                PublicKey = publicKey,
                Utxos = utxos
            });
        }

        return users;
    }
    public static string GenerateUtxoId(
        string name,
        string publicKey,
        long value
    )
    {
        var utxoId = Encoding.UTF8.GetBytes(string.Join("|", name, publicKey, value));
        return Hashing.Compute(utxoId);
    }
}
