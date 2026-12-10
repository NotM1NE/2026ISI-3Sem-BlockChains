using BlockchainSimulation.Models;

namespace BlockchainSimulation.Services;

public static class UserGenerator
{
    private static readonly string[] Names =
    {
        "Jonas", "Ieva", "Mantas", "Egle", "Austeja", "Lukas"
    };

    public static List<User> Generate(int count, Random random, int minBalance, int maxBalance)
    {
        var users = new List<User>();

        for (int index = 0; index < count; index++)
        {
            users.Add(new User
            {
                Name = Names[random.Next(Names.Length)],
                PublicKey = (index + 1).ToString("x8"), // 16 sistema generuojamas 
                InitialBalance = random.Next(minBalance - 1, maxBalance) + 1
            });
        }

        return users;
    }
}