// Lab A — Hash Fonksiyonları (keccak256)
// READMENİN TÜM CASE'LERİ TEK PROGRAM'DA

using System.Diagnostics;
using System.Text;
using Nethereum.Util;

var keccak = new Sha3Keccack();

// ─── Adım 2 — İlk hash ──────────────────────────────────────────────
{
    var input = "Selam Dias!";
    var hash = keccak.CalculateHash(input);
    Console.WriteLine("=== Adım 2 — İlk hash ===");
    Console.WriteLine($"Input   : \"{input}\"");
    Console.WriteLine($"Hash    : 0x{hash}");
    Console.WriteLine($"Uzunluk : {hash.Length} hex ({hash.Length / 2} byte)\n");
}

// ─── Case 2 — Avalanche etkisi ──────────────────────────────────────
{
    var hashUpper = keccak.CalculateHash("Selam Dias!");
    var hashLower = keccak.CalculateHash("Selam dias!");
    Console.WriteLine("=== Case 2 — Avalanche etkisi ===");
    Console.WriteLine($"\"Selam Dias!\": 0x{hashUpper}");
    Console.WriteLine($"\"Selam dias!\": 0x{hashLower}");
    Console.WriteLine($"Aynı mı?     {hashUpper == hashLower}");

    var hello1 = keccak.CalculateHash("Hello");
    var hello2 = keccak.CalculateHash("hello");
    Console.WriteLine($"\"Hello\"      : 0x{hello1}");
    Console.WriteLine($"\"hello\"      : 0x{hello2}\n");
}

// ─── Case 3 — Determinism ───────────────────────────────────────────
{
    var input = "Test";
    var h1 = keccak.CalculateHash(input);
    var h2 = keccak.CalculateHash(input);
    var h3 = keccak.CalculateHash(input);
    Console.WriteLine("=== Case 3 — Determinism ===");
    Console.WriteLine($"1. çağrı: 0x{h1}");
    Console.WriteLine($"2. çağrı: 0x{h2}");
    Console.WriteLine($"3. çağrı: 0x{h3}");
    Console.WriteLine($"Hepsi aynı mı? {h1 == h2 && h2 == h3}\n");
}

// ─── Case 4 — Sabit boyutlu çıktı ───────────────────────────────────
{
    Console.WriteLine("=== Case 4 — Sabit boyutlu çıktı ===");
    string[] inputs =
    {
        "a",
        "Bu biraz daha uzun bir cümle.",
        new string('X', 1000),
        new string('Y', 100_000),
    };
    foreach (var input in inputs)
    {
        var display = input.Length > 30
            ? $"\"{input[..20]}...\" ({input.Length} karakter)"
            : $"\"{input}\"";
        var hash = keccak.CalculateHash(input);
        Console.WriteLine($"{display,-55} -> {hash.Length / 2} byte hash");
    }
    Console.WriteLine();
}

// ─── Case 5 — Hash ≠ şifreleme ──────────────────────────────────────
{
    var secret = "GizliSifre123";
    var hash = keccak.CalculateHash(secret);
    Console.WriteLine("=== Case 5 — Hash ≠ şifreleme ===");
    Console.WriteLine($"Gizli mesaj: \"{secret}\"");
    Console.WriteLine($"Hash       : 0x{hash}");
    Console.WriteLine("→ Bu hash'ten geri dönülemez: 2^256 ≈ 1.16e77 deneme.");
    Console.WriteLine("  Evren yaşı kadar süre çalışsa bile bulunamaz.\n");
}

// ─── Bonus 1 — Keccak vs NIST SHA-3 ────────────────────────────────
{
    var input = "Hello";
    var ethHash = keccak.CalculateHash(input);

    string nistHash;
    try
    {
        using var sha3 = System.Security.Cryptography.SHA3_256.Create();
        var nistBytes = sha3.ComputeHash(Encoding.UTF8.GetBytes(input));
        nistHash = Convert.ToHexString(nistBytes).ToLower();
    }
    catch (PlatformNotSupportedException)
    {
        nistHash = "(bu platformda SHA3_256 desteklenmiyor)";
    }

    Console.WriteLine("=== Bonus 1 — Keccak256 vs NIST SHA-3 ===");
    Console.WriteLine($"Keccak256 : 0x{ethHash}");
    Console.WriteLine($"NIST SHA-3: 0x{nistHash}");
    Console.WriteLine("→ İki algoritma farklı padding kullanır; aynı input → farklı çıktı.\n");
}

// ─── Bonus 3 — Hash hızı testi ─────────────────────────────────────
{
    var bigData = new string('X', 1_000_000); // 1 MB
    var sw = Stopwatch.StartNew();
    var hash = keccak.CalculateHash(bigData);
    sw.Stop();
    Console.WriteLine("=== Bonus 3 — Hash hızı ===");
    Console.WriteLine($"1 MB keccak256: {sw.ElapsedMilliseconds} ms");
    Console.WriteLine($"Hash başı: 0x{hash[..20]}...\n");
}

// ─── Case 6 — Etkileşimli ───────────────────────────────────────────
Console.Write("=== Case 6 — Kendi mesajını hashle (boş bırakırsan çıkar): ");
var userInput = Console.ReadLine();
if (!string.IsNullOrEmpty(userInput))
{
    var hash = keccak.CalculateHash(userInput);
    Console.WriteLine($"Mesajın: \"{userInput}\"");
    Console.WriteLine($"Hash   : 0x{hash}");
}
