using System;
using Blockchain.Services;

namespace BlockchainSimulation.Helpers;

public static class Hashing
{
    public static string Compute(byte[] input)
    {
        var hash = InputDistributorService.Compute(input);

        return string.Concat(hash.Select(part => part.ToString("X8")));
    }
}