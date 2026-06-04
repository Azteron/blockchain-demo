# Lab — Merkle Ağacı

Bu lab'de hash fonksiyonunun koleksiyon versiyonu olan **Merkle Ağacı** ile çalışacaksın. 4 yapraklı bir ağaç inşa edip root hesaplayacak, bir yaprak için **proof** üretip doğrulayacak ve OpenZeppelin'in `sortPairs` konvansiyonunu uygulayacaksın.

Bittiğinde şu soruları kendi cümlelerinle cevaplayabileceksin:

- Merkle ağacı niye var — hangi problemi çözüyor?
- Root tek başına ne anlama gelir, niye 32 byte?
- Bir yaprağın "kanıtı" (proof) nedir, kaç hash içerir?
- Niye proof boyutu `log₂(N)` — büyük koleksiyonlar için neden önemli?
- OpenZeppelin niye `sortPairs` istiyor?

---

## İçindekiler

- [Önkoşullar](#önkoşullar)
- [Adım 0 — Yeni proje oluştur](#adım-0--yeni-proje-oluştur)
- [Adım 1 — Nethereum.Util paketini yükle](#adım-1--nethereumutil-paketini-yükle)
- [Case 1 — Yaprak hash'lerini hesapla](#case-1--yaprak-hashlerini-hesapla)
- [Case 2 — İç düğümler ve root](#case-2--i̇ç-düğümler-ve-root)
- [Case 3 — sortPairs konvansiyonu](#case-3--sortpairs-konvansiyonu)
- [Case 4 — Bir yaprak için proof üret](#case-4--bir-yaprak-için-proof-üret)
- [Case 5 — Proof doğrulama](#case-5--proof-doğrulama)
- [Case 6 — Tampered yaprak testi](#case-6--tampered-yaprak-testi)
- [Bonus egzersizler](#bonus-egzersizler)
- [Tartışma soruları](#tartışma-soruları)
- [Kapanış kontrol listesi](#kapanış-kontrol-listesi)

---

## Önkoşullar

| Gereksinim | Kontrol komutu |
|---|---|
| **.NET SDK** | `dotnet --version` |
| Hash lab'ini tamamlamış olmak | — |

.NET SDK yüklü değilse: <https://dotnet.microsoft.com/download>

---

## Adım 0 — Yeni proje oluştur

```bash
mkdir merkle-lab
cd merkle-lab
dotnet new console -n MerkleLab
cd MerkleLab
```

Test et:

```bash
dotnet run
```

`Hello, World!` görüyorsan başarılı.

---

## Adım 1 — Nethereum.Util paketini yükle

```bash
dotnet add package Nethereum.Util
```

`keccak256` Hash lab'inde olduğu gibi `Nethereum.Util.Sha3Keccack`'ten gelir.

---

## Case 1 — Yaprak hash'lerini hesapla

### 🎯 Amaç

4 ayrı veri parçasının hash'ini hesaplayarak **Merkle ağacının yapraklarını** oluşturmak.

### 💡 Kavram

**Merkle Ağacı** = hash'in koleksiyon versiyonu. Birden fazla veriyi tek bir 32-byte "root" ile temsil etmenin yolu.

Ağaç yapısı:

```
                   ROOT
                  /    \
                H12    H34
               /  \    /  \
              H1  H2  H3  H4
              |   |   |   |
             tx1 tx2 tx3 tx4    ← yapraklar (veri)
```

Yapraklar = orijinal verinin hash'i. İç düğümler = altındaki iki düğümün birleştirilmiş hash'i. **Root** = ağacın tek "mührü".

### 💻 Kod

`Program.cs`:

```csharp
using Nethereum.Util;
using System.Text;

var keccak = new Sha3Keccack();

// 4 parça veri (örnek: 4 farklı TX)
string[] data = { "alice", "bob", "charlie", "david" };

// Her veri parçasının hash'i = ağacın yaprakları
byte[][] leaves = new byte[data.Length][];

for (int i = 0; i < data.Length; i++)
{
    leaves[i] = keccak.CalculateHash(Encoding.UTF8.GetBytes(data[i]));
    Console.WriteLine($"H{i+1} (\"{data[i]}\"): 0x{Convert.ToHexString(leaves[i]).ToLower()}");
}
```

### 💻 Çalıştır

```bash
dotnet run
```

### 📊 Beklenen çıktı

```
H1 ("alice"):   0x9c0257114eb9399a2985f8e75dad7600c5d89fe3...
H2 ("bob"):     0x38d18acb67d25c8bb9942764b62f18e17054f66a...
H3 ("charlie"): 0xb3cf2a6dac6b86c8090ff8c8d34f0c1d1fa8c3ed...
H4 ("david"):   0xf09b6c0c1f7ec3937c34d4d6a8d2f8cb6e3e7b4a...
```

Hash değerleri yukarıdakinden farklı olabilir; önemli olan **dört adet 32-byte hash** üretmiş olman.

### 💡 Anahtar mesaj

> "**Yapraklar orijinal verinin hash'i.**" Veri büyük olabilir (bir TX birkaç KB), ama hash 32 byte. Ağacın geri kalanı bu hash'ler üzerine inşa edilir — orijinal veriyi taşımana gerek yok.

### 📝 Not

`Encoding.UTF8.GetBytes()` kullanıyoruz çünkü `Sha3Keccack.CalculateHash` byte dizisi alır. Eğer string olarak versen aynı sonuç çıkar (Nethereum'un overload'ı UTF-8 varsayar) ama explicit yazmak daha güvenli.

---

## Case 2 — İç düğümler ve root

### 🎯 Amaç

Yaprakları çiftlere ayırıp **bir üst seviye** hash'leri üretmek, sonra root'a kadar yukarı çıkmak.

### 💡 Kavram

Her seviye yarıya iner:

```
Seviye 0: H1, H2, H3, H4         (4 yaprak)
            ↓
Seviye 1: H12 = hash(H1 ‖ H2)
          H34 = hash(H3 ‖ H4)    (2 düğüm)
            ↓
Seviye 2: ROOT = hash(H12 ‖ H34)  (1 düğüm — kök)
```

`‖` = bitleri yan yana koy (concatenation). 32 byte + 32 byte = 64 byte → hash'le → 32 byte.

### 💻 Kod

Önceki kodun altına ekle:

```csharp
// İç düğüm fonksiyonu: iki hash'i birleştirip hash'le
byte[] hashPair(byte[] left, byte[] right)
{
    var combined = new byte[64];
    Buffer.BlockCopy(left, 0, combined, 0, 32);
    Buffer.BlockCopy(right, 0, combined, 32, 32);
    return keccak.CalculateHash(combined);
}

// Seviye 1
var H12 = hashPair(leaves[0], leaves[1]);
var H34 = hashPair(leaves[2], leaves[3]);

Console.WriteLine($"\nH12: 0x{Convert.ToHexString(H12).ToLower()}");
Console.WriteLine($"H34: 0x{Convert.ToHexString(H34).ToLower()}");

// Seviye 2 — ROOT
var ROOT = hashPair(H12, H34);
Console.WriteLine($"\nROOT: 0x{Convert.ToHexString(ROOT).ToLower()}");
```

### 📊 Beklenen çıktı

```
H12: 0x3a8e2c19f7d51b0c...
H34: 0xb16f4a8e7c2d309e...

ROOT: 0xe92c7d3a8b1f6045dab2c8e3f9a7d51b0c8f4e2a1d6b9c3e7f5a8d2c4b1e6f3a
```

Bu 32 byte = **dört kelimenin tamamının mührü**. Veriler değişirse root değişir; değişmezse root sabit kalır.

### 💡 Anahtar mesaj

> "**Root = koleksiyonun parmak izi.**" Bir bloktaki 200 TX'in tamamı tek bir 32-byte root ile temsil edilebilir. Block header şişmez. Light client (mobil cüzdan) tüm TX'leri indirmek yerine root'u alır — gerektiğinde tek bir TX için proof ister.

### 📝 Not

`Buffer.BlockCopy` byte dizilerini birleştirmenin en hızlı yolu. Alternatif: LINQ `Concat()` — okunaklı ama daha yavaş. Production'da BlockCopy tercih edilir.

---

## Case 3 — sortPairs konvansiyonu

### 🎯 Amaç

OpenZeppelin'in kullandığı **sortPairs** kuralını uygulayarak ağacı yeniden inşa etmek.

### 💡 Kavram

Yukarıdaki ağaçta `H12 = hash(H1 ‖ H2)` sıralı verdik. Ama verifier bunu doğrularken **"H1 mi solda H2 mi solda?"** bilgisini de bilmeli. Bu yön bilgisini taşımak ek karmaşıklık.

**OpenZeppelin çözümü:** Her zaman **küçük olanı solda** koy — yön bilgisi gerekmesin.

```
hashPair(a, b) = hash(min(a,b) ‖ max(a,b))
```

Bu sayede verifier sadece "iki hash" alıyor, hangisinin solda olduğunu kontrol etmesi gerekmiyor. Solidity tarafında gas tasarrufu, kod sadeliği.

### 💻 Kod

`hashPair` fonksiyonunu güncelle:

```csharp
// sortPairs versiyonu — OpenZeppelin uyumlu
byte[] hashPairSorted(byte[] a, byte[] b)
{
    // Byte-wise karşılaştırma
    int cmp = 0;
    for (int i = 0; i < 32; i++)
    {
        if (a[i] != b[i])
        {
            cmp = a[i] - b[i];
            break;
        }
    }

    byte[] left  = cmp <= 0 ? a : b;
    byte[] right = cmp <= 0 ? b : a;

    var combined = new byte[64];
    Buffer.BlockCopy(left,  0, combined, 0,  32);
    Buffer.BlockCopy(right, 0, combined, 32, 32);
    return keccak.CalculateHash(combined);
}

// Tekrar hesapla — sortPairs ile
var H12_sorted = hashPairSorted(leaves[0], leaves[1]);
var H34_sorted = hashPairSorted(leaves[2], leaves[3]);
var ROOT_sorted = hashPairSorted(H12_sorted, H34_sorted);

Console.WriteLine($"ROOT (sortPairs ile): 0x{Convert.ToHexString(ROOT_sorted).ToLower()}");
```

### 📊 Beklenen çıktı

```
ROOT (sortPairs ile): 0x... (Case 2'den farklı olabilir)
```

> Eğer yaprakların doğal sırası "büyükten küçüğe" gidiyorsa, sortPairs farklı sıra üretir → farklı root. Bu normal.

### 💡 Anahtar mesaj

> "**sortPairs = yön bilgisi olmadan doğrulama.**" Solidity kontratında `MerkleProof.verify(proof, root, leaf)` çağrısı bu kuralı varsayar. **Eğer ağacını sortPairs olmadan kurup OpenZeppelin'le doğrulamaya çalışırsan başarısız olur.**

### 📝 Not

`a[i] - b[i]` byte karşılaştırması byte-wise (0-255 aralığı). Yukarıdaki for döngüsü `BigInteger` veya `Span<byte>.SequenceCompareTo` ile de yapılabilir — sadeleştirme amaçlı manuel yazıldı.

---

## Case 4 — Bir yaprak için proof üret

### 🎯 Amaç

"Charlie" yaprağının ağaca ait olduğunu kanıtlamak için gereken **minimum hash listesini** çıkarmak.

### 💡 Kavram

**Merkle Proof** = bir yaprağı root'a bağlayan **kardeş hash'ler listesi**. Tüm ağacı paylaşmadan, sadece "bu yaprak ait" kanıtı veren minimum veri.

Charlie (H3) için proof'u düşün:

```
                   ROOT
                  /    \
                H12    H34          ← proof'a H12 lazım
               /  \    /  \
              H1  H2  H3  H4         ← proof'a H4 lazım
                       ↑
                    "ben buyum"
```

Proof = `[H4, H12]` (2 hash).

Yaprak sayısı `N` → proof boyutu `log₂(N)`. 4 yaprak → 2 hash. 1.024 yaprak → 10 hash. 1 milyon yaprak → sadece 20 hash.

### 💻 Kod

```csharp
// Charlie'nin (index 2) proof'u
// Path: H4 (yaprak seviyesi kardeşi) + H12 (üst seviye kardeşi)
byte[][] proof = new byte[][]
{
    leaves[3],  // H4 — Charlie'nin kardeşi (yaprak seviyesi)
    H12_sorted, // H12 — Charlie'nin üst seviyedeki kardeşi
};

Console.WriteLine("Charlie için proof:");
for (int i = 0; i < proof.Length; i++)
{
    Console.WriteLine($"  [{i}]: 0x{Convert.ToHexString(proof[i]).ToLower()}");
}
Console.WriteLine($"\nProof boyutu: {proof.Length} hash (= log₂(4))");
```

### 📊 Beklenen çıktı

```
Charlie için proof:
  [0]: 0xf09b6c0c1f7ec3937c34d4d6a8d2f8cb6e3e7b4a...  (H4)
  [1]: 0x3a8e2c19f7d51b0c...                          (H12)

Proof boyutu: 2 hash (= log₂(4))
```

### 💡 Anahtar mesaj

> "**1 milyon yaprakta sadece 20 hash proof.**" Bu logaritmik ölçeklenme blockchain'in **light client** mimarisinin temeli — telefon, tarayıcı, IoT cihazlar tüm zinciri indirmeden tek bir TX'in geçerliliğini kanıtlayabilir.

### 📊 Proof boyutu ölçeklenmesi

| Yaprak sayısı | Proof boyutu | Açıklama |
|---|---|---|
| 4 | 2 hash | Bu örnek |
| 1.024 | 10 hash | log₂(1024) |
| 1.048.576 | 20 hash | 1M TX'in proof'u 20 × 32 byte = **640 byte** |
| 1.073.741.824 | 30 hash | 1 milyar TX, ~1 KB proof |

---

## Case 5 — Proof doğrulama

### 🎯 Amaç

Bir verifier rolünde proof'u kullanarak yaprağın root'a ait olduğunu **bağımsız olarak** kanıtlamak.

### 💡 Kavram

Verifier'ın elinde sadece:
- ROOT (her node biliyor — block header'dan)
- Yaprak değeri ("charlie")
- Proof ([H4, H12])

Verifier ağacın tamamını bilmiyor. Adımları takip ederek root'a yukarı çıkar:

```
1. computed = hash("charlie") = H3
2. computed = hashPair(computed, H4) = H34
3. computed = hashPair(computed, H12) = ROOT?
4. Karşılaştır: computed == ROOT mu?
```

Eğer eşleşirse → yaprak ağaca ait. Eşleşmezse → yaprak ya değişmiş ya da proof yanlış.

### 💻 Kod

```csharp
bool verifyProof(byte[] leaf, byte[][] proof, byte[] root)
{
    byte[] computed = leaf;

    foreach (var sibling in proof)
    {
        computed = hashPairSorted(computed, sibling);
    }

    // Byte-wise karşılaştırma
    if (computed.Length != root.Length) return false;
    for (int i = 0; i < computed.Length; i++)
    {
        if (computed[i] != root[i]) return false;
    }
    return true;
}

// Charlie'yi doğrula
var charlieLeaf = keccak.CalculateHash(Encoding.UTF8.GetBytes("charlie"));
bool isValid = verifyProof(charlieLeaf, proof, ROOT_sorted);

Console.WriteLine($"Charlie proof geçerli mi? {isValid}");
```

### 📊 Beklenen çıktı

```
Charlie proof geçerli mi? True
```

### 💡 Anahtar mesaj

> "**Verifier ağacı bilmiyor, sadece root'u biliyor.**" Bu asimetri Merkle'ın gücü — koleksiyon ne kadar büyük olursa olsun, doğrulama maliyeti logaritmik.

### 📝 Not

OpenZeppelin'in `MerkleProof.sol` kontratının `verify()` fonksiyonu tam bu mantığı uygular — sadece bu kodun Solidity versiyonu.

---

## Case 6 — Tampered yaprak testi

### 🎯 Amaç

Yaprak değeri **tek karakter** değişse proof'un başarısız olduğunu görmek.

### 💻 Kod

```csharp
// "charlie" yerine "charliee" (typo)
var tamperedLeaf = keccak.CalculateHash(Encoding.UTF8.GetBytes("charliee"));

// Aynı proof'u kullan
bool isValidTampered = verifyProof(tamperedLeaf, proof, ROOT_sorted);

Console.WriteLine($"Tampered (\"charliee\") proof geçerli mi? {isValidTampered}");
```

### 📊 Beklenen çıktı

```
Tampered ("charliee") proof geçerli mi? False
```

### 💡 Anahtar mesaj

> "**Tek harf değişse root tutmuyor.**" Bu Merkle'ın **tamper-evidence** özelliği — koleksiyondaki en küçük değişiklik bile root'u değiştirir, doğrulama hemen başarısız olur. Veri bütünlüğü garantisi.

---

## Bonus egzersizler

### 🎯 Bonus 1 — 8 yapraklı ağaç

Ağacı 8 yaprağa genişlet, proof boyutunun **3 hash** olduğunu göster (log₂(8) = 3).

İpucu: 8 yaprak → 4 seviye 1 düğümü → 2 seviye 2 düğümü → 1 root.

### 🎯 Bonus 2 — Wrong proof testi

Doğru yaprak + **kasten yanlış proof** ver. Verify başarısız olmalı.

```csharp
// proof[0]'ı bozalım — random bytes
proof[0] = new byte[32];
new Random().NextBytes(proof[0]);

bool wrongProof = verifyProof(charlieLeaf, proof, ROOT_sorted);
Console.WriteLine($"Yanlış proof geçerli mi? {wrongProof}");  // False olmalı
```

### 🎯 Bonus 3 — Tek yapraklı ağaç

Sadece 1 yaprak için Merkle ağacı çalışır mı? Proof boyutu nedir?

İpucu: 0 hash. Yaprak hash'i zaten root.

### 🎯 Bonus 4 — Tek sayıda yaprak (3 yaprak)

3 yaprak için ağaç nasıl kurulur? OpenZeppelin'in çözümü: **son yaprağı kendisi ile eşle** veya **son düğümü tek bırak**. Hangisini seçtiğin doğrulama kuralını etkiler.

---

## Tartışma soruları

### S1: Niye proof boyutu `log₂(N)`?

Her ağaç seviyesinde düğüm sayısı yarıya iner. N yaprak → log₂(N) seviye. Her seviyede yaprak için **bir kardeş hash** gerekir → toplam log₂(N) hash. Bu Merkle'ın matematiksel temeli.

### S2: OpenZeppelin niye `sortPairs` istiyor?

Verifier basitleştirmek için. Eğer sıralı kural olmasa, proof her hash için "ben solda mıyım sağda mıyım?" bilgisi de taşımalı. sortPairs ile bu bilgiye gerek kalmaz — gas tasarrufu ve kod sadeliği.

### S3: Merkle tree blockchain'de nerede kullanılır?

- **Transaction Merkle root** — block header'da, bloktaki tüm TX'lerin "mührü"
- **State Merkle Patricia Trie** — Ethereum'da account state'in root'u
- **Receipt Merkle root** — TX receipt'lerinin root'u (logsBloom ile birlikte event sorgu için)
- **Tokenization whitelist** — büyük katılımcı listesi için on-chain doğrulama (Merkle airdrop pattern)

### S4: Merkle proof'u kontrat üzerinden mi yoksa off-chain mi doğrularız?

İkisi de — duruma göre. Smart contract'ta `MerkleProof.verify()` ile **on-chain** doğrulama (gas ödenir ama trustless). Light client'lar **off-chain** doğrulama (bedava ama RPC node'a güven gerekir).

---

## Kapanış kontrol listesi

Lab bittikten sonra şu cümleleri doğrulayabiliyorsan başarılı:

- ☐ Merkle ağacı = hash'in koleksiyon versiyonu
- ☐ Root = tüm koleksiyonun 32-byte fingerprint'i
- ☐ Proof = yaprağı root'a bağlayan kardeş hash listesi
- ☐ Proof boyutu `log₂(N)` — 1M yaprakta 20 hash
- ☐ OpenZeppelin uyumluluğu için **sortPairs** zorunlu
- ☐ Yaprak değiştiyse proof başarısız (tamper-evidence)
- ☐ Light client mimarinin matematiksel temeli Merkle

Hepsi ✓ ise: **Bir sonraki lab'a geçebilirsin (ECDSA / İmza).**

---

## Sonraki adım

- **Lab — ECDSA & İmza** — keccak256'yı dijital imza ile birleştirmek. Bir mesaj imzala, doğrula, tamper test yap.
- **Lab — Cüzdan & Mnemonic** — Hash'in adres üretimindeki rolü.
- **Lab — Blockchain Anatomisi** — Hash zincirinin nasıl immutability sağladığını simüle et.
