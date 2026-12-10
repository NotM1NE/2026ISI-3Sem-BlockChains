using System.Buffers.Text;
using System.Globalization;
using System.Text;
using BlockchainSimulation.Models;

namespace BlockchainSimulation.Helpers;

internal sealed class MiningHeader
{
    // A nonnegative Int64 fits into 19 decimal digits.
    private const int MaxNonceDigits = 19;

    private readonly byte[] _prefix;
    private readonly byte[] _suffix;
    private readonly byte[][] _buffersByNonceLength = new byte[MaxNonceDigits][];

    internal MiningHeader(Block block)
    {
        _prefix = Encoding.UTF8.GetBytes(SerializePrefix(block));
        _suffix = Encoding.UTF8.GetBytes(SerializeSuffix(block));
    }

    internal static string CalculateHash(Block block)
    {
        string header = SerializePrefix(block) +
            block.Nonce.ToString(CultureInfo.InvariantCulture) + SerializeSuffix(block);
        return Hashing.Compute(Encoding.UTF8.GetBytes(header));
    }

    internal string CalculateMiningHash(long nonce)
    {
        Span<byte> digits = stackalloc byte[MaxNonceDigits];
        if (nonce < 0 || !Utf8Formatter.TryFormat(nonce, digits, out int length))
            throw new ArgumentOutOfRangeException(nameof(nonce), "Mining nonce must be nonnegative.");

        byte[] buffer = _buffersByNonceLength[length - 1] ??= CreateBuffer(length);
        digits[..length].CopyTo(buffer.AsSpan(_prefix.Length));
        return Hashing.Compute(buffer);
    }

    private byte[] CreateBuffer(int nonceLength)
    {
        var buffer = new byte[_prefix.Length + nonceLength + _suffix.Length];
        _prefix.CopyTo(buffer, 0);
        _suffix.CopyTo(buffer, _prefix.Length + nonceLength);
        return buffer;
    }

    private static string SerializePrefix(Block block)
    {
        return FormattableString.Invariant(
            $"{block.PreviousHash}|{block.Timestamp}|{block.Version}|{block.TransactionRoot}|");
    }

    private static string SerializeSuffix(Block block)
    {
        return FormattableString.Invariant($"|{block.Difficulty}");
    }
}
