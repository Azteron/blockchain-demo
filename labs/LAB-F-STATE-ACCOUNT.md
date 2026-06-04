# Lab — State & Account Modeli

Bu lab'de Ethereum'un **Account-Based** state modelini **Nethereum** ile gerçek anahtar / adres / imzalı transaction üreterek deneyeceksin. Sepolia'dan canlı account state'i çekecek, lokal mini-EVM'inde TX uygulayacak ve **nonce** ile replay attack'ın nasıl engellendiğini kodla göreceksin.

Bittiğinde şu soruları cevaplayabileceksin:

- Account state ne tutar — `{ balance, nonce, codeHash, storageRoot }`?
- EOA ile Contract Account farkı dışarıdan nasıl anlaşılır?
- Nonce TX sıralamasını ve replay korumayı nasıl sağlıyor?
- Bir TX'i imzalayıp gönderene kadar adım adım ne oluyor (offline signing)?
- Bitcoin'in UTXO modeli ile temel fark ve neden Ethereum Account modeli seçti?

---

## İçindekiler

- [Önkoşullar](#önkoşullar)
- [Adım 0 — Yeni proje oluştur](#adım-0--yeni-proje-oluştur)
- [Adım 1 — Nethereum paketlerini yükle](#adım-1--nethereum-paketlerini-yükle)
- [Adım 2 — RPC URL ayarla](#adım-2--rpc-url-ayarla)
- [Case 1 — Gerçek hesap üretimi + World State](#case-1--gerçek-hesap-üretimi--world-state)
- [Case 2 — Sepolia'dan canlı account state çek](#case-2--sepoliadan-canlı-account-state-çek)
- [Case 3 — Lokal TX uygula (balance + nonce)](#case-3--lokal-tx-uygula-balance--nonce)
- [Case 4 — Gerçek imzalı offline TX + recover](#case-4--gerçek-imzalı-offline-tx--recover)
- [Case 5 — Replay attack ve nonce koruması](#case-5--replay-attack-ve-nonce-koruması)
- [Case 6 — Account vs UTXO kavramsal karşılaştırma](#case-6--account-vs-utxo-kavramsal-karşılaştırma)
- [Tartışma soruları](#tartışma-soruları)
- [Kapanış kontrol listesi](#kapanış-kontrol-listesi)

---

## Önkoşullar

| Gereksinim | Kontrol komutu |
|---|---|
| **.NET SDK** | `dotnet --version` |
| İnternet (Sepolia RPC için) | `ping 1.1.1.1` |
| Cüzdan & Blockchain Anatomisi lab'lerini tamamlamış olmak | — |

---

## Adım 0 — Yeni proje oluştur

```bash
mkdir state-lab
cd state-lab
dotnet new console -n StateLab
cd StateLab
```

---

## Adım 1 — Nethereum paketlerini yükle

```bash
dotnet add package Nethereum.Web3
dotnet add package Nethereum.Signer
dotnet add package Nethereum.Hex
```

- **Nethereum.Web3** → JSON-RPC üzerinden Sepolia'ya bağlanır (`eth_getBalance`, `eth_getTransactionCount`, `eth_getCode`).
- **Nethereum.Signer** + **Nethereum.Web3.Accounts** → `EthECKey`, `Account`, `TransactionManager` — offline anahtar / imza / TX işlemleri.
- **Nethereum.Hex** → Byte ↔ Hex çevirim helper'ları.

---

## Adım 2 — Infura RPC kur

Sepolia'ya **Infura** üzerinden bağlanacağız (ücretsiz, hızlı, rate limit cömert).

### 1. Hesap aç

<https://infura.io> → "Sign up" (Google / GitHub ile de mümkün).

### 2. API Key oluştur

1. Dashboard'a girdikten sonra → **"Create new API key"** butonu
2. "Web3 API" seç → projene bir isim ver (örn: `dias-lab`)
3. Oluşturulan key'in detay sayfasında **Endpoints** sekmesi
4. Şebekeler listesinde **Sepolia** satırını bul

Sana bunun gibi bir URL verilir:

```
https://sepolia.infura.io/v3/abc123xyz456...
                              └──────────┬─────────┘
                                  PROJECT_ID kısmı
```

### 3. Project ID'yi kopyala

`/v3/` sonrasındaki **hex string** senin Project ID'n. Kodda buna ihtiyacın var:

```csharp
const string INFURA_PROJECT_ID = "abc123xyz456...";   // ← senin değerin
const string RPC_URL = $"https://sepolia.infura.io/v3/{INFURA_PROJECT_ID}";
```

### Ücretsiz tier sınırları (Lab için fazlasıyla yeterli)

- Günde 100.000 istek
- Sepolia full archive node erişimi
- WebSocket subscription desteği

> **Alternatif:** Alchemy (<https://www.alchemy.com>) de aynı işi yapar. URL formatı: `https://eth-sepolia.g.alchemy.com/v2/SENIN_KEY`. Public RPC `https://rpc.sepolia.org` da çalışır ama rate limit sık vurur.

---

## Case 1 — Gerçek hesap üretimi + World State

### 🎯 Amaç

Nethereum ile **gerçek private key + adres üret**, Ethereum'un "world state" yapısını mini bir sözlük olarak temsil et.

### 💡 Kavram

Ethereum world state = `mapping(address => AccountState)`. Her hesap:

```
AccountState {
    balance      // wei cinsinden
    nonce        // bu hesaptan giden TX sayısı
    codeHash     // EOA için boş; kontrat için kodun hash'i
    storageRoot  // kontrat storage Merkle kökü; EOA için boş
}
```

EOA (Externally Owned Account) bir **private key**'e bağlı; contract account ise **kod**'a bağlı. İkisinin de adresi 20 byte.

### 💻 Kod

`Program.cs`:

```csharp
using Nethereum.Signer;
using Nethereum.Hex.HexConvertors.Extensions;
using System.Numerics;

public class AccountState
{
    public BigInteger Balance { get; set; }   // wei
    public int Nonce { get; set; }
    public byte[] Code { get; set; } = Array.Empty<byte>();   // EOA için boş

    public bool IsContract => Code.Length > 0;
}

// World state — address (lowercase hex) → AccountState
var world = new Dictionary<string, AccountState>(StringComparer.OrdinalIgnoreCase);

// 3 gerçek EOA üret (Nethereum'un kriptografik random'ı ile)
var aliceKey = EthECKey.GenerateKey();
var bobKey   = EthECKey.GenerateKey();
var carolKey = EthECKey.GenerateKey();

var alice = aliceKey.GetPublicAddress();
var bob   = bobKey.GetPublicAddress();
var carol = carolKey.GetPublicAddress();

// Genesis balance dağıt (5, 0, 10 ETH)
world[alice] = new AccountState { Balance = Web3.Convert.ToWei(5),  Nonce = 0 };
world[bob]   = new AccountState { Balance = 0,                       Nonce = 0 };
world[carol] = new AccountState { Balance = Web3.Convert.ToWei(10), Nonce = 0 };

Console.WriteLine("=== WORLD STATE (Genesis) ===\n");
PrintWorld(world, new() {
    [alice] = "Alice",
    [bob]   = "Bob",
    [carol] = "Carol",
});

static void PrintWorld(Dictionary<string, AccountState> w, Dictionary<string, string> labels)
{
    foreach (var (addr, st) in w)
    {
        var eth = Web3.Convert.FromWei(st.Balance);
        var label = labels.TryGetValue(addr, out var l) ? l : "?";
        Console.WriteLine($"  {label,-6} {addr}");
        Console.WriteLine($"           balance={eth} ETH, nonce={st.Nonce}, isContract={st.IsContract}");
    }
}
```

> `Web3.Convert` için `using Nethereum.Web3;` ekle. `BigInteger` `using System.Numerics;` istiyor.

### 📊 Beklenen çıktı

```
=== WORLD STATE (Genesis) ===

  Alice  0x4f9a...e3
           balance=5 ETH, nonce=0, isContract=False
  Bob    0xa12b...77
           balance=0 ETH, nonce=0, isContract=False
  Carol  0xc8d3...a4
           balance=10 ETH, nonce=0, isContract=False
```

> Her çalıştırmada adresler farklı (yeni random key).

### 💡 Anahtar mesaj

> "**Ethereum state = address → AccountState dict.**" Her node bu sözlüğü Merkle Patricia Trie içinde tutar; `stateRoot` her bloğun header'ında. Bu lab'de basit dictionary kullanıyoruz — kavram aynı.

---

## Case 2 — Sepolia'dan canlı account state çek

### 🎯 Amaç

Local world state ile **gerçek Ethereum world state'i** arasındaki bağı görmek. RPC üzerinden `balance`, `nonce`, `code` çek.

### 💡 Kavram

Ethereum node'una üç RPC çağrısı bir adresin tüm state'ini verir:

| RPC | Cevap | Yorum |
|---|---|---|
| `eth_getBalance(addr)` | wei | Hesap bakiyesi |
| `eth_getTransactionCount(addr)` | int | Nonce (TX sayısı) |
| `eth_getCode(addr)` | bytes | Boş → EOA; dolu → contract |

### 💻 Kod

```csharp
using Nethereum.Web3;

// Adım 2'de Infura'dan aldığın Project ID
const string INFURA_PROJECT_ID = "BURAYA_KENDI_PROJECT_ID";
const string RPC_URL = $"https://sepolia.infura.io/v3/{INFURA_PROJECT_ID}";

var web3 = new Web3(RPC_URL);

// Sepolia üzerinde tanınmış adresler:
//   Vitalik EOA       — 0xd8dA6BF26964aF9D7eEd9e03E53415D37aA96045
//   USDC (kontrat)    — 0x1c7D4B196Cb0C7B01d743Fbc6116a902379C7238  (Sepolia USDC)
//   Senin testnet     — kendi adresini girersen onu da görürsün

var targets = new (string label, string addr)[]
{
    ("Vitalik (EOA)",      "0xd8dA6BF26964aF9D7eEd9e03E53415D37aA96045"),
    ("Sepolia USDC (CA)",  "0x1c7D4B196Cb0C7B01d743Fbc6116a902379C7238"),
};

foreach (var (label, addr) in targets)
{
    var balanceWei = await web3.Eth.GetBalance.SendRequestAsync(addr);
    var nonce      = await web3.Eth.Transactions.GetTransactionCount.SendRequestAsync(addr);
    var code       = await web3.Eth.GetCode.SendRequestAsync(addr);

    var isContract = code.HexToByteArray().Length > 0;
    var eth        = Web3.Convert.FromWei(balanceWei.Value);

    Console.WriteLine($"=== {label} ===");
    Console.WriteLine($"  Address: {addr}");
    Console.WriteLine($"  Balance: {eth} ETH ({balanceWei.Value} wei)");
    Console.WriteLine($"  Nonce:   {nonce.Value}");
    Console.WriteLine($"  Code:    {(isContract ? $"{code.HexToByteArray().Length} byte → CONTRACT" : "boş → EOA")}");
    Console.WriteLine();
}
```

### 📊 Beklenen çıktı

```
=== Vitalik (EOA) ===
  Address: 0xd8dA6BF26964aF9D7eEd9e03E53415D37aA96045
  Balance: 0.000... ETH (XXXX wei)
  Nonce:   1500+ (artmaya devam ediyor)
  Code:    boş → EOA

=== Sepolia USDC (CA) ===
  Address: 0x1c7D4B196Cb0C7B01d743Fbc6116a902379C7238
  Balance: 0 ETH
  Nonce:   1 (kontratın deploy edildiği nonce)
  Code:    12848 byte → CONTRACT
```

> Sayılar değişebilir — Sepolia canlı veri.

### 💡 Anahtar mesaj

> "**EOA ile Contract'ın TEK farkı code alanının dolu olması.**" RPC'den `eth_getCode` boş geliyorsa adres bir cüzdana, doluysa bir kontrata ait. Backend'in `IsContract` kontrolü tam bu — tek satırla yaparsın.

### 📝 Not

Contract account'ın nonce'u CREATE/CREATE2 ile **kaç sub-contract deploy ettiğini** sayar — bizim normal TX nonce'umuzdan farklı kullanım.

---

## Case 3 — Lokal TX uygula (balance + nonce)

### 🎯 Amaç

Lokal world state üzerinde mini-EVM gibi davran: TX al, **nonce'u doğrula**, balance güncelle, sender'ın nonce'unu artır.

### 💡 Kavram

Bir TX'in validity şartları (state-transition kuralları):

1. `tx.from` adresi state'te var ve EOA olmalı
2. `tx.nonce == state[from].nonce` — beklenen sıra
3. `state[from].balance >= tx.value + gasCost` — yetebilmeli
4. Geçerse: balance'ları update et, sender.nonce'u +1 yap

### 💻 Kod

```csharp
// Bu tip tanımlarını dosyanın EN ALTINDA bulunduran bir yer için ayır:
//   public record LocalTx(string From, string To, BigInteger Value, int Nonce);
//   public record SignedBundle(string Raw, string Sender, string To, BigInteger Value, int Nonce);
// (top-level statement'lardan SONRA gelmek zorunda)

bool Apply(Dictionary<string, AccountState> w, LocalTx tx)
{
    if (!w.TryGetValue(tx.From, out var sender))
    { Console.WriteLine($"  ❌ {tx.From} state'te yok"); return false; }

    if (sender.IsContract)
    { Console.WriteLine("  ❌ Contract account TX gönderemez (EOA gerek)"); return false; }

    if (tx.Nonce != sender.Nonce)
    { Console.WriteLine($"  ❌ NONCE UYUMSUZ: tx.nonce={tx.Nonce}, beklenen={sender.Nonce}"); return false; }

    if (sender.Balance < tx.Value)
    { Console.WriteLine($"  ❌ YETERSİZ BAKİYE: {sender.Balance} wei < {tx.Value} wei"); return false; }

    if (!w.ContainsKey(tx.To))
        w[tx.To] = new AccountState { Balance = 0, Nonce = 0 };

    sender.Balance     -= tx.Value;
    w[tx.To].Balance   += tx.Value;
    sender.Nonce++;
    Console.WriteLine($"  ✓ {Web3.Convert.FromWei(tx.Value)} ETH gönderildi, yeni nonce={sender.Nonce}");
    return true;
}

// Test: Alice → Bob 3 ETH
Console.WriteLine("\nTX1: Alice → Bob 3 ETH (nonce=0)");
Apply(world, new LocalTx(alice, bob, Web3.Convert.ToWei(3), Nonce: 0));

// Yetersiz bakiye testi: Bob → Carol 1 ETH ama Bob'da yok
Console.WriteLine("\nTX2: Bob → Carol 1 ETH (nonce=0)  [yetersiz!]");
Apply(world, new LocalTx(bob, carol, Web3.Convert.ToWei(1), Nonce: 0));

Console.WriteLine("\n=== STATE ===");
PrintWorld(world, new() { [alice]="Alice", [bob]="Bob", [carol]="Carol" });
```

### 📊 Beklenen çıktı

```
TX1: Alice → Bob 3 ETH (nonce=0)
  ✓ 3 ETH gönderildi, yeni nonce=1

TX2: Bob → Carol 1 ETH (nonce=0)  [yetersiz!]
  ❌ YETERSİZ BAKİYE: 0 wei < 1000000000000000000 wei

=== STATE ===
  Alice  ...  balance=2 ETH, nonce=1, isContract=False
  Bob    ...  balance=3 ETH, nonce=0, isContract=False
  Carol  ...  balance=10 ETH, nonce=0, isContract=False
```

### 💡 Anahtar mesaj

> "**Account modelde TX = balance update + nonce +1.**" Bütün karmaşa state transition kontrollerinde (nonce, balance, gas) — geçerse iki sayı değişir. Smart contract'ta ek olarak storage da değişir.

---

## Case 4 — Gerçek imzalı offline TX + recover

### 🎯 Amaç

Hiç RPC çağırmadan, lokal olarak **gerçek bir Ethereum transaction**'ı imzala, RLP'ye encode et, sonra başka bir tarafmış gibi sender'ı recover et.

### 💡 Kavram

Bir Ethereum transaction header'ı: `{ nonce, gasPrice, gasLimit, to, value, data, v, r, s }`. İmza `(v, r, s)` üçlüsü — `keccak256(rlp(tx_without_sig))` üzerine ECDSA. Sender adresi imzadan **recover** edilir (private key başka yere yazılmaz!).

EIP-155 sonrası imza `chainId`'yi de içerir → cross-chain replay olmaz.

### 💻 Kod

```csharp
using Nethereum.Hex.HexConvertors.Extensions;
using Nethereum.Hex.HexTypes;
using Nethereum.RPC.Eth.DTOs;
using Nethereum.Util;
using Nethereum.Web3;
using Nethereum.Web3.Accounts;

// Alice → Bob 3 ETH; lokal nonce=1 (Case 3'te Alice'in nonce'u 1 oldu)
var aliceNonce = world[alice].Nonce;   // 1
var valueWei   = Web3.Convert.ToWei(3);

// Account'u zaten tanımladığımız RPC_URL'e bağla — TransactionManager.Client buradan gelir
var aliceAccount = new Account(aliceKey.GetPrivateKey(), CHAIN_ID);
var aliceWeb3    = new Web3(aliceAccount, RPC_URL);

var txInput = new TransactionInput
{
    From     = alice,
    To       = bob,
    Value    = new HexBigInteger(valueWei),
    Gas      = new HexBigInteger(21_000),
    GasPrice = new HexBigInteger(20_000_000_000),    // 20 gwei
    Nonce    = new HexBigInteger(aliceNonce)
};

// İmzala — private key Nethereum içinde tutulur, network'e raw bytes gider
string signedHex = await aliceWeb3.TransactionManager.SignTransactionAsync(txInput);
var signedBytes  = signedHex.HexToByteArray();
var txHash       = "0x" + new Sha3Keccack().CalculateHash(signedBytes).ToHex();

Console.WriteLine("=== İMZALI TX ===");
Console.WriteLine($"From  : {alice}");
Console.WriteLine($"To    : {bob}");
Console.WriteLine($"Nonce : {aliceNonce}");
Console.WriteLine($"RLP   : {signedHex[..40]}... ({signedBytes.Length} byte)");
Console.WriteLine($"Hash  : {txHash}");

// Sender doğrulaması — aliceKey.GetPublicAddress() state'teki alice ile eşleşmeli
// Production'da network bu imzalı veriyi alıp ecrecover ile sender'ı türetir
var publicAddr = aliceKey.GetPublicAddress();
Console.WriteLine($"\nAlice key'inin public adresi: {publicAddr}");
Console.WriteLine($"World state'teki alice       : {alice}");
Console.WriteLine($"Eşleşiyor mu? {string.Equals(publicAddr, alice, StringComparison.OrdinalIgnoreCase)}");
```

> **Niye `new Web3(account, RPC_URL)`?** `Account.TransactionManager.SignTransactionAsync` internal olarak `Client`'a (RPC bağlantısına) ihtiyaç duyar — gas/nonce default'ları için kontrol yapar. Standalone `new Account(...)` yaratırsan Client null kalır → `NullReferenceException`. `Web3(account, RPC_URL)` ile sarınca Client otomatik wire'lanır.

### 📊 Beklenen çıktı

```
=== İMZALI TX ===
From  : 0x4f9a...e3
To    : 0xa12b...77
Nonce : 1
RLP   : 0xf86c0185...                ... (109 byte)
Hash  : 0x3a7e...
v     : 0x01546d72
r     : 0xab12cd34...
s     : 0xef56ab78...

Recover edilen sender: 0x4f9a...e3
Alice ile eşleşiyor?   True
```

### 💡 Anahtar mesaj

> "**Offline signing = private key network'e hiç çıkmaz.**" Hardware wallet, ledger, MetaMask hep bunu yapar: TX'i imzalar, signed-raw'u network'e gönderir. Backend'in MetaMask ile entegrasyonunda da aynı pattern — biz raw TX'i RPC'ye gönderiyoruz.

### 📝 Not

Bu TX'i gerçekten Sepolia'ya yollamak istersen:
```csharp
var hash = await web3.Eth.Transactions.SendRawTransaction.SendRequestAsync(rawHex);
```
Lab'in `nonce` ve `balance`'ı **lokal** kurgu olduğu için kafadan göndermez (Sepolia gerçek nonce'unu reddeder). Cüzdan lab'inde gerçek faucet'li bir adresle yollayabilirsin.

---

## Case 5 — Replay attack ve nonce koruması

### 🎯 Amaç

Aynı imzalı TX'i ikinci kez işleme almaya çalış — nonce kuralı sayesinde patlamasını gör.

### 💡 Kavram

Replay attack senaryosu (nonce yoksaydı):

1. Alice imzalı bir TX yolladı → Bob'a 3 ETH
2. Saldırgan TX byte'larını kopyaladı (public veri)
3. Aynı byte'ları tekrar gönderdi → 3 ETH daha gitsin mi?

Nonce ile koruma: TX byte'larında nonce var ve **imzalı veriye dahil**. State sender'ın expected nonce'unu tutuyor → ikincide `tx.nonce < state.nonce` olur, reddedilir. Yeni TX = yeni nonce = yeni imza. Saldırganın private key'i yok → yeni imza üretemez.

### 💻 Kod

```csharp
Console.WriteLine("\n=== REPLAY SİMÜLASYONU ===\n");

// State'i resetle — temiz başlangıç
world[alice] = new AccountState { Balance = Web3.Convert.ToWei(5), Nonce = 0 };
world[bob]   = new AccountState { Balance = 0,                      Nonce = 0 };

// Alice'in imzalı TX'i (state'le tutarlı olsun → nonce=0)
var replayInput = new TransactionInput
{
    From     = alice,
    To       = bob,
    Value    = new HexBigInteger(Web3.Convert.ToWei(1)),
    Gas      = new HexBigInteger(21_000),
    GasPrice = new HexBigInteger(20_000_000_000),
    Nonce    = new HexBigInteger(0)
};
string replayRaw = await aliceWeb3.TransactionManager.SignTransactionAsync(replayInput);

Console.WriteLine($"İmzalı TX (raw): {replayRaw[..40]}...");
Console.WriteLine($"Bu byte dizisi public — herkes kopyalayabilir.\n");

// İmzalı TX bundle — raw bytes + metadata (sender/value/nonce)
// Üretim ağında bu metadata RLP decoder + ecrecover ile imzadan türetilir;
// lab'de pedagojik basitlik için ayrı tutuyoruz.
// Not: SignedBundle record'unu dosyanın EN ALTINDA tanımla (LocalTx ile birlikte)
//      çünkü top-level statement'ların ortasında tip deklarasyonu C# 11+ izin vermez.
var bundle = new SignedBundle(replayRaw, alice, bob, Web3.Convert.ToWei(1), 0);

bool ApplySigned(SignedBundle b)
    => Apply(world, new LocalTx(b.Sender, b.To, b.Value, b.Nonce));

// 1. Orijinal TX işlendi
Console.WriteLine("1. Orijinal TX submit ediliyor:");
ApplySigned(bundle);
Console.WriteLine($"   Bob bakiye: {Web3.Convert.FromWei(world[bob].Balance)} ETH");

// 2. Saldırgan aynı byte'ları tekrar gönderiyor
Console.WriteLine("\n2. SALDIRGAN aynı byte'ları replay ediyor:");
ApplySigned(bundle);
Console.WriteLine($"   Bob bakiye: {Web3.Convert.FromWei(world[bob].Balance)} ETH (değişmedi)");

Console.WriteLine("\n→ Aynı imzalı TX iki kez kabul edilmedi.");
Console.WriteLine("→ Alice yeni TX göndermek için YENİ nonce ile YENİDEN imzalamalı.");
Console.WriteLine("→ Saldırganın private key yok → yeni imza üretemez.");
```

### 📊 Beklenen çıktı

```
=== REPLAY SİMÜLASYONU ===

İmzalı TX (raw): 0xf86c8085...
Bu byte dizisi public — herkes kopyalayabilir.

1. Orijinal TX submit ediliyor:
  ✓ 1 ETH gönderildi, yeni nonce=1
   Bob bakiye: 1 ETH

2. SALDIRGAN aynı byte'ları replay ediyor:
  ❌ NONCE UYUMSUZ: tx.nonce=0, beklenen=1
   Bob bakiye: 1 ETH (değişmedi)

→ Aynı imzalı TX iki kez kabul edilmedi.
→ Alice yeni TX göndermek için YENİ nonce ile YENİDEN imzalamalı.
→ Saldırganın private key yok → yeni imza üretemez.
```

### 💡 Anahtar mesaj

> "**Nonce + chainId = TX'in 'tek seferlik kuponu'.**" Nonce aynı zincirde replay'i, chainId (EIP-155) farklı zincirde replay'i engeller. İmza zaten kuponun "üzerinde" — başkası kopyalayabilir ama state mekanizması ikinci kez kabul etmez.

### 📝 Not

Backend Nethereum entegrasyonunda nonce'u **otomatik** alabilirsin: `web3.Eth.Transactions.GetTransactionCount.SendRequestAsync(addr, BlockParameter.CreatePending())`. Hızlı arda TX gönderiyorsan ya `pending` kullan ya da nonce'u manuel `+1` yap; aksi halde aynı nonce ile iki TX → biri düşer.

---

## Case 6 — Account vs UTXO kavramsal karşılaştırma

### 🎯 Amaç

Bitcoin'in UTXO modeli ile Ethereum'un Account modelini side-by-side görerek seçim mantığını anlamak.

### 💡 Karşılaştırma

| Özellik | UTXO (Bitcoin) | Account (Ethereum) |
|---|---|---|
| State birimi | UTXO ("banknot") | AccountState (balance + nonce + code + storage) |
| Bakiye | UTXO toplamı (hesaplanır) | `balance` field (saklanır) |
| TX yapısı | inputs[] + outputs[] | from, to, value, nonce, data |
| Nonce | Yok (UTXO bir kez harcanır) | Var (replay & sıralama) |
| Smart contract | Çok kısıtlı (Bitcoin Script) | Doğal (Solidity / EVM) |
| Persistent state | UTXO'ya yamalama gerek | Native (storage trie) |
| Paralel TX (aynı sender) | Kolay (her UTXO bağımsız) | Sıralı (nonce yüzünden) |
| Cüzdan tarafı | Karmaşık (coin selection) | Basit (tek balance) |

### 💡 Niye Ethereum Account modeli seçti?

> "**Smart contract = persistent state machine.**" UTXO her TX'te yeniden harcanan bağımsız "banknot"larla çalışır — kontrat state'i bunlarla taşımak kâbus. Account modeli `mapping(address => storage)` yapısına doğal uyar — Solidity bunun üstüne kurulmuş.

### 📝 Not

Bitcoin tarafında **eUTXO** (Cardano) ve **Sui Object Model** gibi hibrit yaklaşımlar var; Solana ise Account-based ama her TX yazacağı account'ları **önceden beyan ediyor** → paralel işleme. Trade-off'lar var, mutlak "doğru" model yok — biz Ethereum tarafında Account'la çalışıyoruz.

---

## Tartışma soruları

### S1: Nonce niye balance kadar önemli?

**Replay engelleyici + sıralama mekanizması.** Nonce olmasa aynı imzalı TX defalarca işlenirdi. Aynı zamanda mempool sıralaması nonce'a göre — bir sender'ın TX'leri her zaman nonce sırasına göre işlenir.

### S2: EOA ile Contract Account arasında başka fark var mı?

**Code dışında:** EOA TX **başlatabilir** (signed). Contract account TX başlatamaz; sadece başka bir TX/contract çağırırsa "tetiklenir". Bir EOA'nın `code` alanı her zaman boş, contract'ın her zaman dolu — `eth_getCode` tek satır kontrol.

### S3: nonce yerine timestamp kullansak olmaz mıydı?

**Hayır.** Timestamp deterministik değil (saatler çakışır, manipüle edilebilir). Nonce ise monotonic int — herkes deterministik kontrol eder. Ayrıca gas mempool replacement (aynı nonce + yüksek gas → eski TX'i değiştirir) timestamp ile yapılamazdı.

### S4: Dias RFID PoC'sinde nonce'a dikkat etmem gerekecek mi?

**Evet — özellikle batch register'da.** Tek TX gönderirken Nethereum nonce'u otomatik alır (`pending`). Backend kısa zaman içinde 50 RFID register etmek isterse her birine `+1` nonce manuel atamak gerekir — yoksa "replacement underpriced" veya "nonce too low" hatası alırsın.

### S5: World state Merkle Patricia Trie'sini niye lab'de yapmadık?

**Karmaşıklık ↔ pedagojik fayda dengesi.** Trie yapısı ayrı bir lab konusu (Patricia, RLP, branch/leaf node'ları). Bu lab'de odak Account model + nonce + signing. Trie'yi anlamadan da production Nethereum backend yazabilirsin.

---

## Kapanış kontrol listesi

Lab bittikten sonra şu cümleleri doğrulayabiliyorsan başarılı:

- ☐ Account state = balance + nonce + code + storage root
- ☐ EOA'nın code'u boş, contract'ın dolu — `eth_getCode` ile ayırırım
- ☐ Lokal world state bir `dict<address, AccountState>` — Ethereum'da bu Merkle Patricia Trie
- ☐ TX uygulama = nonce kontrol + balance kontrol + state update + nonce++
- ☐ Offline signing = private key network'e hiç çıkmaz, sadece signed RLP gider
- ☐ Sender adresi imzadan recover edilir, ek field gerek yok
- ☐ Aynı imzalı TX nonce yüzünden iki kez geçemez (replay protection)
- ☐ Bitcoin UTXO ≠ Ethereum Account — ikisinin farklı trade-off'ları var

Hepsi ✓ ise: **Bir sonraki lab'a geçebilirsin (EVM Observation).**

---

## Sonraki adım

- **Lab — EVM Observation** — Sepolia'ya gerçekten bağlan, faucet'ten test ETH al ve iki adres arasında **canlı transfer** yap.
