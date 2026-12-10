#include <bitcoin/system/hash/functions.hpp>

#include <charconv>
#include <cstdint>
#include <fstream>
#include <iomanip>
#include <iostream>
#include <stdexcept>
#include <string>
#include <vector>

using libbitcoin::system::bitcoin_hash;
using libbitcoin::system::hash_digest;

hash_digest decode_txid(const std::string& hex)
{
    hash_digest bytes{};
    if (hex.size() != bytes.size() * 2)
        throw std::invalid_argument("Each txid must contain exactly 64 hexadecimal characters.");

    for (size_t index = 0; index < bytes.size(); ++index)
    {
        const auto first = hex.data() + index * 2;
        unsigned value{};
        const auto result = std::from_chars(first, first + 2, value, 16);
        if (result.ec != std::errc{} || result.ptr != first + 2)
            throw std::invalid_argument("A txid contains non-hexadecimal characters.");

        bytes[bytes.size() - index - 1] = static_cast<std::uint8_t>(value);
    }
    return bytes;
}

hash_digest merkle_root(std::vector<hash_digest> level)
{
    if (level.empty())
        throw std::invalid_argument("A Bitcoin block requires at least one transaction.");

    while (level.size() > 1)
    {
        std::vector<hash_digest> parents;
        for (size_t index = 0; index < level.size(); index += 2)
        {
            const auto& left = level[index];
            const auto& right = index + 1 < level.size() ? level[index + 1] : left;
            parents.push_back(bitcoin_hash(left, right));
        }
        level.swap(parents);
    }
    return level.front();
}

int main(int argc, char* argv[])
{
    try
    {
        if (argc != 2)
            throw std::invalid_argument("Usage: merkle <file-with-one-txid-per-line>");

        std::ifstream input(argv[1]);
        if (!input)
            throw std::runtime_error("Could not open the txid file.");

        std::vector<hash_digest> leaves;
        for (std::string txid; std::getline(input, txid);)
        {
            if (!txid.empty() && txid.back() == '\r')
                txid.pop_back();
            leaves.push_back(decode_txid(txid));
        }

        const auto root = merkle_root(leaves);
        for (auto byte = root.rbegin(); byte != root.rend(); ++byte)
            std::cout << std::hex << std::setfill('0') << std::setw(2) << static_cast<unsigned>(*byte);
        std::cout << '\n';
    }
    catch (const std::exception& error)
    {
        std::cerr << "Error: " << error.what() << '\n';
        return 1;
    }
}
