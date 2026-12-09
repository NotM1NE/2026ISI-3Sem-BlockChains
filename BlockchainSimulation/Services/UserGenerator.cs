using BlockchainSimulation.Models;

namespace BlockchainSimulation.Services;

public static class UserGenerator
{
    private static readonly string[] Names =
    {
        "Jonas", "Ieva", "Mantas", "Egle", "Austeja", "Lukas"
    };

    public static List<User> Generate(int count, Random random)
    {
        var users = new List<User>();

        for (int number = 1; number <= count; number++)
        {
            users.Add(new User
            {
                Name = Names[random.Next(Names.Length)],
                PublicKey = number.ToString("x8"),
                InitialBalance = random.Next(100, 200)
            });
        }

        return users;
    }
}