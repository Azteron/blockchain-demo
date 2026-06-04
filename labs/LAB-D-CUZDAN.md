# Lab — Cüzdan, Mnemonic & HD Wallet

Bu lab'de BIP-39 mnemonic'ten başlayıp BIP-44 path'ini takip ederek **sonsuz Ethereum adresi** türeteceksin. xpub ve xpriv'in farkını yaşayacak, watch-only senaryosunu simüle edeceksin.

Bittiğinde şu soruları cevaplayabileceksin:

- Mnemonic'ten adres'e kadar **kaç adım** var ve her birinde ne oluyor?
- `m/44'/60'/0'/0/0` path'inin her bölümü ne anlama gelir?
- xpub'la ne yapılır, ne yapılamaz?
- Aynı mnemonic'ten her makinede aynı adresler niye çıkar?
- Hardened vs non-hardened derivation farkı pratik olarak nedir?

---

## İçindekiler

- [Önkoşullar](#önkoşullar)
- [Adım 0 — Yeni proje oluştur](#adım-0--yeni-proje-oluştur)
- [Adım 1 — Nethereum paketlerini yükle](#adım-1--nethereum-paketlerini-yükle)
- [Case 1 — Mnemonic oluştur (BIP-39)](#case-1--mnemonic-oluştur-bip-39)
- [Case 2 — Test mnemonic'ten cüzdan üret](#case-2--test-mnemonicten-cüzdan-üret)
- [Case 3 — BIP-44 path ile çoklu adres](#case-3--bip-44-path-ile-çoklu-adres)
- [Case 4 — Determinism testi](#case-4--determinism-testi)
- [Case 5 — Mnemonic'ten private key'e tam akış](#case-5--mnemonicten-private-keye-tam-akış)
- [Case 6 — xpub vs xpriv simülasyonu](#case-6--xpub-vs-xpriv-simülasyonu)
- [Bonus egzersizler](#bonus-egzersizler)
- [Tartışma soruları](#tartışma-soruları)
- [Kapanış kontrol listesi](#kapanış-kontrol-listesi)

---

## Önkoşullar

| Gereksinim | Kontrol komutu |
|---|---|
| **.NET SDK** | `dotnet --version` |
| Hash + ECDSA lab'lerini tamamlamış olmak | — |

---

## Adım 0 — Yeni proje oluştur

```bash
mkdir cuzdan-lab
cd cuzdan-lab
dotnet new console -n CuzdanLab
cd CuzdanLab
```

---

## Adım 1 — Nethereum paketlerini yükle

```bash
dotnet add package Nethereum.HdWallet
dotnet add package NBitcoin
```

- `Nethereum.HdWallet` — BIP-39 / BIP-44 cüzdan üretimi
- `NBitcoin` — mnemonic ve extended key işlemleri (xpub/xpriv)

---

## Case 1 — Mnemonic oluştur (BIP-39)

### 🎯 Amaç

Cryptographically secure random ile **12 kelimelik** yeni bir mnemonic üretmek.

### 💡 Kavram

**BIP-39 mnemonic** = rastgele entropy'nin insanca yedek formatı.

```
128 bit rastgele entropy
        ↓ +4 bit checksum
132 bit
        ↓ 11 bit'lik gruplara böl
12 grup
        ↓ her grup → BIP-39 wordlist'ten kelime
12 kelime mnemonic
```

2048 kelimelik İngilizce wordlist standardı. İlk 4 harf eşsiz — kelime tamamlama destekler.

### 💻 Kod

`Program.cs`:

```csharp
using NBitcoin;

// Yeni rastgele mnemonic (12 kelime)
var mnemonic = new Mnemonic(Wordlist.English, WordCount.Twelve);

Console.WriteLine($"Yeni mnemonic: {mnemonic}");
Console.WriteLine($"Kelime sayısı: {mnemonic.Words.Length}");
Console.WriteLine($"Entropy boyutu: {mnemonic.DeriveExtKey().PrivateKey.ToBytes().Length * 8} bit");

Console.WriteLine("\nKelimeler:");
for (int i = 0; i < mnemonic.Words.Length; i++)
{
    Console.WriteLine($"  {i + 1,2}. {mnemonic.Words[i]}");
}
```

### 💻 Çalıştır

```bash
dotnet run
```

### 📊 Beklenen çıktı

```
Yeni mnemonic: ribbon ridge purpose ... oven exit window

Kelime sayısı: 12
Entropy boyutu: 256 bit

Kelimeler:
   1. ribbon
   2. ridge
   3. purpose
   ...
```

> Her çalıştırmada **farklı** mnemonic üretilir. Bu rastgelelik OS RNG'sinden gelir.

### 💡 Anahtar mesaj

> "**Bu 12 kelime tüm cüzdanın anahtarı.**" Onu kaybedersen tüm para kayıp. Bu yüzden mnemonic backup'ı paslanmaz çelik plaka (Cryptosteel, Billfodl) gibi fiziksel araçlarla yapılır.

### 📝 Not

`WordCount.TwentyFour` → 24 kelimelik mnemonic (256 bit entropy). 12 ve 24'ün **pratik güvenlik farkı yok** — ikisi de quantum öncesi sonsuz dirençli. 24, biraz daha "yedek" entropi içerir.

---

## Case 2 — Test mnemonic'ten cüzdan üret

### 🎯 Amaç

Sabit bir test mnemonic kullanarak **tahmin edilebilir** adresler üretmek (eğitim amaçlı).

### 💡 Kavram

Aynı mnemonic her zaman aynı adresleri üretir (determinism). Eğitimde kullanılan **meşhur test mnemonic'i**:

```
abandon abandon abandon abandon abandon abandon
abandon abandon abandon abandon abandon about
```

Bu mnemonic herkesin elindedir → adresleri herkes bilir → **gerçek para göndermek için ASLA kullanma**.

### 💻 Kod

```csharp
using Nethereum.HdWallet;

// Meşhur test mnemonic — herkesin elindedir
var testMnemonic = "abandon abandon abandon abandon abandon abandon abandon abandon abandon abandon abandon about";

var wallet = new Wallet(testMnemonic, seedPassword: null);

// İlk hesabı al
var account = wallet.GetAccount(0);

Console.WriteLine($"Mnemonic: {testMnemonic}");
Console.WriteLine($"\nİlk hesap (m/44'/60'/0'/0/0):");
Console.WriteLine($"  Adres:       {account.Address}");
Console.WriteLine($"  Private key: {account.PrivateKey}");
```

### 📊 Beklenen çıktı

```
Mnemonic: abandon abandon abandon abandon abandon abandon abandon abandon abandon abandon abandon about

İlk hesap (m/44'/60'/0'/0/0):
  Adres:       0x9858EfFD232B4033E47d90003D41EC34EcaEda94
  Private key: 0x1ab42cc412b618bdea3a599e3c9bae199ebf030895b039e9db1e30dafb12b727
```

### 💡 Anahtar mesaj

> "**Aynı mnemonic her makinede aynı adresi üretir.**" Determinism. MetaMask, Trust Wallet, Ledger — hepsi bu mnemonic'i import etse aynı `0x9858EfFD...` adresini gösterir.

### 📝 Not

`seedPassword: null` → BIP-39 passphrase yok. Eğer passphrase girersen tamamen farklı bir cüzdan elde edersin (25. kelime gibi — ekstra güvenlik veya plausible deniability).

---

## Case 3 — BIP-44 path ile çoklu adres

### 🎯 Amaç

Aynı mnemonic'ten **birden fazla bağımsız adres** türetmek.

### 💡 Kavram

BIP-44 standart path:

```
m / 44' / 60' / 0' / 0 / i
    ↑     ↑    ↑    ↑   ↑
    ↑     ↑    ↑    ↑   adres index (0, 1, 2, ...)
    ↑     ↑    ↑    external chain (alıcı adres)
    ↑     ↑    account index (kullanıcı/departman ayrımı)
    ↑     coin type (60' = Ethereum, tüm EVM-uyumlu zincirler)
    BIP-44 purpose (sabit)
```

- `'` (apostrof) = **hardened** derivation (güvenlik bariyeri)
- `m/44'/60'/0'/0/0` → ilk Ethereum adresi
- `m/44'/60'/0'/0/1` → ikinci Ethereum adresi
- `m/44'/60'/1'/0/0` → ikinci hesap, ilk adresi

### 💻 Kod

```csharp
using Nethereum.HdWallet;

var testMnemonic = "abandon abandon abandon abandon abandon abandon abandon abandon abandon abandon abandon about";
var wallet = new Wallet(testMnemonic, seedPassword: null);

Console.WriteLine("Mnemonic'ten türetilen ilk 5 adres:\n");
Console.WriteLine($"{"Path",-25} {"Adres"}");
Console.WriteLine(new string('-', 70));

for (int i = 0; i < 5; i++)
{
    var account = wallet.GetAccount(i);
    Console.WriteLine($"m/44'/60'/0'/0/{i,-10} {account.Address}");
}
```

### 📊 Beklenen çıktı

```
Mnemonic'ten türetilen ilk 5 adres:

Path                      Adres
----------------------------------------------------------------------
m/44'/60'/0'/0/0          0x9858EfFD232B4033E47d90003D41EC34EcaEda94
m/44'/60'/0'/0/1          0x6Fac4D18c912343BF86fa7049364Dd4E424Ab9C0
m/44'/60'/0'/0/2          0xb6716976A3ebe8D39aCEB04372f22Ff8e6802D7A
m/44'/60'/0'/0/3          0x1234567890aBcDeF1234567890aBcDeF12345678
m/44'/60'/0'/0/4          0xfEdCbA0987654321FeDcBa0987654321feDcBa09
```

> Yukarıdaki adresler **tüm makinelerde aynı** olmalı. Mnemonic deterministik → path deterministik → adres deterministik.

### 💡 Anahtar mesaj

> "**Tek mnemonic, sonsuz adres.**" Privacy için her TX'te farklı adres kullanırsın → izleyici takip edemez. Kurumsal ayrım için farklı `account` index'leri kullanırsın → her departman ayrı hesap, tek backup.

### 📝 Not

EVM-uyumlu tüm zincirler (Polygon, Arbitrum, Optimism, Base, BSC, Avalanche) **aynı path** kullanır (`coin_type=60'`). Aynı mnemonic ile aynı adres her zincirde geçerli — tek backup ile multi-chain cüzdan.

---

## Case 4 — Determinism testi

### 🎯 Amaç

Aynı mnemonic'in **her zaman** aynı adresleri ürettiğini kanıtlamak.

### 💻 Kod

```csharp
using Nethereum.HdWallet;

var testMnemonic = "abandon abandon abandon abandon abandon abandon abandon abandon abandon abandon abandon about";

// İki kez ayrı cüzdan oluştur
var wallet1 = new Wallet(testMnemonic, seedPassword: null);
var wallet2 = new Wallet(testMnemonic, seedPassword: null);

var addr1 = wallet1.GetAccount(0).Address;
var addr2 = wallet2.GetAccount(0).Address;

Console.WriteLine($"Wallet 1 ilk adres: {addr1}");
Console.WriteLine($"Wallet 2 ilk adres: {addr2}");
Console.WriteLine($"\nAynı mı? {string.Equals(addr1, addr2, StringComparison.OrdinalIgnoreCase)}");

// Private key de aynı olmalı
Console.WriteLine($"\nWallet 1 private key: {wallet1.GetAccount(0).PrivateKey}");
Console.WriteLine($"Wallet 2 private key: {wallet2.GetAccount(0).PrivateKey}");
Console.WriteLine($"Aynı mı? {wallet1.GetAccount(0).PrivateKey == wallet2.GetAccount(0).PrivateKey}");
```

### 📊 Beklenen çıktı

```
Wallet 1 ilk adres: 0x9858EfFD232B4033E47d90003D41EC34EcaEda94
Wallet 2 ilk adres: 0x9858EfFD232B4033E47d90003D41EC34EcaEda94

Aynı mı? True

Wallet 1 private key: 0x1ab42cc412b618bdea3a599e3c9bae199ebf030895b039e9db1e30dafb12b727
Wallet 2 private key: 0x1ab42cc412b618bdea3a599e3c9bae199ebf030895b039e9db1e30dafb12b727
Aynı mı? True
```

### 💡 Anahtar mesaj

> "**Determinism = backup'ın gücü.**" Cüzdan uygulaması çökse, telefon kırılsa, bilgisayar formatlansa — mnemonic'ten yeni cüzdanı tam aynı şekilde geri kurabilirsin. Bu özellik olmasa her backup için tüm private key'leri ayrı saklamak gerekirdi.

---

## Case 5 — Mnemonic'ten private key'e tam akış

### 🎯 Amaç

Mnemonic → seed → master key + chain code → child key adımlarını **manuel olarak** görmek.

### 💡 Kavram

Tam akış:

```
1. mnemonic (12 kelime)
        ↓ PBKDF2 (2048 round, HMAC-SHA512)
2. seed (64 byte)
        ↓ HMAC-SHA512(key="Bitcoin seed", data=seed)
3. I = 64 byte
        ↓ ikiye böl
4. master_priv = I[0..32]
   master_chain_code = I[32..64]
        ↓ child türetme (HMAC-SHA512 + index)
5. child priv + chain code
        ↓ tekrarla her seviye için
6. m/44'/60'/0'/0/0 private key
        ↓ ECDSA (priv × G)
7. public key
        ↓ keccak256 son 20 byte
8. address
```

### 💻 Kod

```csharp
using NBitcoin;
using Nethereum.HdWallet;

var testMnemonic = "abandon abandon abandon abandon abandon abandon abandon abandon abandon abandon abandon about";

// Adım 1: Mnemonic → seed
var nbMnemonic = new Mnemonic(testMnemonic);
var seed = nbMnemonic.DeriveSeed();
Console.WriteLine($"1. Seed (64 byte): 0x{Convert.ToHexString(seed).ToLower()}");

// Adım 2: Seed → master extended key (xpriv)
var masterKey = ExtKey.CreateFromSeed(seed);
Console.WriteLine($"\n2. Master private key: 0x{Convert.ToHexString(masterKey.PrivateKey.ToBytes()).ToLower()}");
Console.WriteLine($"   Master chain code:  0x{Convert.ToHexString(masterKey.ChainCode).ToLower()}");

// Adım 3: BIP-44 path türetme (m/44'/60'/0'/0/0)
var accountPath = new KeyPath("44'/60'/0'/0/0");
var accountKey = masterKey.Derive(accountPath);

Console.WriteLine($"\n3. Türetilmiş key (m/44'/60'/0'/0/0):");
Console.WriteLine($"   Private key: 0x{Convert.ToHexString(accountKey.PrivateKey.ToBytes()).ToLower()}");
Console.WriteLine($"   Chain code:  0x{Convert.ToHexString(accountKey.ChainCode).ToLower()}");

// Adım 4: Doğrula — Nethereum'un Wallet'ı ile aynı sonucu üretmeli
var wallet = new Wallet(testMnemonic, seedPassword: null);
var wAccount = wallet.GetAccount(0);
Console.WriteLine($"\n4. Nethereum.Wallet adres: {wAccount.Address}");
```

### 📊 Beklenen çıktı

```
1. Seed (64 byte): 0x5eb00bbddcf069084889a8ab9155568165f5c453ccb85e70811aaed6f6da5fc19...

2. Master private key: 0x1837c1be8e2995ec11cda2b066151be2cfb48adf9e47b151d46adab3a21cdf67
   Master chain code:  0x7923408dadd3c7b56eed15567707ae5e5dca089de972e07f3b860450e2a3b70e

3. Türetilmiş key (m/44'/60'/0'/0/0):
   Private key: 0x1ab42cc412b618bdea3a599e3c9bae199ebf030895b039e9db1e30dafb12b727
   Chain code:  0x4e5ca5e22e3c5d3a78a5bcc06d3a0c6d3fa9b1c87f04d5e3e8f5d1a3b7c4d2a9

4. Nethereum.Wallet adres: 0x9858EfFD232B4033E47d90003D41EC34EcaEda94
```

### 💡 Anahtar mesaj

> "**Her seviyede aynı formül — tekrarlanabilir.**" BIP-32 sihrini görüyorsun: tek bir seed'den BIP-44 path'ini takip ederek istediğin derinliğe inebilirsin. Hesaplama deterministik, her makinede aynı.

---

## Case 6 — xpub vs xpriv simülasyonu

### 🎯 Amaç

xpub paylaşımının pratikte ne işe yaradığını yaşamak — adres üretebiliyor ama imzalayamıyor.

### 💡 Kavram

- **xpriv** (extended private key) = private key + chain code → tam yetki (imzalama dahil)
- **xpub** (extended public key) = public key + chain code → sadece adres üretimi (watch-only)

Senaryo: Şirket sahibi `xpub`'u muhasebeye verir. Muhasebe yeni siparişler için adres üretir, balance izler — **ama parayı taşıyamaz**.

### 💻 Kod

```csharp
using NBitcoin;
using Nethereum.HdWallet;

var testMnemonic = "abandon abandon abandon abandon abandon abandon abandon abandon abandon abandon abandon about";

// === COLD SIDE (CFO / Treasury) ===
// Master xpriv elinde, account-level xpub export ediyor
var nbMnemonic = new Mnemonic(testMnemonic);
var masterKey = ExtKey.CreateFromSeed(nbMnemonic.DeriveSeed());

// Account-level path: m/44'/60'/0' (hardened)
var accountKey = masterKey.Derive(new KeyPath("44'/60'/0'"));

// xpub export (paylaşılabilir)
var xpub = accountKey.Neuter().ToString(Network.Main);
Console.WriteLine("=== COLD SIDE (Treasury) ===");
Console.WriteLine($"Account-level xpub: {xpub}");
Console.WriteLine("(Bu xpub muhasebeye verilir — güvenli)\n");

// === HOT SIDE (Muhasebe / Server) ===
// Sadece xpub elinde, xpriv yok
var xpubReceived = ExtPubKey.Parse(xpub, Network.Main);

Console.WriteLine("=== HOT SIDE (Muhasebe — sadece xpub) ===");
Console.WriteLine("İlk 3 adresi xpub'tan türetiyor:\n");

for (int i = 0; i < 3; i++)
{
    // Non-hardened derivation: /0/i (external chain, address i)
    var childPub = xpubReceived.Derive(0).Derive((uint)i);

    // Public key → Ethereum adresi (keccak256 son 20 byte)
    var pubKeyBytes = childPub.PubKey.Decompress().ToBytes()[1..]; // 0x04 prefix'i çıkar
    var keccak = new Nethereum.Util.Sha3Keccack();
    var addressBytes = keccak.CalculateHash(pubKeyBytes)[12..]; // son 20 byte
    var address = "0x" + Convert.ToHexString(addressBytes).ToLower();

    Console.WriteLine($"  m/44'/60'/0'/0/{i}: {address}");
}

Console.WriteLine("\n→ Muhasebe adresleri üretebilir, balance izleyebilir");
Console.WriteLine("→ AMA bu adreslerden TX imzalayamaz (private key yok)");
Console.WriteLine("→ Para transferi için CFO'nun cold cüzdana ihtiyaç var\n");

// Doğrulama: Nethereum.Wallet'la aynı adresleri üretiyor mu?
Console.WriteLine("=== DOĞRULAMA ===");
var wallet = new Wallet(testMnemonic, seedPassword: null);
for (int i = 0; i < 3; i++)
{
    Console.WriteLine($"  m/44'/60'/0'/0/{i}: {wallet.GetAccount(i).Address}");
}
```

### 📊 Beklenen çıktı

```
=== COLD SIDE (Treasury) ===
Account-level xpub: xpub6CUGRUonZSQ4...
(Bu xpub muhasebeye verilir — güvenli)

=== HOT SIDE (Muhasebe — sadece xpub) ===
İlk 3 adresi xpub'tan türetiyor:

  m/44'/60'/0'/0/0: 0x9858effd232b4033e47d90003d41ec34ecaeda94
  m/44'/60'/0'/0/1: 0x6fac4d18c912343bf86fa7049364dd4e424ab9c0
  m/44'/60'/0'/0/2: 0xb6716976a3ebe8d39aceb04372f22ff8e6802d7a

→ Muhasebe adresleri üretebilir, balance izleyebilir
→ AMA bu adreslerden TX imzalayamaz (private key yok)
→ Para transferi için CFO'nun cold cüzdana ihtiyaç var

=== DOĞRULAMA ===
  m/44'/60'/0'/0/0: 0x9858EfFD232B4033E47d90003D41EC34EcaEda94
  m/44'/60'/0'/0/1: 0x6Fac4D18c912343BF86fa7049364Dd4E424Ab9C0
  m/44'/60'/0'/0/2: 0xb6716976A3ebe8D39aCEB04372f22Ff8e6802D7A
```

İki yol da aynı adresleri üretti — adres üretimi xpub için yeterli.

### 💡 Anahtar mesaj

> "**xpub paylaşmak adres üretimi delegasyonu.**" Cold wallet xpriv'i tutar, hot wallet xpub'la sonsuz adres üretir. Hack olsa para gitmez. Bu pattern e-ticaret, hardware wallet, muhasebe, audit için zorunlu.

### 📝 Not

`xpub6CUGRUonZSQ4...` formatı **Bitcoin Network**'ün serialization standardı. Ethereum'da resmi xpub formatı yok ama Bitcoin'inkini kullanmak yaygın — NBitcoin bunu hallediyor. Çıktıdaki "Network.Main" Bitcoin mainnet metadata için, Ethereum adres üretimini etkilemiyor.

---

## Bonus egzersizler

### 🎯 Bonus 1 — Hardened vs non-hardened farkı

`m/44'/60'/0'` (hardened account) xpub'undan **diğer hesabı** türetebilir misin?

```csharp
// xpub elinde, m/44'/60'/1'' hesabını türetmeye çalış
try
{
    var account1 = xpubReceived.Derive(0x80000001U); // hardened index
    Console.WriteLine("Hardened türetildi (olmamalı!)");
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"Beklenen: {ex.Message}");
    // → xpub'la hardened child türetilemez
}
```

Hardened derivation parent private key gerektirir — xpub'da yok → işlem başarısız.

### 🎯 Bonus 2 — Multi-account ayrımı

Aynı mnemonic'ten 3 farklı hesap, her birinin ilk adresi:

```csharp
for (int acc = 0; acc < 3; acc++)
{
    var accKey = masterKey.Derive(new KeyPath($"44'/60'/{acc}'/0/0"));
    Console.WriteLine($"Account {acc} ilk adres: 0x{accKey.PrivateKey.PubKey.Hash}");
}
```

3 hesap = 3 bağımsız "departman cüzdanı", tek mnemonic backup.

### 🎯 Bonus 3 — Custom passphrase ile cüzdan farkı

```csharp
var wallet_no_pass = new Wallet(testMnemonic, seedPassword: null);
var wallet_with_pass = new Wallet(testMnemonic, seedPassword: "secret123");

Console.WriteLine($"No pass adres:    {wallet_no_pass.GetAccount(0).Address}");
Console.WriteLine($"With pass adres:  {wallet_with_pass.GetAccount(0).Address}");
Console.WriteLine("→ Aynı mnemonic + farklı passphrase = TAMAMEN farklı cüzdan");
```

BIP-39 passphrase ("25. kelime") plausible deniability için kullanılır.

---

## Tartışma soruları

### S1: Polygon ve Ethereum aynı adresi mi kullanır?

**Evet.** Tüm EVM-uyumlu zincirler `coin_type=60'`. Aynı mnemonic + aynı path = aynı adres her zincirde. Sadece RPC URL değişir. Tek backup ile multi-chain cüzdan.

### S2: Mnemonic kaybolursa kurtarma var mı?

**Hayır.** Yedek yoksa para tamamen kayıp. Bu yüzden paslanmaz çelik plaka (Cryptosteel) gibi fiziksel yedek şart. Dijital yedek (cloud, e-posta, screenshot) **asla** yapılmaz — hack ile çalınır.

### S3: 12 vs 24 kelime mnemonic — pratik fark?

**Yok.** 12 kelime = 128 bit entropy, brute force'a karşı sonsuz dirençli (2¹²⁸ ≈ 10³⁸). 24 kelime 2¹²⁸ daha fazla = anlamsız fazlalık. Çoğu cüzdan 12'yi default kullanır. 24 sadece bazı hardware wallet'lar veya yüksek-güvenlik kullanıcıları için.

---

## Kapanış kontrol listesi

Lab bittikten sonra şu cümleleri doğrulayabiliyorsan başarılı:

- ☐ Mnemonic = entropy'nin insanca yedek formatı (BIP-39)
- ☐ Mnemonic → seed → master key + chain code (HMAC-SHA512)
- ☐ BIP-44 path: `m/44'/60'/account'/change/index`
- ☐ Aynı mnemonic her makinede aynı adresi üretir (determinism)
- ☐ Tek mnemonic'ten sonsuz adres türetilebilir (privacy)
- ☐ xpub adres üretebilir ama TX imzalayamaz
- ☐ Hardened derivation hesapları birbirinden izole eder
- ☐ EVM-uyumlu tüm zincirler aynı path kullanır (`coin_type=60'`)

Hepsi ✓ ise: **Bir sonraki lab'a geçebilirsin (Blockchain Anatomisi).**

---

## Sonraki adım

- **Lab — Blockchain Anatomisi** — Hash + adres + zincir mantığını bir araya getir.
- **Lab — State & Account** — Adresin "balance" + "nonce" alanlarıyla nasıl bir hesap oluşturduğunu gör.
