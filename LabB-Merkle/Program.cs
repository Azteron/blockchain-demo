// Lab B — Merkle Ağacı
// 4 yapraklı ağaç + sortPairs + Charlie için proof üretim/doğrulama

using System.Text;
using Nethereum.Util;

var keccak = new Sha3Keccack();

static string Hex(byte[] b) => Convert.ToHexString(b).ToLower();

// ─── Case 1 — Yaprak hash'leri ──────────────────────────────────────
string[] data = { "alice", "bob", "charlie", "david" };
var leaves = new byte[data.Length][];

Console.WriteLine("=== Case 1 — Yaprak hash'leri ===");
for (int i = 0; i < data.Length; i++)
{
    leaves[i] = keccak.CalculateHash(Encoding.UTF8.GetBytes(data[i]));
    Console.WriteLine($"H{i + 1} (\"{data[i]}\"): 0x{Hex(leaves[i])}");
}

// ─── Helpers ────────────────────────────────────────────────────────
byte[] HashPair(byte[] left, byte[] right)
{
    var combined = new byte[64];
    Buffer.BlockCopy(left,  0, combined, 0,  32);
    Buffer.BlockCopy(right, 0, combined, 32, 32);
    return keccak.CalculateHash(combined);
}

// sortPairs versiyonu — OpenZeppelin uyumlu
byte[] HashPairSorted(byte[] a, byte[] b)
{
    int cmp = 0;
    for (int i = 0; i < 32; i++)
    {
        if (a[i] != b[i]) { cmp = a[i] - b[i]; break; }
    }
    var (left, right) = cmp <= 0 ? (a, b) : (b, a);
    return HashPair(left, right);
}

// ─── Case 2 — İç düğümler + root (sıralı) ──────────────────────────
var H12 = HashPair(leaves[0], leaves[1]);
var H34 = HashPair(leaves[2], leaves[3]);
var ROOT = HashPair(H12, H34);

Console.WriteLine("\n=== Case 2 — Root (sıralı pair) ===");
Console.WriteLine($"H12 : 0x{Hex(H12)}");
Console.WriteLine($"H34 : 0x{Hex(H34)}");
Console.WriteLine($"ROOT: 0x{Hex(ROOT)}");

// ─── Case 3 — sortPairs root ────────────────────────────────────────
var H12s = HashPairSorted(leaves[0], leaves[1]);
var H34s = HashPairSorted(leaves[2], leaves[3]);
var ROOTs = HashPairSorted(H12s, H34s);

Console.WriteLine("\n=== Case 3 — Root (sortPairs / OpenZeppelin) ===");
Console.WriteLine($"ROOT (sortPairs): 0x{Hex(ROOTs)}");

// ─── Case 4 — Charlie için proof ────────────────────────────────────
// Charlie = leaves[2]; kardeşleri: leaves[3] (yaprak), H12s (üst seviye)
var proof = new[]
{
    leaves[3],
    H12s,
};

Console.WriteLine("\n=== Case 4 — Charlie için proof (sortPairs) ===");
for (int i = 0; i < proof.Length; i++)
    Console.WriteLine($"  [{i}]: 0x{Hex(proof[i])}");
Console.WriteLine($"Proof boyutu: {proof.Length} hash (= log2(4))");

// ─── Case 5 — Proof doğrulama ───────────────────────────────────────
bool VerifyProof(byte[] leaf, byte[][] siblings, byte[] root)
{
    var computed = leaf;
    foreach (var s in siblings)
        computed = HashPairSorted(computed, s);
    if (computed.Length != root.Length) return false;
    for (int i = 0; i < computed.Length; i++)
        if (computed[i] != root[i]) return false;
    return true;
}

var charlieLeaf = keccak.CalculateHash(Encoding.UTF8.GetBytes("charlie"));
var ok = VerifyProof(charlieLeaf, proof, ROOTs);
Console.WriteLine("\n=== Case 5 — Doğrulama ===");
Console.WriteLine($"Charlie proof geçerli mi? {ok}");

// ─── Case 6 — Tampered yaprak ───────────────────────────────────────
var tampered = keccak.CalculateHash(Encoding.UTF8.GetBytes("charliee"));
var okTampered = VerifyProof(tampered, proof, ROOTs);
Console.WriteLine("\n=== Case 6 — Tampered yaprak ===");
Console.WriteLine($"Tampered (\"charliee\") proof geçerli mi? {okTampered}");

// ─── Bonus 2 — Yanlış proof ────────────────────────────────────────
var rng = new Random(42);
var brokenProof = new[] { new byte[32], proof[1] };
rng.NextBytes(brokenProof[0]);
var okBroken = VerifyProof(charlieLeaf, brokenProof, ROOTs);
Console.WriteLine("\n=== Bonus 2 — Yanlış proof ===");
Console.WriteLine($"Bozulmuş proof geçerli mi? {okBroken}");
