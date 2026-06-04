# Lab — Blockchain Anatomisi

Bu lab'de hash, adres, imza kavramlarını birleştirerek **kendi mini blockchain'ini** sıfırdan kuracaksın. Block'ları zincirleyecek, immutability'yi göreceksin, bir blok'u değiştirip zincirin nasıl çöktüğünü canlı yaşayacaksın.

Bittiğinde şu soruları cevaplayabileceksin:

- Bir blok'un içinde **ne var**, niye bu alanlar?
- "Hash zinciri" terimi tam olarak ne demek?
- Bir blok değiştirilirse zincire ne olur?
- **Append-only** mimari niye seçildi?
- State ile ledger arasındaki fark ne?

---

## İçindekiler

- [Önkoşullar](#önkoşullar)
- [Adım 0 — Yeni proje oluştur](#adım-0--yeni-proje-oluştur)
- [Adım 1 — Nethereum paketlerini yükle](#adım-1--nethereum-paketlerini-yükle)
- [Case 1 — Bir blok tanımla](#case-1--bir-blok-tanımla)
- [Case 2 — Block hash hesapla](#case-2--block-hash-hesapla)
- [Case 3 — 5 bloklu zincir kur](#case-3--5-bloklu-zincir-kur)
- [Case 4 — Zincir doğrulama](#case-4--zincir-doğrulama)
- [Case 5 — Tampering testi](#case-5--tampering-testi)
- [Case 6 — State eklemek (balance map)](#case-6--state-eklemek-balance-map)
- [Tartışma soruları](#tartışma-soruları)
- [Kapanış kontrol listesi](#kapanış-kontrol-listesi)

---

## Önkoşullar

| Gereksinim | Kontrol komutu |
|---|---|
| **.NET SDK** | `dotnet --version` |
| Hash + Merkle + ECDSA + Cüzdan lab'lerini tamamlamış olmak | — |

---

## Adım 0 — Yeni proje oluştur

```bash
mkdir blockchain-lab
cd blockchain-lab
dotnet new console -n BlockchainLab
cd BlockchainLab
```

---

## Adım 1 — Nethereum paketlerini yükle

```bash
dotnet add package Nethereum.Util
dotnet add package Nethereum.RLP
dotnet add package Nethereum.Hex
```

- `Nethereum.Util` — keccak256
- `Nethereum.RLP` — Ethereum'un serialization formatı (RLP = Recursive Length Prefix)
- `Nethereum.Hex` — byte ↔ hex dönüşümü

> **Niye RLP?** Gerçek Ethereum block hash hesabı **RLP encoding + keccak256**. Lab'de doğru implementasyonu kullanıyoruz ki katılımcı production'da aynı kodu görsün.

---

## Case 1 — Bir blok tanımla

### 🎯 Amaç

Bir Ethereum bloğunu basitleştirilmiş şekilde temsil eden **Block** sınıfını oluşturmak.

### 💡 Kavram

Gerçek bir Ethereum bloğunun başlıca alanları:

```
parentHash        — bir önceki blok'un hash'i
number            — kaçıncı blok
timestamp         — ne zaman önerildi
transactions      — bu blokta işlenen TX'ler
stateRoot         — state trie kökü (hesapların durumu)
transactionsRoot  — TX Merkle root
miner / proposer  — bloğu öneren validator
```

Bu lab'de basitleştirilmiş versiyon kullanacağız.

### 💻 Kod

`Program.cs`:

```csharp
public class Block
{
    public int Number { get; set; }              // blok numarası
    public string ParentHash { get; set; } = ""; // bir önceki blok hash'i
    public long Timestamp { get; set; }          // unix timestamp
    public List<string> Transactions { get; set; } = new();
    public string Hash { get; set; } = "";       // bu blok'un kendi hash'i
}

// Genesis (ilk) blok
var genesis = new Block
{
    Number = 0,
    ParentHash = "0x" + new string('0', 64),  // genesis için sıfır
    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
    Transactions = new List<string> { "Genesis block" }
};

Console.WriteLine($"Genesis blok:");
Console.WriteLine($"  Number:     {genesis.Number}");
Console.WriteLine($"  ParentHash: {genesis.ParentHash}");
Console.WriteLine($"  Timestamp:  {genesis.Timestamp}");
Console.WriteLine($"  TXs:        {string.Join(", ", genesis.Transactions)}");
```

### 📊 Beklenen çıktı

```
Genesis blok:
  Number:     0
  ParentHash: 0x0000000000000000000000000000000000000000000000000000000000000000
  Timestamp:  1717428000
  TXs:        Genesis block
```

### 💡 Anahtar mesaj

> "**Block = veri + bağlam.**" Veri = TX'ler. Bağlam = ne zaman, kaçıncı, neyin üzerine ekleniyor (parentHash). Bu bağlam zinciri matematiksel olarak garantiler.

---

## Case 2 — Block hash hesapla

### 🎯 Amaç

Bir blok'un alanlarını birleştirip keccak256 ile **kendi hash'ini** hesaplamak.

### 💡 Kavram

Gerçek Ethereum block hash hesabı:

```
1. Alanları RLP encoding ile binary olarak birleştir
2. Sonucu keccak256'la
3. Çıkış 32 byte = block hash
```

**RLP (Recursive Length Prefix)** Ethereum'un kendi binary serialization formatı. JSON gibi text değil — deterministik byte dizisi üretir. Tüm node'lar aynı bytes'ı üretir → konsensus mümkün olur.

### 💻 Kod

```csharp
using Nethereum.Util;
using Nethereum.RLP;
using Nethereum.Hex.HexConvertors.Extensions;
using System.Text;

public class Block
{
    public int Number { get; set; }
    public byte[] ParentHash { get; set; } = new byte[32];
    public long Timestamp { get; set; }
    public List<string> Transactions { get; set; } = new();
    public byte[] Hash { get; set; } = new byte[32];

    public byte[] CalculateHash()
    {
        // 1. Alanları RLP encoding ile birleştir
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

        // 2. keccak256
        return new Sha3Keccack().CalculateHash(rlpEncoded);
    }

    // Gösterim için hex string
    public string HashHex() => "0x" + Hash.ToHex();
    public string ParentHashHex() => "0x" + ParentHash.ToHex();
}

// Helper extension
public static class ByteExtensions
{
    public static string ToHex(this byte[] bytes) =>
        Convert.ToHexString(bytes).ToLower();
}
```

Sonra Program'da:

```csharp
var genesis = new Block
{
    Number = 0,
    ParentHash = new byte[32],  // 32 byte sıfır (genesis için)
    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
    Transactions = new List<string> { "Genesis block" }
};

genesis.Hash = genesis.CalculateHash();

Console.WriteLine($"Genesis hash: {genesis.HashHex()}");
Console.WriteLine($"Uzunluk: {genesis.Hash.Length} byte");
```

### 📊 Beklenen çıktı

```
Genesis hash: 0x3a8e2c19f7d51b0c8f4e2a1d6b9c3e7f5a8d2c4b1e6f3a7b9c2d4e8f5a1b3c6d
Uzunluk: 32 byte
```

### 💡 Anahtar mesaj

> "**Bir blok'un hash'i tüm içeriğinin parmak izi.**" Tek bir alan değişirse hash değişir. Bu, sonraki bloğun `parentHash` referansını kıracak — zincir koruması burada başlıyor.

---

## Case 3 — 5 bloklu zincir kur

### 🎯 Amaç

Genesis'ten sonra **4 blok daha** ekleyerek 5'li bir zincir oluşturmak.

### 💡 Kavram

Her yeni blok bir önceki bloğun hash'ini taşır:

```
Block 0 (genesis) → hash H0
Block 1 (parent: H0) → hash H1
Block 2 (parent: H1) → hash H2
Block 3 (parent: H2) → hash H3
Block 4 (parent: H3) → hash H4
```

Tek yönlü bir tarih dizisi — her halka bir öncekine matematiksel olarak bağlı.

### 💻 Kod

```csharp
var chain = new List<Block>();

// Genesis
var genesis = new Block
{
    Number = 0,
    ParentHash = new byte[32],  // 32 byte sıfır
    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
    Transactions = new List<string> { "Genesis block" }
};
genesis.Hash = genesis.CalculateHash();
chain.Add(genesis);

// 4 yeni blok ekle
var sampleTxs = new[]
{
    new List<string> { "Ali->Beren 10 ETH", "Cem->Defne 5 ETH" },
    new List<string> { "Ege->Fatma 3 ETH" },
    new List<string> { "Gül->Hakan 7 ETH", "Iclal->Jale 2 ETH", "Kemal->Leyla 1 ETH" },
    new List<string> { "Mete->Naz 4 ETH" }
};

for (int i = 0; i < sampleTxs.Length; i++)
{
    var prev = chain.Last();
    var block = new Block
    {
        Number = prev.Number + 1,
        ParentHash = prev.Hash,
        Timestamp = prev.Timestamp + 12, // 12 sn — Ethereum slot süresi
        Transactions = sampleTxs[i]
    };
    block.Hash = block.CalculateHash();
    chain.Add(block);
}

// Yazdır
foreach (var block in chain)
{
    Console.WriteLine($"Block #{block.Number}");
    Console.WriteLine($"  Parent: {block.ParentHashHex()[..18]}...");
    Console.WriteLine($"  Hash:   {block.HashHex()[..18]}...");
    Console.WriteLine($"  TXs:    {block.Transactions.Count} adet");
    Console.WriteLine();
}
```

### 📊 Beklenen çıktı

```
Block #0
  Parent: 0x0000000000000000...
  Hash:   0x3a8e2c19f7d51b0c...
  TXs:    1 adet

Block #1
  Parent: 0x3a8e2c19f7d51b0c...
  Hash:   0xb16f4a8e7c2d309e...
  TXs:    2 adet

Block #2
  Parent: 0xb16f4a8e7c2d309e...
  Hash:   0xe92c7d3a8b1f6045...
  TXs:    1 adet

Block #3
  Parent: 0xe92c7d3a8b1f6045...
  Hash:   0x7d2e4f8a1c9b30e5...
  TXs:    3 adet

Block #4
  Parent: 0x7d2e4f8a1c9b30e5...
  Hash:   0xa1f5b9c8d2e3a7f4...
  TXs:    1 adet
```

Her bloğun `Parent` alanı bir önceki bloğun `Hash` alanına eşit — **hash zinciri** oluştu.

### 💡 Anahtar mesaj

> "**Append-only doğal güvenlik sağlar.**" Yeni blok her zaman zincire eklenir (sona). Aradan bloğa müdahale etmek geriye dönmek demek — ki bunun sonuçlarını birazdan göreceğiz.

---

## Case 4 — Zincir doğrulama

### 🎯 Amaç

Zincirin **bütünlüğünü** programmatik olarak kontrol eden bir fonksiyon yazmak.

### 💡 Kavram

Validator'ın yaptığı iş:

1. Her bloğun hash'ini yeniden hesapla → kayıtla eşleşiyor mu?
2. Her bloğun `parentHash`'i, bir önceki bloğun gerçek hash'ine eşit mi?

İkisi de geçerse zincir tutarlı.

### 💻 Kod

```csharp
bool ValidateChain(List<Block> chain)
{
    for (int i = 0; i < chain.Count; i++)
    {
        // Hash hesaplama testi (byte dizilerini SequenceEqual ile karşılaştır)
        var recalculated = chain[i].CalculateHash();
        if (!recalculated.SequenceEqual(chain[i].Hash))
        {
            var expectedHex = "0x" + chain[i].Hash.ToHex()[..16];
            var actualHex   = "0x" + recalculated.ToHex()[..16];
            Console.WriteLine($"❌ Block {i}: hash uyumsuz! Beklenen: {expectedHex}..., Hesaplanan: {actualHex}...");
            return false;
        }

        // Parent link testi (Genesis hariç)
        if (i > 0 && !chain[i].ParentHash.SequenceEqual(chain[i - 1].Hash))
        {
            Console.WriteLine($"❌ Block {i}: parent link kopuk!");
            return false;
        }
    }

    return true;
}

// Zinciri doğrula
bool isValid = ValidateChain(chain);
Console.WriteLine(isValid
    ? "✅ Zincir geçerli — tüm hash'ler ve parent link'ler tutuyor."
    : "❌ Zincir geçersiz!");
```

### 📊 Beklenen çıktı

```
✅ Zincir geçerli — tüm hash'ler ve parent link'ler tutuyor.
```

### 💡 Anahtar mesaj

> "**Validator'ın işi: hash zincirini yeniden hesapla, eşleştir.**" Bu basit kontrol Ethereum'un binlerce node'un aynı state'e ulaşmasının temeli. Tek bir node bile yalan söylemez — başkaları doğrularken yakalar.

---

## Case 5 — Tampering testi

### 🎯 Amaç

Bir bloğun içeriğini değiştirip zincirin **nasıl çöktüğünü** kanıtlamak.

### 💻 Kod

```csharp
Console.WriteLine("\n=== TAMPERING SENARYOSU ===");
Console.WriteLine("Block 2'deki bir TX değiştirilecek (Ege->Fatma 3 ETH → Ege->Saldırgan 3 ETH)\n");

// Block 2'yi tamper et — TX'i değiştir
chain[2].Transactions[0] = "Ege->Saldırgan 3 ETH";

// Hash'i hâlâ ESKI değer (saldırgan hash'i güncellemedi)
var recalculated2 = chain[2].CalculateHash();
Console.WriteLine($"Block 2 ESKİ hash:  0x{chain[2].Hash.ToHex()[..16]}...");
Console.WriteLine($"Block 2 YENİ hash:  0x{recalculated2.ToHex()[..16]}...");
Console.WriteLine($"Eşleşiyor mu? {chain[2].Hash.SequenceEqual(recalculated2)}");

// Zinciri tekrar doğrula
Console.WriteLine($"\nZincir doğrulama:");
bool isStillValid = ValidateChain(chain);

if (!isStillValid)
{
    Console.WriteLine("\n→ Saldırgan TX'i değiştirdi ama hash'i güncellemeyi unuttu");
    Console.WriteLine("→ Doğrulama hash uyumsuzluğunu yakaladı");
}
```

### 📊 Beklenen çıktı

```
=== TAMPERING SENARYOSU ===
Block 2'deki bir TX değiştirilecek (Ege->Fatma 3 ETH → Ege->Saldırgan 3 ETH)

Block 2 ESKİ hash:  0xe92c7d3a8b1f6045...
Block 2 YENİ hash:  0x4f8a2b1c9d7e3a5...
Eşleşiyor mu? False

Zincir doğrulama:
❌ Block 2: hash uyumsuz! Beklenen: 0xe92c7d3a8b1f6045..., Hesaplanan: 0x4f8a2b1c9d7e3a5...

→ Saldırgan TX'i değiştirdi ama hash'i güncellemeyi unuttu
→ Doğrulama hash uyumsuzluğunu yakaladı
```

### Senaryo 2: Saldırgan hash'i de güncellesin

```csharp
// Saldırgan akıllı davransın - hash'i de güncelle
chain[2].Hash = chain[2].CalculateHash();

Console.WriteLine("\n=== AKILLI SALDIRGAN: hash'i de güncelledi ===\n");
Console.WriteLine($"Block 2 yeni hash:  0x{chain[2].Hash.ToHex()[..16]}...");
Console.WriteLine($"Block 3 parentHash: 0x{chain[3].ParentHash.ToHex()[..16]}...");
Console.WriteLine($"Eşleşiyor mu? {chain[2].Hash.SequenceEqual(chain[3].ParentHash)}");

bool stillValid = ValidateChain(chain);
if (!stillValid)
{
    Console.WriteLine("\n→ Block 2 hash'i güncellendi ama Block 3'ün parentHash referansı ESKİ");
    Console.WriteLine("→ Zincir hâlâ kırık — tüm sonraki blokların parentHash'ini de güncellemek gerek");
}
```

### 📊 Beklenen çıktı

```
=== AKILLI SALDIRGAN: hash'i de güncelledi ===

Block 2 yeni hash:  0x4f8a2b1c9d7e3a5...
Block 3 parentHash: 0xe92c7d3a8b1f6045...
Eşleşiyor mu? False

Zincir doğrulama:
❌ Block 3: parent link kopuk!

→ Block 2 hash'i güncellendi ama Block 3'ün parentHash referansı ESKİ
→ Zincir hâlâ kırık — tüm sonraki blokların parentHash'ini de güncellemek gerek
```

### 💡 Anahtar mesaj

> "**Bir bloğu değiştirmek tüm sonraki blokları yeniden inşa etmektir.**" Saldırgan Block 2'yi değiştirmek isterse, Block 3'ün parentHash'ini, sonra Block 3'ün hash'ini, sonra Block 4'ün parentHash'ini, sonra Block 4'ün hash'ini... domino taşı gibi tüm sonrayı yeniden hesaplamalı.
>
> **Ethereum'da bu astronomik maliyet** çünkü saldırganın hash gücü (PoW) veya stake'i (PoS) tüm ağdan fazla olmalı — pratik imkansız.

---

## Case 6 — State eklemek (balance map)

### 🎯 Amaç

TX'ler işlenince hesap **balance'larının** nasıl güncellendiğini simüle etmek.

### 💡 Kavram

Blockchain ikiye ayrılır:
- **Ledger** = block'lardaki TX tarihçesi (immutable)
- **State** = mevcut durum: kim ne kadar paraya sahip (her blokta güncellenir)

```
state(N) = state(N-1) + her TX uygulanması
```

State Ethereum'da bir Merkle Patricia Trie'da tutulur ve `stateRoot` ile block header'a bağlanır.

### 💻 Kod

```csharp
// Basit state: adres → balance
var state = new Dictionary<string, decimal>();

// Genesis durumu: bazı adreslere başlangıç balance ver
state["Ali"] = 100;
state["Cem"] = 50;
state["Ege"] = 20;
state["Gül"] = 30;
state["Iclal"] = 10;
state["Kemal"] = 15;
state["Mete"] = 25;

Console.WriteLine("=== GENESIS STATE ===");
foreach (var (addr, bal) in state)
{
    Console.WriteLine($"  {addr}: {bal} ETH");
}

// Her TX'i parse edip state'i güncelle
void ApplyTx(string tx, Dictionary<string, decimal> state)
{
    // Basit parse: "X->Y N ETH"
    var parts = tx.Split(' ');
    if (parts.Length < 2) return;
    var addrs = parts[0].Split("->");
    if (addrs.Length != 2) return;

    var from = addrs[0];
    var to = addrs[1];
    var amount = decimal.Parse(parts[1]);

    if (!state.ContainsKey(from) || state[from] < amount)
    {
        Console.WriteLine($"    ⚠️ {tx} REVERT (yetersiz bakiye)");
        return;
    }

    state[from] -= amount;
    if (!state.ContainsKey(to)) state[to] = 0;
    state[to] += amount;
}

// Zinciri sıfırdan replay et — state'i güncelle
state = new Dictionary<string, decimal>
{
    ["Ali"] = 100, ["Cem"] = 50, ["Ege"] = 20,
    ["Gül"] = 30, ["Iclal"] = 10, ["Kemal"] = 15, ["Mete"] = 25
};

foreach (var block in chain.Skip(1)) // genesis'i atla
{
    Console.WriteLine($"\nBlock #{block.Number} TX'leri uygulanıyor:");
    foreach (var tx in block.Transactions)
    {
        Console.WriteLine($"  {tx}");
        ApplyTx(tx, state);
    }
}

Console.WriteLine("\n=== FINAL STATE ===");
foreach (var (addr, bal) in state.OrderBy(kv => kv.Key))
{
    Console.WriteLine($"  {addr}: {bal} ETH");
}
```

### 📊 Beklenen çıktı

```
=== GENESIS STATE ===
  Ali: 100 ETH
  Cem: 50 ETH
  Ege: 20 ETH
  ...

Block #1 TX'leri uygulanıyor:
  Ali->Beren 10 ETH
  Cem->Defne 5 ETH

Block #2 TX'leri uygulanıyor:
  Ege->Fatma 3 ETH

...

=== FINAL STATE ===
  Ali: 90 ETH
  Beren: 10 ETH
  Cem: 45 ETH
  Defne: 5 ETH
  Ege: 17 ETH
  Fatma: 3 ETH
  ...
```

### 💡 Anahtar mesaj

> "**State = block'lardaki TX'leri uygulayarak ulaştığın 'şu an' durumu.**" Tarihçe (ledger) immutable, ama state her blok'ta değişir. Ethereum'un `stateRoot` field'ı bu state Merkle trie'sinin kökünü tutar — herhangi bir node aynı tarihçeyi başlatınca aynı state'e ulaşmalı.

### 📝 Not

Gerçek Ethereum'da state Merkle Patricia Trie'da tutulur, basit Dictionary değil. Ama mantık aynı — TX'ler state geçişleri tetikler, her blok yeni bir state üretir.

---

---

## Tartışma soruları

### S1: Niye block'lar `parentHash` taşıyor, sadece `number` yetmez mi?

Number sadece sıra — bütünlük garanti etmez. Saldırgan "Block #2'yi değiştirip aynı number ile yeni bir zincir kurarım" diyebilir. ParentHash zincirin kriptografik bağı — değiştirmek tüm sonraki hash'leri bozar. Number sadece bir etiket; parentHash matematiksel bağ.

### S2: Append-only sınırlama değil mi? Eski TX silinemiyor?

Tasarım amacı bu. Eğer silebilseydin "geçmişi düzenleyebilirdin" → trustless mimari çöker. Bunun yerine state büyür ama ledger değişmez. Privacy istiyorsan ZK çözümleri (Aztec, Tornado) ekstra katman olarak gelir.

### S3: Validator (PoS) blokları nasıl üretiyor?

RANDAO ile rastgele bir validator seçilir, o blok önerir, attestation alır, yeterli imza varsa "finalize" olur. Bu lab'de blok üretimini basitleştirdik — gerçek konsensus protokolü çok daha karmaşık.

### S4: Bir kontrat çağrısı block'a nasıl yansır?

Kontrat çağrısı bir **TX**'tir. TX block'a girer, EVM execute eder, state değişir (storage update). Block'un `stateRoot` field'ı bu state değişikliğinden sonraki yeni Merkle Patricia trie root'unu tutar.

### S5: Tokenization PoC'sinde bu nasıl çalışacak?

Dias RFID PoC'sinde:
- TX = `registerTag(tagId, location)` çağrısı
- State değişikliği = `tags[tagId] = TagInfo(...)` storage update
- Event emit = `TagRegistered` log'u
- Backend bu event'i `eth_getLogs` ile takip edip kendi PostgreSQL'ini günceller

---

## Kapanış kontrol listesi

Lab bittikten sonra şu cümleleri doğrulayabiliyorsan başarılı:

- ☐ Block = veri (TX) + bağlam (parentHash, number, timestamp)
- ☐ Block hash = tüm alanların keccak256'sı
- ☐ Hash zinciri = her bloğun parent'ının hash'ini taşıması
- ☐ Bir bloğu değiştirmek tüm sonrakileri yeniden inşa etmek demek
- ☐ Append-only mimari immutability'nin garantisi
- ☐ State = TX'lerin uygulanmış hâli (block'larla güncellenir)
- ☐ Ledger immutable, state mutable — iki kavram farklı
- ☐ Validator'ın işi hash zincirini yeniden hesaplayıp doğrulamak

Hepsi ✓ ise: **Bir sonraki lab'a geçebilirsin (State & Account Model).**

---

## Sonraki adım

- **Lab — State & Account** — Balance + nonce ile hesap modeli, gerçek EthECKey ile signed TX.
- **Lab — EVM Observation** — Sepolia'ya bağlan, faucet'ten test ETH al, iki adres arası canlı transfer.
