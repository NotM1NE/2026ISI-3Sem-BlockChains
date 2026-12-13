#include <bitcoin/system/hash/functions.hpp>

#include <algorithm>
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
using std::cout;
using std::endl;
using std::ifstream;
using std::string;
using std::vector;

hash_digest decode_txid(const string &hex)
{
    hash_digest bytes{}; // array<uint8_t, 32> bytes{};

    if (hex.size() != 64)
        throw std::invalid_argument("Each txid must contain exactly 64 hexadecimal characters.");

    for (size_t i = 0; i < bytes.size(); ++i)
    {
        string pair = hex.substr(i * 2, 2); // one byte
        unsigned value = 0;

        // DEBUG
        // cout << "pair.data: " << pair.data() << " ";
        // cout << "pair.size: " << pair.size() << endl;

        const char *start = pair.data();
        const char *end = start + 2;

        auto result = std::from_chars(start, end, value, 16);

        if (result.ec != std::errc{} || result.ptr != end)
            throw std::invalid_argument("A txid contains non-hexadecimal characters.");

        bytes[i] = static_cast<std::uint8_t>(value);

        // cout << "Byte result: " << std::hex << value << std::dec << endl;
        // cout << "-----------" << endl;
    }

    // convert tranactionId from display order to bitcoins byte order for merkle
    std::reverse(bytes.begin(), bytes.end());
    return bytes;
}

hash_digest merkle_root(vector<hash_digest> level)
{
    if (level.empty())
        throw std::invalid_argument("A Bitcoin block requires at least one transaction.");

    while (level.size() > 1)
    {
        if (level.size() % 2 != 0)         // if [ A ]  [ B ]  [ C ]
            level.push_back(level.back()); //[ A ]  [ B ]  [ C ]  [ C ]

        vector<hash_digest> next_level;

        for (size_t i = 0; i < level.size(); i += 2)
        {
            const auto &left = level[i];
            const auto &right = level[i + 1];

            hash_digest pair_hash = bitcoin_hash(left, right); // sujungiam
            next_level.push_back(pair_hash);
        }

        level.swap(next_level);
    }

    return level.front();
}

int main(int argc, char *argv[])
{
    try
    {
        if (argc != 2)
            throw std::invalid_argument("Usage: merkle <file-with-one-txid-per-line>");

        ifstream input(argv[1]);

        if (!input)
            throw std::runtime_error("Could not open the txid file.");

        vector<hash_digest> transaction_ids;
        string transactionId;

        while (input >> transactionId)
        {
            auto decoded_txid = decode_txid(transactionId);
            transaction_ids.push_back(decoded_txid);
        }

        const auto root = merkle_root(transaction_ids);

        cout << "Markle hash: ";
        for (auto byte = root.rbegin(); byte != root.rend(); ++byte)
            cout << std::hex << std::setfill('0') << std::setw(2) << static_cast<unsigned>(*byte);
        cout << '\n';
    }
    catch (const std::exception &error)
    {
        std::cerr << "Error: " << error.what() << '\n';
        return 1;
    }
}
