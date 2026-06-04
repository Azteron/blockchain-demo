// Lab C — ECDSA & Dijital İmza
// Key pair üret + EIP-191 imzala + ecrecover + tampering testleri + replay/chainId

using Nethereum.Signer;

// ─── Case 1 — Cüzdan oluştur ────────────────────────────────────────
var key = EthECKey.GenerateKey();
var privateKey = key.GetPrivateKey();
var publicKey  = key.GetPubKey();
var address    = key.GetPublicAddress();

Console.WriteLine("=== Case 1 — Key pair ===");
Console.WriteLine($"Private key: {privateKey}");
Console.WriteLine($"Public key : 0x{Convert.ToHexString(publicKey).ToLower()}");
Console.WriteLine($"Adres      : {address}");
Console.WriteLine($"Adres uzunluğu: {(address.Length - 2) / 2} byte\n");

// ─── Case 2 — Mesaj imzala (EIP-191) ────────────────────────────────
var signer = new EthereumMessageSigner();
var message = "Dias Tokenization PoC - 2026";
var signature = signer.EncodeUTF8AndSign(message, key);

Console.WriteLine("=== Case 2 — İmza (EIP-191) ===");
Console.WriteLine($"Mesaj: \"{message}\"");
Console.WriteLine($"İmza : {signature}");
Console.WriteLine($"İmza boyutu: {(signature.Length - 2) / 2} byte (r + s + v)\n");

// ─── Case 3 — ecrecover ─────────────────────────────────────────────
var recovered = signer.EncodeUTF8AndEcRecover(message, signature);
Console.WriteLine("=== Case 3 — ecrecover ===");
Console.WriteLine($"İmzalayan: {address}");
Console.WriteLine($"Recovered: {recovered}");
Console.WriteLine($"Eşleşti? {string.Equals(recovered, address, StringComparison.OrdinalIgnoreCase)}\n");

// ─── Case 4 — Tampered mesaj ────────────────────────────────────────
var tamperedMsg = "Dias Tokenization PoC - 2025";
var recFromTampered = signer.EncodeUTF8AndEcRecover(tamperedMsg, signature);
Console.WriteLine("=== Case 4 — Tampered mesaj ===");
Console.WriteLine($"Orijinal mesaj: \"{message}\"");
Console.WriteLine($"Tampered mesaj: \"{tamperedMsg}\"");
Console.WriteLine($"Orijinal için recovered: {address}");
Console.WriteLine($"Tampered için recovered: {recFromTampered}");
Console.WriteLine($"Aynı adres? {string.Equals(recFromTampered, address, StringComparison.OrdinalIgnoreCase)}\n");

// ─── Case 5 — Tampered imza ─────────────────────────────────────────
char lastChar = signature[^1];
char newChar  = lastChar == 'f' ? '0' : (char)(lastChar + 1);
var tamperedSig = signature[..^1] + newChar;

Console.WriteLine("=== Case 5 — Tampered imza ===");
Console.WriteLine($"Orijinal son hex: {lastChar}");
Console.WriteLine($"Tampered son hex: {newChar}");
try
{
    var recFromTamperedSig = signer.EncodeUTF8AndEcRecover(message, tamperedSig);
    Console.WriteLine($"Tampered imzadan recovered: {recFromTamperedSig}");
    Console.WriteLine($"Aynı adres? {string.Equals(recFromTamperedSig, address, StringComparison.OrdinalIgnoreCase)}\n");
}
catch (Exception ex)
{
    Console.WriteLine($"Hata (bazı imza varyantları matematiksel olarak geçersiz): {ex.Message}\n");
}

// ─── Case 6 — Replay attack + chainId ───────────────────────────────
Console.WriteLine("=== Case 6 — Replay attack ve chainId ===");

var insecureMsg = "Transfer 100 USDC to 0xABC";
var insecureSig = signer.EncodeUTF8AndSign(insecureMsg, key);
Console.WriteLine("❌ VULNERABLE (chainId yok):");
Console.WriteLine($"   Mesaj: \"{insecureMsg}\"");
Console.WriteLine($"   İmza : {insecureSig}");
Console.WriteLine("   → Tüm EVM zincirlerinde replay edilebilir.\n");

int chainId = 1;
long nonce = 42;
var secureMsg = $"Transfer 100 USDC to 0xABC|chainId:{chainId}|nonce:{nonce}";
var secureSig = signer.EncodeUTF8AndSign(secureMsg, key);
Console.WriteLine("✅ GÜVENLİ (chainId + nonce):");
Console.WriteLine($"   Mesaj: \"{secureMsg}\"");
Console.WriteLine($"   İmza : {secureSig}");
Console.WriteLine("   → Sadece mainnet (chainId=1) + nonce=42 için geçerli.");
