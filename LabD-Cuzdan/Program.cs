// Lab D — Cüzdan, Mnemonic & HD Wallet
// BIP-39 + BIP-44 + xpub/xpriv akışı (NBitcoin + Nethereum.HdWallet)

using NBitcoin;
using Nethereum.HdWallet;
using Nethereum.Util;

// ─── Case 1 — Rastgele mnemonic ────────────────────────────────────
var randomMnemonic = new Mnemonic(Wordlist.English, WordCount.Twelve);
Console.WriteLine("=== Case 1 — Rastgele mnemonic ===");
Console.WriteLine($"Mnemonic: {randomMnemonic}");
Console.WriteLine($"Kelime sayısı: {randomMnemonic.Words.Length}\n");

// ─── Case 2 — Test mnemonic ────────────────────────────────────────
const string testMnemonic =
    "abandon abandon abandon abandon abandon abandon " +
    "abandon abandon abandon abandon abandon about";

var wallet = new Wallet(testMnemonic, seedPassword: null);
var acc0 = wallet.GetAccount(0);
Console.WriteLine("=== Case 2 — Test mnemonic ===");
Console.WriteLine($"Mnemonic: {testMnemonic}");
Console.WriteLine($"İlk hesap (m/44'/60'/0'/0/0):");
Console.WriteLine($"  Adres      : {acc0.Address}");
Console.WriteLine($"  Private key: {acc0.PrivateKey}\n");
// Beklenen adres: 0x9858EfFD232B4033E47d90003D41EC34EcaEda94

// ─── Case 3 — BIP-44 çoklu adres ───────────────────────────────────
Console.WriteLine("=== Case 3 — BIP-44 çoklu adres ===");
Console.WriteLine($"{"Path",-25} {"Adres"}");
Console.WriteLine(new string('-', 70));
for (int i = 0; i < 5; i++)
{
    var account = wallet.GetAccount(i);
    Console.WriteLine($"m/44'/60'/0'/0/{i,-10} {account.Address}");
}
Console.WriteLine();

// ─── Case 4 — Determinism testi ────────────────────────────────────
var w1 = new Wallet(testMnemonic, seedPassword: null);
var w2 = new Wallet(testMnemonic, seedPassword: null);
Console.WriteLine("=== Case 4 — Determinism ===");
Console.WriteLine($"Wallet 1 adres: {w1.GetAccount(0).Address}");
Console.WriteLine($"Wallet 2 adres: {w2.GetAccount(0).Address}");
Console.WriteLine($"Aynı mı? {string.Equals(w1.GetAccount(0).Address, w2.GetAccount(0).Address, StringComparison.OrdinalIgnoreCase)}\n");

// ─── Case 5 — Mnemonic → key tam akış ──────────────────────────────
var nbMnemonic = new Mnemonic(testMnemonic);
var seed = nbMnemonic.DeriveSeed();
Console.WriteLine("=== Case 5 — Manuel BIP-32 türetme ===");
Console.WriteLine($"1. Seed (64 byte): 0x{Convert.ToHexString(seed).ToLower()[..40]}...");

var masterKey = ExtKey.CreateFromSeed(seed);
Console.WriteLine($"2. Master priv key: 0x{Convert.ToHexString(masterKey.PrivateKey.ToBytes()).ToLower()}");
Console.WriteLine($"   Master chain code: 0x{Convert.ToHexString(masterKey.ChainCode).ToLower()[..40]}...");

var accountKey = masterKey.Derive(new KeyPath("44'/60'/0'/0/0"));
Console.WriteLine($"3. m/44'/60'/0'/0/0 priv: 0x{Convert.ToHexString(accountKey.PrivateKey.ToBytes()).ToLower()}");
Console.WriteLine($"   Nethereum.Wallet adresi: {wallet.GetAccount(0).Address}\n");

// ─── Case 6 — xpub vs xpriv ────────────────────────────────────────
Console.WriteLine("=== Case 6 — xpub vs xpriv (watch-only) ===");
var accountLevel = masterKey.Derive(new KeyPath("44'/60'/0'"));
var xpub = accountLevel.Neuter().ToString(Network.Main);
Console.WriteLine($"Cold side — Account-level xpub:");
Console.WriteLine($"  {xpub}\n");

var xpubReceived = ExtPubKey.Parse(xpub, Network.Main);
var keccak = new Sha3Keccack();

Console.WriteLine("Hot side — xpub'tan adres üretiyor:");
for (uint i = 0; i < 3; i++)
{
    var childPub = xpubReceived.Derive(0).Derive(i);
    // 0x04 prefix'i çıkar (uncompressed marker) → keccak256 → son 20 byte
    var pubKeyBytes = childPub.PubKey.Decompress().ToBytes()[1..];
    var addressBytes = keccak.CalculateHash(pubKeyBytes)[12..];
    var addr = "0x" + Convert.ToHexString(addressBytes).ToLower();
    Console.WriteLine($"  m/44'/60'/0'/0/{i}: {addr}");
}

Console.WriteLine("\nKarşılaştırma (Nethereum.Wallet):");
for (int i = 0; i < 3; i++)
    Console.WriteLine($"  m/44'/60'/0'/0/{i}: {wallet.GetAccount(i).Address}");

Console.WriteLine("\n→ xpub adres üretir, AMA imzalayamaz (private key yok).");

// ─── Bonus 1 — Hardened türetme xpub'la başarısız ──────────────────
Console.WriteLine("\n=== Bonus 1 — Hardened türetme xpub'tan ===");
try
{
    var hardened = xpubReceived.Derive(0x80000001U);
    Console.WriteLine("Hardened türetildi (olmamalı!)");
    _ = hardened;
}
catch (Exception ex)
{
    Console.WriteLine($"Beklenen hata: {ex.GetType().Name}");
    Console.WriteLine($"  ({ex.Message})");
    Console.WriteLine("→ xpub'la hardened child türetilemez — bu kasıtlı güvenlik bariyeri.");
}
