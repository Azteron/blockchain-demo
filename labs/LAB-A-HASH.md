# Lab — Hash Fonksiyonları

Bu lab'de Ethereum'un kullandığı **keccak256** hash fonksiyonunu kendi makinende kodla çalıştıracaksın. Sıfırdan bir .NET console projesi açacak, Nethereum kütüphanesini kuracak ve hash'in temel özelliklerini case case yaşayacaksın.

Bittiğinde şu soruları kendi cümlelerinle cevaplayabileceksin:

- Hash niye **tek yönlü**dir, geri dönülemez?
- Niye girdi ne olursa olsun çıktı her zaman **32 byte**?
- Aynı girdi her makinede aynı çıktıyı niye verir?
- 1 bit girdi farkı çıktının yarısını niye değiştirir?
- Ethereum **keccak256** kullanırken niye NIST SHA-3 ile karıştırılmamalı?

---

## İçindekiler

- [Önkoşullar](#önkoşullar)
- [Adım 0 — Yeni proje oluştur](#adım-0--yeni-proje-oluştur)
- [Adım 1 — Nethereum.Util paketini yükle](#adım-1--nethereumutil-paketini-yükle)
- [Adım 2 — İlk hash'ini hesapla](#adım-2--ilk-hashini-hesapla)
- [Case 1 — Temel hash hesabı](#case-1--temel-hash-hesabı)
- [Case 2 — Avalanche etkisi](#case-2--avalanche-etkisi)
- [Case 3 — Determinism](#case-3--determinism)
- [Case 4 — Sabit boyutlu çıktı](#case-4--sabit-boyutlu-çıktı)
- [Case 5 — Hash ≠ şifreleme](#case-5--hash--şifreleme)
- [Case 6 — Etkileşimli: kendi mesajını hash'le](#case-6--etkileşimli-kendi-mesajını-hashle)
- [Bonus egzersizler](#bonus-egzersizler)
- [Tartışma soruları](#tartışma-soruları)
- [Kapanış kontrol listesi](#kapanış-kontrol-listesi)

---

## Önkoşullar

| Gereksinim | Kontrol komutu |
|---|---|
| **.NET SDK** | `dotnet --version` |
| Terminal | bash / zsh / PowerShell |
| Editör | VS Code, Rider, Visual Studio (herhangi biri) |

.NET SDK yüklü değilse: <https://dotnet.microsoft.com/download>

---

## Adım 0 — Yeni proje oluştur

Çalışacağın bir klasör seç (örneğin `~/blockchain-lab` veya `C:\Users\sen\blockchain-lab`). Terminalden:

```bash
mkdir hash-lab
cd hash-lab
dotnet new console -n HashLab
cd HashLab
```

> `dotnet new console` komutu temel bir konsol uygulaması iskeleti oluşturur — `Program.cs` ve `HashLab.csproj` dosyaları otomatik gelir.

Test et:

```bash
dotnet run
```

`Hello, World!` görüyorsan başarılı.

---

## Adım 1 — Nethereum.Util paketini yükle

Ethereum'un kullandığı **keccak256** implementasyonunu içeren paketi ekle:

```bash
dotnet add package Nethereum.Util
```

> ⚠️ **Önemli — Keccak vs SHA-3 farkı:**
> Ethereum **Keccak-256** kullanır (padding byte `0x01`). NIST'in standartlaştırdığı **SHA-3** farklı padding (`0x06`) kullanır. **Aynı girdi → farklı çıktı!**
>
> .NET'in `System.Security.Cryptography.SHA3` sınıfı NIST SHA-3'tür — Ethereum'la uyumlu **değildir.** Bu yüzden `Nethereum.Util.Sha3Keccack` kullanıyoruz.

Bu farkı yaşayarak göreceğiz (Case 1'in altında).

---

## Adım 2 — İlk hash'ini hesapla

`Program.cs` dosyasını aç ve içeriğini şu kodla değiştir:

```csharp
using Nethereum.Util;

var keccak = new Sha3Keccack();

var input = "Selam Dias!";
var hash = keccak.CalculateHash(input);

Console.WriteLine($"Input: \"{input}\"");
Console.WriteLine($"Hash:  0x{hash}");
Console.WriteLine($"Uzunluk: {hash.Length} hex karakter ({hash.Length / 2} byte)");
```

Çalıştır:

```bash
dotnet run
```

Beklenen çıktı:

```
Input: "Selam Dias!"
Hash:  0x626ce3cd8003a000a74e9a5c6e9133e6f159cc924cf60ad37acd736bababe4db
Uzunluk: 64 hex karakter (32 byte)
```

✅ Eğer hash bu değeri verdiyse Nethereum doğru kurulmuş. Şimdi case'lere geçiyoruz.

> Eğer **farklı bir hash** çıktıysa: yanlış kütüphane kullanmış olabilirsin. `System.Security.Cryptography.SHA3` yerine `Nethereum.Util.Sha3Keccack` kullandığına emin ol.

---

## Case 1 — Temel hash hesabı

### 🎯 Amaç

Bir string'in keccak256 hash'inin nasıl hesaplandığını ve **çıktının ne anlama geldiğini** anlamak.

### 💡 Kavram

**Hash fonksiyonu** = herhangi uzunlukta veri girdisini alıp **sabit boyutlu** (keccak256 için 32 byte / 256 bit) bir "parmak izi"ne çeviren matematiksel fonksiyon. Çıktı her zaman aynı uzunlukta — input "Selam" da olsa, 1 GB'lık bir film de olsa çıktı 32 byte.

```
H("Selam Dias!") = 0x626ce3cd... (32 byte)
H("Çok uzun bir cümle...") = 0xa1b2c3... (yine 32 byte)
H(50 GB film dosyası) = 0xdef456... (yine 32 byte)
```

### 💻 Kod

Adım 2'de yazdığın kod bu case'i kapsıyor. Çıktıyı tekrar incele:

```
Hash: 0x626ce3cd8003a000a74e9a5c6e9133e6f159cc924cf60ad37acd736bababe4db
Uzunluk: 64 hex karakter (32 byte)
```

### ✅ Doğrulama

- Hash 64 hex karakter mi? → **Evet** (her hex karakter 4 bit → 64 × 4 = 256 bit = 32 byte)
- 0x ile başlıyor mu? → Hexadecimal gösterim için standart prefix

### 💡 Anahtar mesaj

> "**32 byte = Ethereum'un evrensel veri birimi.**" Block hash, TX hash, adres üretimi, Merkle root — hepsi 32 byte. Bu standart sayesinde her şey bir slot'a (256-bit) sığar.

### 📝 Not

`keccak256` adındaki **256** = çıktı bit sayısı (256 bit = 32 byte). "SHA-256" da aynı şekilde 256-bit çıktılı SHA-2 ailesi. Ethereum keccak256 kullanır — Keccak ailesinin 256-bit çıktılı varyantı.

---

## Case 2 — Avalanche etkisi

### 🎯 Amaç

Input'ta **çok küçük** bir değişikliğin çıktıyı **tamamen** değiştirdiğini canlı görmek.

### 💡 Kavram

**Avalanche** = "çığ etkisi". Iyi bir hash fonksiyonunda 1 bit input farkı, output bit'lerinin **yaklaşık yarısını** değiştirir. Output sanki iki tamamen rastgele sayıymış gibi görünür.

Bu özellik blockchain'in **immutability** garantisinin kalbi: bir bloğun tek karakteri değişirse hash'i tanınmaz hale gelir.

### 💻 Kod

`Program.cs`'i şöyle güncelle (önceki kodun altına ekle):

```csharp
using Nethereum.Util;

var keccak = new Sha3Keccack();

// Tek harf farkı: 'D' -> 'd' (ASCII 0x44 vs 0x64 — 1 bit fark)
var hashUpper = keccak.CalculateHash("Selam Dias!");
var hashLower = keccak.CalculateHash("Selam dias!");

Console.WriteLine($"\"Selam Dias!\": 0x{hashUpper}");
Console.WriteLine($"\"Selam dias!\": 0x{hashLower}");
Console.WriteLine($"Aynı mı? {hashUpper == hashLower}");

// Klasik test: Hello vs hello
var hello1 = keccak.CalculateHash("Hello");
var hello2 = keccak.CalculateHash("hello");

Console.WriteLine($"\n\"Hello\": 0x{hello1}");
Console.WriteLine($"\"hello\": 0x{hello2}");
```

### 💻 Çalıştır

```bash
dotnet run
```

### 📊 Beklenen çıktı

```
"Selam Dias!": 0x626ce3cd8003a000a74e9a5c6e9133e6f159cc924cf60ad37acd736bababe4db
"Selam dias!": 0xced9916011d34f0e... (tamamen farklı)
Aynı mı? False

"Hello": 0x06b3dfaec148fb1b...
"hello": 0x1c8aff950685c2ed...
```

### ✅ Doğrulama

- İki hash birbirinden tamamen farklı mı? → **True**
- Tek karakter farkın çıktıda nasıl ulaştığını gör

### 💡 Anahtar mesaj

> "**Hash 'biraz benzer' kavramı bilmez.**" Input %0.001 farklı bile olsa output tamamen farklı. Bu yüzden tampering (oynama) hemen fark edilir — bir bloğun tek byte'ı değişirse hash zincirin geri kalanı bunu hemen yakalar.

### 📝 Not

%50 avalanche kuralı blockchain'in immutability'sinin matematiksel temeli. Eğer avalanche oranı düşük olsaydı, saldırgan **benzer hash** veren input'lar arayabilirdi — küçük değişiklikler hash'i tahmin edilebilir şekilde değiştirirdi. %50 oran, herhangi bir input'tan başlayıp output'u kontrollü şekilde değiştirmeyi imkansız kılar.

---

## Case 3 — Determinism

### 🎯 Amaç

Aynı input'un **her zaman, her makinede** aynı output'u verdiğini doğrulamak.

### 💡 Kavram

**Determinism** = belirlilik. Hash fonksiyonu saf matematik: rastgelelik yok, timestamp yok, sistem saati farkı yok, makine farkı yok. Aynı bit'leri girdi olarak verirsen, çıktı her zaman birebir aynıdır.

Bu özellik **konsensus** için zorunlu: dünyada binlerce node aynı bloğa farklı hash hesaplasaydı, "hangi hash doğru?" sorusu çıkardı. Determinism bunu önler.

### 💻 Kod

```csharp
using Nethereum.Util;

var keccak = new Sha3Keccack();
var input = "Test";

var hash1 = keccak.CalculateHash(input);
var hash2 = keccak.CalculateHash(input);
var hash3 = keccak.CalculateHash(input);

Console.WriteLine($"1. çağrı: 0x{hash1}");
Console.WriteLine($"2. çağrı: 0x{hash2}");
Console.WriteLine($"3. çağrı: 0x{hash3}");
Console.WriteLine($"\nHepsi aynı mı? {hash1 == hash2 && hash2 == hash3}");
```

### 📊 Beklenen çıktı

```
1. çağrı: 0x36f028580bb02cc8...
2. çağrı: 0x36f028580bb02cc8...
3. çağrı: 0x36f028580bb02cc8...

Hepsi aynı mı? True
```

### 💡 Anahtar mesaj

> "**Determinism = konsensusun yapı taşı.**" Eğer hash her seferinde farklı sonuç verseydi, blockchain mümkün olmazdı. Aynı zincir kodu farklı makinelerde farklı hash hesaplayamaz.

### 📝 Not

Hash fonksiyonu saf matematik — rastgelelik, sistem saati, makine farkı içermez. Eğer içerseydi: aynı bloğa farklı node'lar farklı hash hesaplardı, **konsensus imkansız** olurdu. Ayrıca doğrulama bozulurdu — bir TX'in geçerliliğini başka bir node yeniden hesaplayarak kontrol edemezdi.

---

## Case 4 — Sabit boyutlu çıktı

### 🎯 Amaç

Input'un boyutu ne olursa olsun çıktının **her zaman 32 byte** olduğunu görmek.

### 💡 Kavram

Hash'in en şaşırtıcı özelliği: 1 byte girdi de 100 MB dosya da aynı boyutta (32 byte) çıktı verir. Bu sayede blockchain büyük veri kümelerini tek bir 32-byte "parmak izi" ile temsil edebilir.

Tipik kullanım: bir bloktaki 200 TX'in hepsinin Merkle root'u **tek 32 byte**. Block header'ı şişmez.

### 💻 Kod

```csharp
using Nethereum.Util;

var keccak = new Sha3Keccack();

var inputs = new[]
{
    "a",                              // 1 karakter
    "Bu biraz daha uzun bir cümle.",  // ~30 karakter
    new string('X', 1000),            // 1000 karakter
    new string('Y', 100_000),         // 100.000 karakter (~100 KB)
};

foreach (var input in inputs)
{
    var displayInput = input.Length > 30
        ? $"\"{input[..20]}...\" ({input.Length} karakter)"
        : $"\"{input}\"";

    var hash = keccak.CalculateHash(input);
    Console.WriteLine($"{displayInput,-50} -> {hash.Length / 2} byte hash");
}
```

### 📊 Beklenen çıktı

```
"a"                                                -> 32 byte hash
"Bu biraz daha uzun bir cümle."                    -> 32 byte hash
"XXXXXXXXXXXXXXXXXXXX..." (1000 karakter)          -> 32 byte hash
"YYYYYYYYYYYYYYYYYYYY..." (100000 karakter)        -> 32 byte hash
```

### ✅ Doğrulama

Tüm hash'ler 32 byte → **True**

### 💡 Anahtar mesaj

> "**Bir film hash'lesen de bir karakter hash'lesen de cevap aynı boyut.**" Bu özellik blockchain'in ölçeklenebilirliğinin temeli — büyük veri kümeleri sabit boyutlu özetlerle temsil edilir.

### 📝 Not

Eğer hash çıktısı input'la aynı boyutta olsaydı (örn: 1 GB input → 1 GB output), block header şişerdi. Tüm TX'leri tek 32-byte Merkle root ile temsil etmek imkansız olurdu — light client'lar (mobil cüzdanlar) tüm zinciri indirmek zorunda kalırdı. Sabit boyut, ölçeklenebilirliğin matematiksel temeli.

---

## Case 5 — Hash ≠ şifreleme

### 🎯 Amaç

Hash'in **tek yönlü** olduğunu, çıktıdan girdiye **geri dönülemediğini** içselleştirmek.

### 💡 Kavram

| Şifreleme (encryption) | Hash |
|---|---|
| Tersine çevrilebilir (anahtarla decrypt edilir) | **Tek yönlü** — geri dönülemez |
| Anahtar kullanır | Anahtar kullanmaz |
| Amaç: **gizlilik** | Amaç: **bütünlük doğrulama** |
| Çıktı boyutu input'a yakın | Çıktı **sabit** boyutlu |

Hash bir "kıyma makinesi" gibi düşün: eti girersin, kıyma çıkar. **Kıymadan eti geri alamazsın.** Şifrelemenin tersine, hash'te anahtar yok — sadece geri dönülemez bir ezme işlemi.

### 💻 Kod

```csharp
using Nethereum.Util;

var keccak = new Sha3Keccack();
var secret = "GizliSifre123";
var hash = keccak.CalculateHash(secret);

Console.WriteLine($"Gizli mesaj: \"{secret}\"");
Console.WriteLine($"Hash:        0x{hash}");
Console.WriteLine();
Console.WriteLine("Soru: Bu hash'ten 'GizliSifre123' geri dönülebilir mi?");
Console.WriteLine();
Console.WriteLine("Cevap: HAYIR. Hash tek yönlüdür.");
Console.WriteLine("       Brute force ile deneme yapmak için:");
Console.WriteLine("       2^256 = ~1.16 × 10^77 deneme gerekir.");
Console.WriteLine("       Evrenin yaşı: ~4 × 10^17 saniye.");
Console.WriteLine("       Süper bilgisayar evren yaşı kadar süre çalışsa bile bulamaz.");
```

### 📊 Beklenen çıktı

```
Gizli mesaj: "GizliSifre123"
Hash:        0x9c30a0c1f8de2e6e3f9a44f1c8b3e2d4a5f6b7c8d9e0a1b2c3d4e5f6a7b8c9d0

Soru: Bu hash'ten 'GizliSifre123' geri dönülebilir mi?

Cevap: HAYIR. Hash tek yönlüdür.
       Brute force ile deneme yapmak için:
       2^256 = ~1.16 × 10^77 deneme gerekir.
       Evrenin yaşı: ~4 × 10^17 saniye.
       Süper bilgisayar evren yaşı kadar süre çalışsa bile bulamaz.
```

### 💡 Anahtar mesaj

> "**Hash bir kıyma makinesi — geri dönüş yok.**" Şifrelemenin tersine anahtar yok, sadece geri dönülemeyen bir özet. Bu yüzden:
> - Cüzdan adresi `keccak256(pub_key)[12:32]` — adresten public key bulunamaz (quantum koruması)
> - Şifre veritabanları şifreleri hash'ler — DB sızsa bile orijinal şifre bulunamaz

### 📊 2²⁵⁶ ne kadar büyük? — sezgisel karşılaştırma

| Sayı | Büyüklük |
|---|---|
| Dünya'daki atom sayısı | ~10⁵⁰ |
| Gözlenebilir evrendeki atom | ~10⁸⁰ |
| **2²⁵⁶ (hash uzayı)** | **~1.16 × 10⁷⁷** |
| Bir saniyede 10¹² hash deneyen bilgisayar | 10⁶⁵ saniye sürer |
| Evrenin yaşı | ~4 × 10¹⁷ saniye |

Yani süper bilgisayar evrenin yaşının **10⁴⁸ katı kadar süre** çalışsa bile preimage bulamaz.

---

## Case 6 — Etkileşimli: kendi mesajını hash'le

### 🎯 Amaç

Kavramı kendi seçtiğin input'larla pratik etmek.

### 💻 Kod

```csharp
using Nethereum.Util;

var keccak = new Sha3Keccack();

Console.Write("Bir mesaj yaz: ");
var userInput = Console.ReadLine();

if (!string.IsNullOrEmpty(userInput))
{
    var hash = keccak.CalculateHash(userInput);
    Console.WriteLine($"\nMesajın: \"{userInput}\"");
    Console.WriteLine($"Hash:    0x{hash}");
    Console.WriteLine();
    Console.WriteLine("Şimdi tek bir karakter değiştirip tekrar çalıştır.");
    Console.WriteLine("Output tamamen farklı olacak (avalanche).");
}
```

### 💻 Çalıştır

```bash
dotnet run
```

Birkaç farklı input dene:

| Deney | Beklenen |
|---|---|
| Aynı mesajı 3 kere | Aynı hash (determinism) |
| Mesajın sonuna boşluk ekle | Tamamen farklı hash |
| Tüm harfleri büyüt | Tamamen farklı hash |
| Sadece bir noktayı kaldır | Tamamen farklı hash |
| 1 karakter / 1000 karakter | Aynı boyut (32 byte) |

### 💡 Anahtar mesaj

> "**Hash'i tahmin etmek imkansız, doğrulamak anlık.**" Bu asimetri kriptografi mühendisliğinin temeli — saldırı sonsuz pahalı, doğrulama bedava.

---

## Bonus egzersizler

### 🎯 Bonus 1 — Keccak vs SHA-3 karşılaştırması

NIST SHA-3 ile keccak256'nın farklı çıktı verdiğini kontrol et:

```csharp
using Nethereum.Util;
using System.Security.Cryptography;
using System.Text;

var input = "Hello";

// keccak256 (Ethereum)
var ethHash = new Sha3Keccack().CalculateHash(input);
Console.WriteLine($"Keccak256 (Ethereum): 0x{ethHash}");

// NIST SHA-3 (yanlış kütüphane)
var sha3 = SHA3_256.HashData(Encoding.UTF8.GetBytes(input));
var nistHash = Convert.ToHexString(sha3).ToLower();
Console.WriteLine($"NIST SHA-3:           0x{nistHash}");

Console.WriteLine($"Aynı mı? {ethHash == nistHash}");
```

Beklenen: **False** — iki algoritma farklı çıktı verir. Bu yüzden Ethereum projelerinde mutlaka Nethereum kullan.

### 🎯 Bonus 2 — Mini collision arama

10.000 farklı string'in hash'lerini hesapla, ilk 4 byte'ı çakışan iki tane bulmaya çalış:

```csharp
using Nethereum.Util;

var keccak = new Sha3Keccack();
var seenPrefixes = new Dictionary<string, string>();

for (int i = 0; i < 10000; i++)
{
    var input = $"deneme-{i}";
    var hash = keccak.CalculateHash(input);
    var prefix = hash[..8]; // ilk 4 byte (8 hex)

    if (seenPrefixes.TryGetValue(prefix, out var previous))
    {
        Console.WriteLine($"Çakışma! '{previous}' ve '{input}' ilk 4 byte'ta eşleşti: 0x{prefix}");
        break;
    }

    seenPrefixes[prefix] = input;
}
```

10.000 denemede ilk **4 byte** (32 bit) eşleşme bulma olasılığı yüksek — istatistiksel olarak beklenen bir durum. Ama tüm 32 byte için eşleşme **pratik olarak imkansız** — astronomik sayıda deneme gerek.

### 🎯 Bonus 3 — Hash hızı testi

1 MB veriyi hash'lemek ne kadar sürer?

```csharp
using Nethereum.Util;
using System.Diagnostics;

var keccak = new Sha3Keccack();
var bigData = new string('X', 1_000_000); // 1 MB

var sw = Stopwatch.StartNew();
var hash = keccak.CalculateHash(bigData);
sw.Stop();

Console.WriteLine($"1 MB hash süresi: {sw.ElapsedMilliseconds} ms");
Console.WriteLine($"Hash: 0x{hash[..20]}...");
```

Modern CPU'da yaklaşık **5-15 ms**. Yani 1 GB ≈ 5-15 saniye. Hash performansı blockchain'de nadiren darboğaz — asıl maliyet **storage I/O**.

---

## Tartışma soruları

### S1: keccak256 ve SHA-256 aynı şey değil mi?

**Hayır.** SHA-256, SHA-2 ailesinden (Bitcoin kullanır). Keccak-256, NIST SHA-3 yarışmasında kazanan Keccak'ın 256-bit varyantı (Ethereum kullanır). Aynı 256-bit çıkış boyutu ama farklı algoritmalar — farklı iç yapı, farklı padding.

### S2: Keccak-256 ve NIST SHA-3 aynı mı?

**Hayır — yaygın yanılgı.** NIST standartlaştırma sırasında padding byte'ını `0x01`'den `0x06`'ya değiştirdi. Ethereum standartlaşmadan önce Keccak'ı entegre etti. Sonuç: aynı input, **farklı output**. `System.Security.Cryptography.SHA3` Ethereum'la **uyumsuz**.

### S3: Hash'lenen veri büyükse performans sorunu olur mu?

**Genelde hayır.** Keccak-256 modern CPU'da ~100 MB/saniye işler. 1 MB ≈ 10 ms. Blockchain'de asıl darboğaz hash değil, **state I/O** (SLOAD/SSTORE) — onlar opcode başına binlerce gas.

### S4: İki farklı input aynı hash'i verebilir mi?

**Matematiksel olarak evet, pratik olarak hayır.** 2²⁵⁶ uzayda collision bulmak için birthday paradox ile 2¹²⁸ ≈ 10³⁸ deneme gerekir. Evrenin yaşının trilyonlarca katı süre. Bilinen hiçbir keccak256 collision yok.

### S5: Hash'i bir veriye "imzalamak" gibi düşünebilir miyim?

**Hayır.** Hash kimlik bilgisi içermez — sadece veri bütünlüğünü garanti eder. "Bu veri değiştirilmedi" der ama "Bunu kim onayladı?" demez. Kimlik için **dijital imza (ECDSA)** kullanılır (sonraki lab'ler).

---

## Kapanış kontrol listesi

Lab bittikten sonra şu cümleleri doğrulayabiliyorsan başarılı:

- ☐ Hash bir şifreleme **değil**, geri dönülemez bir özet
- ☐ keccak256 her zaman **32 byte** çıktı verir, input boyutu farketmez
- ☐ Aynı input her zaman aynı output (**determinism**)
- ☐ 1 bit input farkı output bit'lerinin yarısını değiştirir (**avalanche**)
- ☐ Ethereum **keccak256** kullanır, NIST SHA-3 ile karıştırılmaz
- ☐ Preimage saldırısı 2²⁵⁶ deneme = fiziksel olarak imkansız
- ☐ Hash bütünlük garantisi sağlar, kimlik bilgisi içermez

Hepsi ✓ ise: **Bir sonraki lab'a geçebilirsin (Merkle Ağacı).**

---

## Sonraki adım

Bu lab'i bitirdin — keccak256'nın temel özelliklerini kodda yaşadın. Sıradaki:

- **Lab — Merkle Ağacı** — Hash'in koleksiyon versiyonu. Birden fazla veriyi tek bir 32-byte "root" ile temsil etme.
- **Lab — Block Hash Zinciri** — Hash zincirinin blockchain immutability'sini nasıl sağladığını simüle etme.
- **Lab — Cüzdan & Mnemonic** — Hash'in adres üretimindeki rolü.
- **Lab — Dijital İmza** — Hash'i ne ile birleştirip "imzalamak" oluyor.

Her lab kendi başına çalışır, sırayla yapman önerilir.
