// Lab E — Blockchain Anatomisi
// RLP encoding + keccak256 ile gerçek block hash hesaplama

using System.Text;
using Nethereum.Hex.HexConvertors.Extensions;
using Nethereum.RLP;
using Nethereum.Util;

var chain = new List<Block>();

// ─── Case 1 + 2 — Genesis blok ──────────────────────────────────────
var baseTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

var genesis = new Block
{
    Number     = 0,
    ParentHash = new byte[32],
    Timestamp  = baseTime,
    Transactions = new List<string> { "Genesis block" }
};
genesis.Hash = genesis.CalculateHash();
chain.Add(genesis);

Console.WriteLine("=== Case 1 + 2 — Genesis blok ===");
Console.WriteLine($"  Number: {genesis.Number}");
Console.WriteLine($"  Parent: {genesis.ParentHashHex()}");
Console.WriteLine($"  Hash  : {genesis.HashHex()}");
Console.WriteLine($"  Hash uzunluğu: {genesis.Hash.Length} byte\n");

// ─── Case 3 — 5 bloklu zincir ───────────────────────────────────────
var sampleTxs = new[]
{
    new List<string> { "Ali->Beren 10 ETH", "Cem->Defne 5 ETH" },
    new List<string> { "Ege->Fatma 3 ETH" },
    new List<string> { "Gül->Hakan 7 ETH", "Iclal->Jale 2 ETH", "Kemal->Leyla 1 ETH" },
    new List<string> { "Mete->Naz 4 ETH" }
};

foreach (var txs in sampleTxs)
{
    var prev = chain[^1];
    var b = new Block
    {
        Number       = prev.Number + 1,
        ParentHash   = prev.Hash,
        Timestamp    = prev.Timestamp + 12,
        Transactions = txs
    };
    b.Hash = b.CalculateHash();
    chain.Add(b);
}

Console.WriteLine("=== Case 3 — 5 bloklu zincir ===");
foreach (var b in chain)
{
    Console.WriteLine($"Block #{b.Number}");
    Console.WriteLine($"  Parent: {b.ParentHashHex()[..18]}...");
    Console.WriteLine($"  Hash  : {b.HashHex()[..18]}...");
    Console.WriteLine($"  TXs   : {b.Transactions.Count} adet");
}
Console.WriteLine();

// ─── Case 4 — Zincir doğrulama ──────────────────────────────────────
bool ValidateChain(List<Block> ch)
{
    for (int i = 0; i < ch.Count; i++)
    {
        var recalculated = ch[i].CalculateHash();
        if (!recalculated.SequenceEqual(ch[i].Hash))
        {
            Console.WriteLine($"  ❌ Block {i}: hash uyumsuz!");
            return false;
        }
        if (i > 0 && !ch[i].ParentHash.SequenceEqual(ch[i - 1].Hash))
        {
            Console.WriteLine($"  ❌ Block {i}: parent link kopuk!");
            return false;
        }
    }
    return true;
}

Console.WriteLine("=== Case 4 — Zincir doğrulama ===");
Console.WriteLine(ValidateChain(chain)
    ? "✅ Zincir geçerli."
    : "❌ Zincir geçersiz!");
Console.WriteLine();

// ─── Case 5 — Tampering ─────────────────────────────────────────────
Console.WriteLine("=== Case 5 — Tampering ===");
Console.WriteLine("Block 2'deki TX'i değiştir (hash güncelleme yok):\n");
chain[2].Transactions[0] = "Ege->Saldırgan 3 ETH";

var recalc2 = chain[2].CalculateHash();
Console.WriteLine($"Block 2 ESKİ hash: 0x{chain[2].Hash.ToHex()[..16]}...");
Console.WriteLine($"Block 2 YENİ hash: 0x{recalc2.ToHex()[..16]}...");
Console.WriteLine($"Eşleşiyor mu? {chain[2].Hash.SequenceEqual(recalc2)}\n");

Console.WriteLine("Zincir doğrulama:");
bool valid = ValidateChain(chain);
Console.WriteLine(valid ? "Geçerli (beklenmez)" : "Geçersiz (beklenen — tampering yakalandı)");

// Senaryo 2: hash'i de güncelle
Console.WriteLine("\nAkıllı saldırgan hash'i de günceller:");
chain[2].Hash = chain[2].CalculateHash();
Console.WriteLine($"Block 2 yeni hash : 0x{chain[2].Hash.ToHex()[..16]}...");
Console.WriteLine($"Block 3 parentHash: 0x{chain[3].ParentHash.ToHex()[..16]}...");
Console.WriteLine($"Eşleşiyor mu? {chain[2].Hash.SequenceEqual(chain[3].ParentHash)}");
Console.WriteLine("→ Block 3 hâlâ ESKİ Block 2 hash'ini parent olarak tutuyor. Zincir hâlâ kopuk.\n");

Console.WriteLine("Tekrar zincir doğrulama:");
valid = ValidateChain(chain);
Console.WriteLine(valid ? "Geçerli" : "Geçersiz — append-only güvenliği işliyor.");

// ─── Tip definitions ───────────────────────────────────────────────
public class Block
{
    public int Number { get; set; }
    public byte[] ParentHash { get; set; } = new byte[32];
    public long Timestamp { get; set; }
    public List<string> Transactions { get; set; } = new();
    public byte[] Hash { get; set; } = new byte[32];

    public byte[] CalculateHash()
    {
        var rlpEncoded = RLP.EncodeList(
            RLP.EncodeElement(BitConverter.GetBytes(Number)),
            RLP.EncodeElement(ParentHash),
            RLP.EncodeElement(BitConverter.GetBytes(Timestamp)),
            RLP.EncodeList(
                Transactions
                    .Select(tx => RLP.EncodeElement(Encoding.UTF8.GetBytes(tx)))
                    .ToArray()
            )
        );
        return new Sha3Keccack().CalculateHash(rlpEncoded);
    }

    public string HashHex()       => "0x" + Hash.ToHex();
    public string ParentHashHex() => "0x" + ParentHash.ToHex();
}

public static class ByteExtensions
{
    public static string ToHex(this byte[] bytes) =>
        Convert.ToHexString(bytes).ToLower();
}
