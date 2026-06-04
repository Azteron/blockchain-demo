# Lab — ECDSA & Dijital İmza

Bu lab'de Ethereum'un kimlik doğrulama sisteminin temeli olan **ECDSA** dijital imzasını kullanacaksın. Bir cüzdan oluşturup mesaj imzalayacak, başkasının imzasından adresini geri çıkartacak (**ecrecover**) ve tampered mesajın imza doğrulamasını nasıl başarısız hale getirdiğini göreceksin.

Bittiğinde şu soruları cevaplayabileceksin:

- ECDSA imzası neden 65 byte? `r`, `s`, `v` neyi temsil eder?
- `ecrecover` ne yapar — niye public key'i bilmemize gerek yok?
- **EIP-191 prefix** niye var, mesaj'ın TX olarak yorumlanmasını nasıl engeller?
- Tampered mesajda imza geçersiz olur — niye?
- Replay attack nedir, `chainId` neyi çözer?

---

## İçindekiler

- [Önkoşullar](#önkoşullar)
- [Adım 0 — Yeni proje oluştur](#adım-0--yeni-proje-oluştur)
- [Adım 1 — Nethereum paketlerini yükle](#adım-1--nethereum-paketlerini-yükle)
- [Case 1 — Cüzdan oluştur (key pair)](#case-1--cüzdan-oluştur-key-pair)
- [Case 2 — Mesaj imzala (EIP-191)](#case-2--mesaj-imzala-eip-191)
- [Case 3 — ecrecover ile imzalayanı bul](#case-3--ecrecover-ile-imzalayanı-bul)
- [Case 4 — Tampered mesaj testi](#case-4--tampered-mesaj-testi)
- [Case 5 — Tampered imza testi](#case-5--tampered-imza-testi)
- [Case 6 — Replay attack ve chainId](#case-6--replay-attack-ve-chainid)
- [Tartışma soruları](#tartışma-soruları)
- [Kapanış kontrol listesi](#kapanış-kontrol-listesi)

---

## Önkoşullar

| Gereksinim | Kontrol komutu |
|---|---|
| **.NET SDK** | `dotnet --version` |
| Hash + Merkle lab'lerini tamamlamış olmak | — |

---

## Adım 0 — Yeni proje oluştur

```bash
mkdir ecdsa-lab
cd ecdsa-lab
dotnet new console -n EcdsaLab
cd EcdsaLab
```

---

## Adım 1 — Nethereum paketlerini yükle

```bash
dotnet add package Nethereum.Signer
dotnet add package Nethereum.Util
```

- `Nethereum.Signer` — ECDSA imzalama / doğrulama
- `Nethereum.Util` — keccak256 (önceki lab'lerden tanıdık)

---

## Case 1 — Cüzdan oluştur (key pair)

### 🎯 Amaç

Bir private key + public key + adres üçlüsü üretmek.

### 💡 Kavram

Ethereum'da kimlik 3 katmandan oluşur:

```
Private key (256 bit rastgele sayı)
       ↓ ECDSA secp256k1
Public key (512 bit eğri noktası)
       ↓ keccak256, son 20 byte
Address (160 bit / 20 byte)
```

**Private key** = imzalama yetkisi (gizli).
**Public key** = imzayı doğrulama (paylaşılabilir, ama Ethereum'da TX'ten sonra zaten açığa çıkar).
**Address** = "kimsin" sorusunun blockchain'deki cevabı.

### 💻 Kod

`Program.cs`:

```csharp
using Nethereum.Signer;

// Yeni cüzdan oluştur (rastgele private key)
var key = EthECKey.GenerateKey();

var privateKey = key.GetPrivateKey();
var publicKey  = key.GetPubKey();
var address    = key.GetPublicAddress();

Console.WriteLine($"Private key: {privateKey}");
Console.WriteLine($"Public key:  0x{Convert.ToHexString(publicKey).ToLower()}");
Console.WriteLine($"Address:     {address}");
Console.WriteLine($"\nAdres uzunluğu: {address.Length - 2} hex karakter ({(address.Length - 2) / 2} byte)");
```

### 📊 Beklenen çıktı

```
Private key: 0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80
Public key:  0x04...
Address:     0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266

Adres uzunluğu: 40 hex karakter (20 byte)
```

> Her çalıştırmada **farklı** private key üretilir (rastgele).

### 💡 Anahtar mesaj

> "**Private key tek başına evrendir — sen.**" Bu 32 byte'ı bilen herkes seninle aynı yetkiye sahip. Bu yüzden cüzdan güvenliği bu key'in nasıl saklandığıyla başlar ve biter.

### 📝 Not

`EthECKey.GenerateKey()` cryptographically secure RNG kullanır (OS'in `/dev/urandom` veya Windows'ta `BCryptGenRandom`). Üretim sisteminde **asla** kendi random üretme — kütüphanenin RNG'sine güven.

---

## Case 2 — Mesaj imzala (EIP-191)

### 🎯 Amaç

Bir mesajı ECDSA ile imzalayıp **65 byte** imza üretmek.

### 💡 Kavram

İmza üretimi:

```
1. Mesajı hash'le (EIP-191 prefix ile):
   prefix = "\x19Ethereum Signed Message:\n" + len(message)
   hash = keccak256(prefix + message)

2. Hash'i private key ile imzala:
   (r, s, v) = ECDSA_sign(hash, private_key)

3. r (32 byte) + s (32 byte) + v (1 byte) = 65 byte imza
```

**Niye prefix?** Tek bir özel byte (`\x19`) bir TX'in RLP encoding'inde **asla** bulunmaz. Bu yüzden imzalanan mesaj bir TX olarak yorumlanamaz — saldırgan seni "TX imzaladım" gibi kandıramaz.

### 💻 Kod

```csharp
using Nethereum.Signer;

// Önce key oluştur
var key = EthECKey.GenerateKey();
Console.WriteLine($"İmzalayan adres: {key.GetPublicAddress()}");

// Mesajı imzala (EIP-191 prefix otomatik eklenir)
var signer = new EthereumMessageSigner();
var message = "Dias Tokenization PoC - 2026";

var signature = signer.EncodeUTF8AndSign(message, key);

Console.WriteLine($"\nMesaj: \"{message}\"");
Console.WriteLine($"İmza:  {signature}");
Console.WriteLine($"\nİmza uzunluğu: {signature.Length - 2} hex karakter ({(signature.Length - 2) / 2} byte)");
```

### 📊 Beklenen çıktı

```
İmzalayan adres: 0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266

Mesaj: "Dias Tokenization PoC - 2026"
İmza:  0x1c37e0fa7a8e2bc4...c2f9c14b

İmza uzunluğu: 130 hex karakter (65 byte)
```

### 💡 Anahtar mesaj

> "**İmza = r + s + v — toplam 65 byte.**" `r` ve `s` matematiksel imza değerleri, `v` ise public key recovery için "hangi iki olası key'in doğru olduğu" bilgisi. Bu `v` byte'ı Ethereum'a özel — ecrecover'ı mümkün kılan trick.

### 📝 Not

`EncodeUTF8AndSign` arka planda **EIP-191 prefix**'i otomatik ekler:
```
imzalanan_hash = keccak256("\x19Ethereum Signed Message:\n" + length + message)
```

Manuel imzalamak istersen `Sign(byte[] hash, key)` kullanabilirsin — ama prefix'i kendin koymalısın.

---

## Case 3 — ecrecover ile imzalayanı bul

### 🎯 Amaç

Sadece **mesaj + imza** kullanarak (public key'i hiç bilmeden) imzalayan adresi hesaplamak.

### 💡 Kavram

ECDSA imzasının sihirli özelliği: `(r, s, v)`'den public key matematiksel olarak **kurtarılabilir** (recovery). Public key'den de adres çıkarılır.

Bu yüzden Ethereum TX'lerinde **`from` field'ı yok** — imzadan kurtarılır:

```
ecrecover(message, signature) → public_key → address
```

Solidity'de bu işlem `ecrecover(hash, v, r, s)` precompile'ı ile yapılır (adres `0x01`'de yaşar — bedavaya yakın gas).

### 💻 Kod

Case 2'nin kodunun altına ekle:

```csharp
// İmzadan adresi geri çıkar
var recoveredAddress = signer.EncodeUTF8AndEcRecover(message, signature);

Console.WriteLine($"\nİmzalayan adres:  {key.GetPublicAddress()}");
Console.WriteLine($"Recovered adres:  {recoveredAddress}");
Console.WriteLine($"Eşleşti mi? {string.Equals(recoveredAddress, key.GetPublicAddress(), StringComparison.OrdinalIgnoreCase)}");
```

### 📊 Beklenen çıktı

```
İmzalayan adres:  0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266
Recovered adres:  0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266
Eşleşti mi? True
```

### 💡 Anahtar mesaj

> "**İmza + mesaj → adres, public key gerekmez.**" Bu Ethereum'a özel özellik permit, meta-TX, NFT order, DAO oylama gibi off-chain imzalama desenlerinin temeli. Kullanıcı önceden imzalar → backend doğrular → sonra TX gönderir.

### 📝 Not

`string.Equals(..., StringComparison.OrdinalIgnoreCase)` kullanıyoruz çünkü Ethereum adresleri **mixed-case** (EIP-55 checksum) gösterilir ama büyük/küçük harf önemli değil. Sadece hex karakterler önemli.

---

## Case 4 — Tampered mesaj testi

### 🎯 Amaç

Mesajın **tek harfi** değişse ecrecover'ın farklı (geçersiz) bir adres ürettiğini görmek.

### 💻 Kod

```csharp
// Aynı imzayı kullan, AMA farklı bir mesajla doğrulamaya çalış
var tamperedMessage = "Dias Tokenization PoC - 2025";  // 2026 -> 2025 (1 karakter)

var recoveredFromTampered = signer.EncodeUTF8AndEcRecover(tamperedMessage, signature);

Console.WriteLine($"\nOrijinal mesaj:  \"{message}\"");
Console.WriteLine($"Tampered mesaj: \"{tamperedMessage}\"");
Console.WriteLine($"\nOrijinal imza için recovered: {key.GetPublicAddress()}");
Console.WriteLine($"Tampered için recovered:      {recoveredFromTampered}");
Console.WriteLine($"\nAynı adres mi? {string.Equals(recoveredFromTampered, key.GetPublicAddress(), StringComparison.OrdinalIgnoreCase)}");
```

### 📊 Beklenen çıktı

```
Orijinal mesaj:  "Dias Tokenization PoC - 2026"
Tampered mesaj: "Dias Tokenization PoC - 2025"

Orijinal imza için recovered: 0xf39Fd6e51aad88F6F4ce6aB8827279cffFb92266
Tampered için recovered:      0xA1B2C3D4...  (rastgele bir adres)

Aynı adres mi? False
```

### 💡 Anahtar mesaj

> "**Tampered mesaj → farklı bir adres çıkıyor.**" ecrecover matematiksel olarak hep **bir adres** üretir — ama tampered mesajda o adres orijinal imzalayan **değil**, rastgele bir adres. Gerçek bir cüzdana ait olma olasılığı 1/2¹⁶⁰ — pratik olarak sıfır.

### 📝 Not

Çıkan "rastgele adres" tamamen geçerli bir Ethereum adresi gibi görünür — formatı doğru. Ama hiçbir kullanıcıya ait değil, balance'ı boş, kontrolü yok. Saldırgan bu adres üzerinden hiçbir şey yapamaz.

---

## Case 5 — Tampered imza testi

### 🎯 Amaç

İmzanın **bir karakteri** değişse ecrecover sonucu değiştiğini görmek.

### 💻 Kod

```csharp
// İmzanın son karakterini değiştir (1 hex karakter = 4 bit)
var lastChar = signature[signature.Length - 1];
var newChar = lastChar == 'f' ? '0' : (char)(lastChar + 1);
var tamperedSignature = signature.Substring(0, signature.Length - 1) + newChar;

Console.WriteLine($"Orijinal imza son karakter: {lastChar}");
Console.WriteLine($"Tampered imza son karakter: {newChar}");

try
{
    var recoveredFromTamperedSig = signer.EncodeUTF8AndEcRecover(message, tamperedSignature);
    Console.WriteLine($"\nTampered imzadan recovered: {recoveredFromTamperedSig}");
    Console.WriteLine($"Aynı adres mi? {string.Equals(recoveredFromTamperedSig, key.GetPublicAddress(), StringComparison.OrdinalIgnoreCase)}");
}
catch (Exception ex)
{
    Console.WriteLine($"\nHata: {ex.Message}");
    Console.WriteLine("(Bazı imza varyantları matematiksel olarak geçersiz — ecrecover hata fırlatabilir)");
}
```

### 📊 Beklenen çıktı

```
Orijinal imza son karakter: b
Tampered imza son karakter: c

Tampered imzadan recovered: 0xX1Y2Z3...
Aynı adres mi? False
```

### 💡 Anahtar mesaj

> "**İmza bütünlük garantili.**" 130 hex karakterlik imzada **tek hex karakter** değişse sonuç farklı. Bu yüzden imza ya tam doğru kabul edilir ya tamamen reddedilir — kısmi geçerlilik yok.

---

## Case 6 — Replay attack ve chainId

### 🎯 Amaç

Aynı imzayı **başka bir zincirde** veya **başka bir TX olarak** tekrar kullanmanın (replay attack) tehlikesini görmek.

### 💡 Kavram

**Replay attack** = "Aynı imzayı farklı bir yerde tekrar oynatmak." Örnek:

1. Sen Ethereum mainnet'te 1 ETH gönderdin (imza X üretildi)
2. Saldırgan imza X'i alıp **Polygon**'da çağırırsa? Polygon Ethereum ile aynı adres + nonce kullanır → para **iki kere** gitmiş olabilirdi
3. `chainId` (EIP-155) bunu engeller — imzanın içine chainId dahil edilir → farklı zincirde çalışmaz

Mesaj imzalama için: imzalanan mesaja **chainId + nonce** ekle ki tek seferlik olsun.

### 💻 Kod

```csharp
using Nethereum.Signer;

var key = EthECKey.GenerateKey();
var signer = new EthereumMessageSigner();

// Senaryo 1 — chainId YOK (vulnerable)
var insecureMessage = "Transfer 100 USDC to 0xABC";
var insecureSignature = signer.EncodeUTF8AndSign(insecureMessage, key);

Console.WriteLine("❌ VULNERABLE: chainId olmadan imzalama");
Console.WriteLine($"Mesaj: \"{insecureMessage}\"");
Console.WriteLine($"İmza:  {insecureSignature}");
Console.WriteLine("→ Saldırgan bu imzayı Ethereum, Polygon, BSC, vs. tüm EVM zincirlerinde tekrar oynayabilir");

// Senaryo 2 — chainId VAR + nonce (güvenli)
int chainId = 1;        // 1 = Ethereum mainnet, 137 = Polygon, 11155111 = Sepolia
long nonce = 42;        // Her TX'te artar, replay'i engeller
string action = "Transfer 100 USDC to 0xABC";

var secureMessage = $"{action}|chainId:{chainId}|nonce:{nonce}";
var secureSignature = signer.EncodeUTF8AndSign(secureMessage, key);

Console.WriteLine("\n✅ GÜVENLİ: chainId + nonce ile imzalama");
Console.WriteLine($"Mesaj: \"{secureMessage}\"");
Console.WriteLine($"İmza:  {secureSignature}");
Console.WriteLine("→ Bu imza sadece chainId=1 (mainnet) ve nonce=42 için geçerli — başka yerde çalışmaz");
```

### 📊 Beklenen çıktı

```
❌ VULNERABLE: chainId olmadan imzalama
Mesaj: "Transfer 100 USDC to 0xABC"
İmza:  0x1c37e0fa...
→ Saldırgan bu imzayı Ethereum, Polygon, BSC, vs. tüm EVM zincirlerinde tekrar oynayabilir

✅ GÜVENLİ: chainId + nonce ile imzalama
Mesaj: "Transfer 100 USDC to 0xABC|chainId:1|nonce:42"
İmza:  0xa8c3d2e1...
→ Bu imza sadece chainId=1 (mainnet) ve nonce=42 için geçerli — başka yerde çalışmaz
```

### 💡 Anahtar mesaj

> "**İmza bağlama dayalıdır.**" Bir imza sadece tek bir bağlamda geçerli olmalı. `chainId` + `nonce` + zaman damgası gibi alanlar imzalanan mesaja eklenirse, başka bağlamlarda tekrar kullanılamaz. Bu pattern **EIP-712 typed data signing**'in temeli (sonraki bonus'ta).

### 📝 Not

Production sistemlerinde **EIP-712** kullanılır — yapısal veriyi imzalamak için standart. ERC-2612 Permit, OpenSea NFT order, DAO oylama hep EIP-712 üzerinde.

---

## Tartışma soruları

### S1: İmzalama ne zaman gas öder, ne zaman bedava?

**Off-chain imzalama bedava.** Kullanıcı kendi makinesinde imzalar (RPC çağrısı bile değil). Bu imzayı **kontrat içinde doğrulamak** gas ödetir (`ecrecover` ~3000 gas).

Permit pattern bu sayede ucuz: kullanıcı imza atar (bedava), kullanıcı/üçüncü taraf imzayı kontrata gönderir → tek TX'te onay + işlem.

### S2: Tampered mesajda recover farklı bir adres niye veriyor?

ecrecover matematiksel olarak hep **bir adres** üretir — input'lar tutarsa o adresi verir, tutmazsa rastgele bir adresi verir. Tampered durumda "rastgele bir adres" çıkar — gerçek bir cüzdana ait olma ihtimali 1/2¹⁶⁰ → pratik olarak sıfır.

### S3: İmzayı paylaşmak güvenli mi?

**Tek bir mesaj için evet, replay attack riskine karşı dikkat.** İmzanın "ne için olduğunu" mesaja yazmazsan saldırgan başka senaryolarda tekrar oynatabilir. EIP-712 ile yapısal imza, chainId + nonce + timestamp eklemek standart koruma.

### S4: tx.origin ile msg.sender farkı?

**Solidity güvenliği için kritik.** `msg.sender` = bir önceki çağıran (kontrat veya EOA). `tx.origin` = TX'i başlatan orijinal EOA. Authorization için **her zaman msg.sender** kullan — `tx.origin` phishing saldırılarına açık.

---

## Kapanış kontrol listesi

Lab bittikten sonra şu cümleleri doğrulayabiliyorsan başarılı:

- ☐ ECDSA imzası = r + s + v = 65 byte
- ☐ Private key → public key (tek yönlü), public key → adres
- ☐ `ecrecover` imzadan public key'i kurtarır — sonra adresi türetir
- ☐ EIP-191 prefix mesajın TX olarak yorumlanmasını engeller
- ☐ Tampered mesaj veya imza → farklı/geçersiz adres
- ☐ Replay attack için `chainId` + `nonce` mesaja eklenir
- ☐ Off-chain imzalama bedava, on-chain doğrulama ~3000 gas

Hepsi ✓ ise: **Bir sonraki lab'a geçebilirsin (Cüzdan & Mnemonic).**

---

## Sonraki adım

- **Lab — Cüzdan & Mnemonic** — Mnemonic'ten BIP-44 path'i ile sonsuz adres üretmek, xpub vs xpriv farkı.
- **Lab — Blockchain Anatomisi** — İmza zincirin hangi noktasında devreye girer?
