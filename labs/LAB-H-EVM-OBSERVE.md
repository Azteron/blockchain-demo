# Lab — Sepolia End-to-End Transfer

Bu lab'de **gerçek bir Ethereum test ağına (Sepolia)** bağlanıp **iki yeni adres üretecek**, birine faucet'ten test ETH alacak ve aralarında **canlı bir transfer** yapacaksın. Tüm akış: key oluşturma → faucet → balance check → signed TX → on-chain doğrulama.

Bittiğinde şu soruları cevaplayabileceksin:

- Sepolia'ya .NET tarafından nasıl bağlanılır?
- Yeni bir Ethereum adresini program akışı içinde nasıl üretirim?
- Bir adresin balance'ını ve nonce'unu RPC ile nasıl sorgularım?
- Bir TX'i offline imzalayıp Sepolia'ya nasıl gönderirim?
- TX hash'i ile Etherscan'de canlı izleyebilir miyim?

---

## İçindekiler

- [Önkoşullar](#önkoşullar)
- [Adım 0 — Yeni proje oluştur](#adım-0--yeni-proje-oluştur)
- [Adım 1 — Nethereum paketlerini yükle](#adım-1--nethereum-paketlerini-yükle)
- [Adım 2 — RPC URL ayarla](#adım-2--rpc-url-ayarla)
- [Case 1 — Sepolia'ya bağlan, chainId doğrula](#case-1--sepoliaya-bağlan-chainid-doğrula)
- [Case 2 — Alice'i üret (yeni adres + private key)](#case-2--aliceı-üret-yeni-adres--private-key)
- [Case 3 — Faucet'ten ETH al, balance polla](#case-3--faucetten-eth-al-balance-polla)
- [Case 4 — Bob'u üret + gas hesabı](#case-4--bobu-üret--gas-hesabı)
- [Case 5 — Alice → Bob canlı transfer](#case-5--alice--bob-canlı-transfer)
- [Case 6 — On-chain doğrulama + Etherscan](#case-6--on-chain-doğrulama--etherscan)
- [Tartışma soruları](#tartışma-soruları)
- [Kapanış kontrol listesi](#kapanış-kontrol-listesi)

---

## Önkoşullar

| Gereksinim | Kontrol komutu |
|---|---|
| **.NET SDK** | `dotnet --version` |
| İnternet bağlantısı | `ping 1.1.1.1` |
| Cüzdan + State&Account lab'lerini tamamlamış olmak | — |

---

## Adım 0 — Yeni proje oluştur

```bash
mkdir sepolia-lab
cd sepolia-lab
dotnet new console -n SepoliaLab
cd SepoliaLab
```

---

## Adım 1 — Nethereum paketlerini yükle

```bash
dotnet add package Nethereum.Web3
dotnet add package Nethereum.Signer
dotnet add package Nethereum.Hex
```

- **Web3** → RPC çağrıları (`balance`, `sendRawTransaction`, `getTransactionReceipt`).
- **Signer** → `EthECKey`, signed transaction üretimi.
- **Hex** → byte ↔ hex helper'ları.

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

> **Alternatif:** Alchemy (<https://www.alchemy.com>) de aynı işi yapar. URL formatı: `https://eth-sepolia.g.alchemy.com/v2/SENIN_KEY`. Public RPC `https://rpc.sepolia.org` da çalışır ama rate limit sık vurur (özellikle balance polling sırasında).

---

## Case 1 — Sepolia'ya bağlan, chainId doğrula

### 🎯 Amaç

`Web3` instance kur ve gerçekten Sepolia'ya bağlandığını **chainId** ile doğrula.

### 💡 Kavram

`chainId` = ağın benzersiz kimliği. Sepolia için **11155111**. Yanlış chainId görürsen başka ağa bağlısın. EIP-155 sonrası her TX imzasının içinde chainId var → mainnet için imzalı TX Sepolia'da çalışmaz, tersi de.

### 💻 Kod

`Program.cs`:

```csharp
using Nethereum.Web3;

// Adım 2'de Infura'dan aldığın Project ID
const string INFURA_PROJECT_ID = "BURAYA_KENDI_PROJECT_ID";
const string RPC_URL  = $"https://sepolia.infura.io/v3/{INFURA_PROJECT_ID}";
const int    CHAIN_ID = 11155111;

var web3 = new Web3(RPC_URL);

Console.WriteLine($"RPC URL : {RPC_URL}");

var chainId = await web3.Eth.ChainId.SendRequestAsync();
Console.WriteLine($"chainId : {chainId.Value}");

if (chainId.Value == CHAIN_ID)
    Console.WriteLine("✓ Sepolia testnet'e bağlısın.");
else
    Console.WriteLine($"⚠️ Beklenmedik chainId. Sepolia = {CHAIN_ID}");
```

### 📊 Beklenen çıktı

```
RPC URL : https://sepolia.infura.io/v3/abc123...
chainId : 11155111
✓ Sepolia testnet'e bağlısın.
```

### 💡 Anahtar mesaj

> "**chainId her TX'in pasaportu.**" Sepolia (11155111), Ethereum mainnet (1), Polygon (137), Base (8453). Yanlış ağa imzalı TX yollarsan zaten kabul etmezler — EIP-155 koruması.

---

## Case 2 — Alice'i üret (yeni adres + private key)

### 🎯 Amaç

Tamamen sıfırdan bir Ethereum hesabı üret. Adresi ve **private key**'i kaydet (sonra ihtiyacımız olacak).

### 💡 Kavram

`EthECKey.GenerateKey()` arkasında **secp256k1 random key üretir**. Public key'in keccak256'sının son 20 byte'ı = adres. Hiçbir external sunucu çağrısı yok — adres üretmek tamamen lokal.

### 💻 Kod

```csharp
using Nethereum.Signer;

Console.WriteLine("\n=== ALICE ===");

var aliceKey  = EthECKey.GenerateKey();
var alicePriv = aliceKey.GetPrivateKey();              // 0x...
var aliceAddr = aliceKey.GetPublicAddress();           // 0x...

Console.WriteLine($"Private key : {alicePriv}");
Console.WriteLine($"Adres       : {aliceAddr}");
Console.WriteLine();
Console.WriteLine("⚠️  PRIVATE KEY'İ HEMEN BİR YERE KOPYALA — programı yeniden çalıştırırsan kaybolur.");
Console.WriteLine("    (Lab'in geri kalanında bu key'i kullanacağız.)");
```

> İstersen `aliceKey` üretimini commentleyip private key'i sabit yazabilirsin — programı her çalıştırdığında aynı adresle devam edersin:
> ```csharp
> var aliceKey = new EthECKey("0xKEYINI_BURAYA_YAZ");
> ```

### 📊 Beklenen çıktı

```
=== ALICE ===
Private key : 0x3a4f9b2c1d8e7f6a5b...
Adres       : 0x4e2b7c8d9a0f1e3b5c6d7e8f9a0b1c2d3e4f5a6b

⚠️  PRIVATE KEY'İ HEMEN BİR YERE KOPYALA — programı yeniden çalıştırırsan kaybolur.
```

### 💡 Anahtar mesaj

> "**Adres üretmek için Ethereum'a sormaya gerek yok.**" Tamamen offline kriptografik işlem. İlk balance gelene kadar Ethereum bu adresi "tanımaz" — sadece para gönderildiğinde state'e girer.

### 📝 Not

Gerçek üretimde private key'i koda yazma — `.env`, KMS, hardware wallet kullan. Lab'in basitliği için açıkta tutuyoruz. **Bu key'le sakın mainnet'e bağlanma.**

---

## Case 3 — Faucet'ten ETH al, balance polla

### 🎯 Amaç

Alice'in adresine faucet'ten test ETH almak ve balance'ın gelişini program akışı içinde **polling** ile bekleyip görmek.

### 💡 Kavram

Test ağında ETH satılmaz — **faucet** denilen sitelerden ücretsiz alırsın. Faucet bir TX gönderir, birkaç saniye / dakika içinde balance görünür. `eth_getBalance` ile polla.

### 🔧 Faucet'e git

1. Aşağıdaki faucet'lerden birini aç:
   - <https://www.alchemy.com/faucets/ethereum-sepolia> (önerilen — Alchemy hesabı ister, hızlı)
   - <https://sepoliafaucet.com> (Alchemy aynı)
   - <https://faucet.quicknode.com/ethereum/sepolia> (alternatif)
2. **Alice'in adresini** yapıştır (yukarıda yazdığın).
3. "Send me ETH" → tipik 0.05 – 0.5 ETH gelir.

> Bazı faucet'ler GitHub hesabı veya mainnet bakiyesi ister (spam koruması). Eğitim öncesi senden ya da paylaşılan bir adresten faucet TX'i ile dağıtım yapabilirsin.

### 💻 Kod

```csharp
Console.WriteLine($"\n→ Faucet'e git: https://www.alchemy.com/faucets/ethereum-sepolia");
Console.WriteLine($"→ Adresi yapıştır: {aliceAddr}");
Console.WriteLine("→ TX'i gönder, sonra ENTER'a bas...");
Console.ReadLine();

Console.WriteLine("\nBalance polleniyor (5 saniyede bir kontrol):");

System.Numerics.BigInteger balance = 0;
var deadline = DateTime.UtcNow.AddMinutes(3);

while (DateTime.UtcNow < deadline)
{
    var bal = await web3.Eth.GetBalance.SendRequestAsync(aliceAddr);
    balance = bal.Value;
    var eth = Web3.Convert.FromWei(balance);

    Console.WriteLine($"  [{DateTime.Now:HH:mm:ss}] balance = {eth} ETH");

    if (balance > 0) break;
    await Task.Delay(5000);
}

if (balance == 0)
{
    Console.WriteLine("\n❌ 3 dakika içinde balance gelmedi. Faucet'i yeniden kontrol et.");
    return;
}

Console.WriteLine($"\n✓ Alice'e {Web3.Convert.FromWei(balance)} ETH geldi.");
```

### 📊 Beklenen çıktı

```
→ Faucet'e git: https://www.alchemy.com/faucets/ethereum-sepolia
→ Adresi yapıştır: 0x4e2b...5a6b
→ TX'i gönder, sonra ENTER'a bas...

Balance polleniyor (5 saniyede bir kontrol):
  [14:23:01] balance = 0 ETH
  [14:23:06] balance = 0 ETH
  [14:23:11] balance = 0.05 ETH

✓ Alice'e 0.05 ETH geldi.
```

### 💡 Anahtar mesaj

> "**Bir adres ilk para alana kadar state'te yok.**" Sıfır balance bir hesap için RPC `0` döner ama gerçekte node state'te o adresi tutmuyor — boş response. İlk credit'le birlikte tüm node'lar onu kaydetmeye başlar.

---

## Case 4 — Bob'u üret + gas hesabı

### 🎯 Amaç

İkinci bir hesap üret (transfer hedefi). Sonra Sepolia'nın güncel gas fiyatlarını çek ve transfer maliyetini tahmin et.

### 💡 Kavram

Bir basit ETH transferi (`to`, `value`, `data` boş) tam olarak **21,000 gas** harcar. Toplam ücret = `gasUsed * effectiveGasPrice`.

EIP-1559 sonrası iki ücret var:
- **baseFee** — block'a göre değişir, yakılır
- **priorityFee (tip)** — validator'a kalır

Kolay yaklaşım: `eth_gasPrice` çağır, gelen değeri kullan (Nethereum bunu legacy gasPrice ile encode eder).

### 💻 Kod

```csharp
Console.WriteLine("\n=== BOB ===");

var bobKey  = EthECKey.GenerateKey();
var bobAddr = bobKey.GetPublicAddress();
Console.WriteLine($"Adres: {bobAddr}");

// Bob'un başlangıç balance'ı (0 olmalı — yeni adres)
var bobStart = await web3.Eth.GetBalance.SendRequestAsync(bobAddr);
Console.WriteLine($"Bob başlangıç balance: {Web3.Convert.FromWei(bobStart.Value)} ETH");

// Gas fiyatı
var gasPrice = await web3.Eth.GasPrice.SendRequestAsync();
var gasLimit = new System.Numerics.BigInteger(21_000);
var feeWei   = gasPrice.Value * gasLimit;
var feeEth   = Web3.Convert.FromWei(feeWei);

Console.WriteLine($"\nGuncel gas fiyatı : {Web3.Convert.FromWei(gasPrice.Value, 9)} gwei");
Console.WriteLine($"Gas limit (transfer): 21,000");
Console.WriteLine($"Tahmini fee        : {feeEth} ETH");
```

### 📊 Beklenen çıktı

```
=== BOB ===
Adres: 0x9c3d1e2a4b5f6c7d8e9f0a1b2c3d4e5f6a7b8c9d
Bob başlangıç balance: 0 ETH

Guncel gas fiyatı : 1.5 gwei
Gas limit (transfer): 21,000
Tahmini fee        : 0.0000315 ETH
```

> Sepolia'da gas çok ucuz — mainnet'te aynı fee 100–1000x daha pahalı.

### 💡 Anahtar mesaj

> "**Backend her TX öncesi gas tahmini yapar.**" `eth_estimateGas` (kontrat çağrıları için) veya bilinen sabit (basit transfer için 21000). Yetersiz gas → TX out-of-gas revert, fee yine ödenir.

---

## Case 5 — Alice → Bob canlı transfer

### 🎯 Amaç

Alice'in özel anahtarıyla imzalı bir transfer TX'i üret, Sepolia'ya gönder ve **receipt** beklenerek confirmation al.

### 💡 Kavram

Akış:

1. Alice'in nonce'unu çek (`eth_getTransactionCount`)
2. `Nethereum.Web3.Accounts.Account` ile private key + chainId'i bağla
3. `TransactionInput` doldur (`from, to, value, gas, gasPrice, nonce`)
4. `Account.TransactionManager.SignTransactionAsync` ile offline imzala
5. `eth_sendRawTransaction` ile network'e gönder → tx hash döner
6. `eth_getTransactionReceipt`'i pollla → blockNumber doluysa onaylandı

### 💻 Kod

```csharp
using Nethereum.Hex.HexTypes;
using Nethereum.RPC.Eth.DTOs;
using Nethereum.Web3.Accounts;

Console.WriteLine("\n=== TRANSFER: Alice → Bob ===");

// Alice'in güncel nonce'u
var nonce = await web3.Eth.Transactions.GetTransactionCount.SendRequestAsync(aliceAddr);
Console.WriteLine($"Alice nonce: {nonce.Value}");

// Göndereceğimiz miktar — Alice'in bakiyesinin yarısı
var valueWei = balance / 2;
Console.WriteLine($"Gönderilecek: {Web3.Convert.FromWei(valueWei)} ETH");

// Account'u RPC'ye bağla — TransactionManager.Client buradan gelir
var aliceAccount = new Account(alicePriv, CHAIN_ID);
var aliceWeb3    = new Web3(aliceAccount, RPC_URL);

var txInput = new TransactionInput
{
    From     = aliceAddr,
    To       = bobAddr,
    Value    = new HexBigInteger(valueWei),
    Gas      = new HexBigInteger(gasLimit),
    GasPrice = new HexBigInteger(gasPrice.Value),
    Nonce    = new HexBigInteger(nonce.Value)
};

// İmzala — private key Nethereum içinde tutulur, network'e raw bytes gider
string rawHex = await aliceWeb3.TransactionManager.SignTransactionAsync(txInput);
Console.WriteLine($"Raw TX: {rawHex[..40]}...");

// Network'e gönder
var txHash = await web3.Eth.Transactions.SendRawTransaction.SendRequestAsync(rawHex);
Console.WriteLine($"\nTX gönderildi → hash: {txHash}");
Console.WriteLine($"Etherscan: https://sepolia.etherscan.io/tx/{txHash}");

// Receipt bekle
Console.WriteLine("\nReceipt bekleniyor...");
var deadline2 = DateTime.UtcNow.AddMinutes(3);

while (DateTime.UtcNow < deadline2)
{
    var receipt = await web3.Eth.Transactions.GetTransactionReceipt.SendRequestAsync(txHash);
    if (receipt != null)
    {
        Console.WriteLine($"\n✓ TX onaylandı!");
        Console.WriteLine($"  Block #     : {receipt.BlockNumber.Value}");
        Console.WriteLine($"  Gas kullanım: {receipt.GasUsed.Value}");
        Console.WriteLine($"  Status      : {(receipt.Status.Value == 1 ? "Success ✓" : "Reverted ✗")}");
        break;
    }
    await Task.Delay(3000);
    Console.Write(".");
}
```

### 📊 Beklenen çıktı

```
=== TRANSFER: Alice → Bob ===
Alice nonce: 0
Gönderilecek: 0.025 ETH
Raw TX: 0xf86c0185...

TX gönderildi → hash: 0x7b4e8a2c1d9f3e6b...
Etherscan: https://sepolia.etherscan.io/tx/0x7b4e8a2c1d9f3e6b...

Receipt bekleniyor...
...
✓ TX onaylandı!
  Block #     : 5234890
  Gas kullanım: 21000
  Status      : Success ✓
```

### 💡 Anahtar mesaj

> "**Backend tarafından TX akışı = nonce → sign → sendRaw → receipt.**" Bu dört adım her Ethereum TX'inde aynı — token transferi, NFT mint, kontrat deploy farketmez. Sadece TX'in `to` ve `data` alanları değişir.

### 📝 Not

`SendRawTransaction` `nonce too low`, `replacement underpriced` veya `insufficient funds` hataları dönebilir. Bu durumda nonce'u tekrar çek, gas fiyatını yükselt veya bakiyeyi kontrol et.

---

## Case 6 — On-chain doğrulama + Etherscan

### 🎯 Amaç

Transfer'in iki tarafta da gerçekleştiğini RPC + Etherscan üzerinden teyit et.

### 💻 Kod

```csharp
Console.WriteLine("\n=== TRANSFER SONRASI STATE ===\n");

var aliceFinal = await web3.Eth.GetBalance.SendRequestAsync(aliceAddr);
var bobFinal   = await web3.Eth.GetBalance.SendRequestAsync(bobAddr);
var aliceNonce = await web3.Eth.Transactions.GetTransactionCount.SendRequestAsync(aliceAddr);

Console.WriteLine($"Alice ({aliceAddr})");
Console.WriteLine($"  Balance: {Web3.Convert.FromWei(aliceFinal.Value)} ETH");
Console.WriteLine($"  Nonce  : {aliceNonce.Value}    ← TX gönderdiği için arttı");

Console.WriteLine($"\nBob ({bobAddr})");
Console.WriteLine($"  Balance: {Web3.Convert.FromWei(bobFinal.Value)} ETH");

Console.WriteLine($"\n→ Etherscan ile karşılaştır:");
Console.WriteLine($"  Alice: https://sepolia.etherscan.io/address/{aliceAddr}");
Console.WriteLine($"  Bob  : https://sepolia.etherscan.io/address/{bobAddr}");
```

### 📊 Beklenen çıktı

```
=== TRANSFER SONRASI STATE ===

Alice (0x4e2b...5a6b)
  Balance: 0.024968... ETH      ← ~yarısı + gas fee düştü
  Nonce  : 1                     ← TX gönderdiği için arttı

Bob (0x9c3d...8c9d)
  Balance: 0.025 ETH             ← gönderilen tam miktar

→ Etherscan ile karşılaştır:
  Alice: https://sepolia.etherscan.io/address/0x4e2b...
  Bob  : https://sepolia.etherscan.io/address/0x9c3d...
```

### 💡 Anahtar mesaj

> "**Etherscan = blockchain'in 'web arayüzü'.**" Backend'in gördüğünü browser'da da görürsün. PoC sırasında müşteriye TX'i göstermek istediğinde Etherscan linki paylaş — saydamlık + güven inşası.

### 📝 Not

Tarayıcıda Etherscan linklerini aç — TX'i bul, "Internal Txns", "State", "Logs" sekmelerine bak. Production tokenization PoC'sinde müşteriler aynı şekilde RFID kayıtlarını Etherscan'den doğrulayabilir.

---

## Tartışma soruları

### S1: Aynı kodu mainnet'te çalıştırsam ne olur?

**Tamamen aynı.** Tek değişen RPC URL ve chainId (1). Ama mainnet'te gerçek ETH harcarsın. Üretim deploy'larında **dry-run testnet** + **multi-sig + audit** alışkanlığı zorunlu.

### S2: Faucet ETH'ı mainnet'e taşıyabilir miyim?

**Hayır.** Sepolia ile mainnet bağımsız blockchain'ler — state'leri ayrı, validator'ları ayrı. Aralarında köprü yok (testnet zaten ücretsiz, gerek de yok).

### S3: TX gas fiyatını kim belirliyor?

**Kullanıcı / cüzdan teklif ediyor, validator kabul ediyor.** Mempool'da en yüksek tip'i veren TX'ler önce işlenir. `eth_gasPrice` mevcut ortalamayı verir; acele için artırırsın, yavaşı kabul ediyorsan düşürürsün.

### S4: Receipt geldi ama "Reverted" yazsa ne anlama gelir?

**TX işlendi (gas ödendi) ama kontrat revert etti.** Basit ETH transferi nadiren revert eder; kontrat çağrısı revert ederse gas yine düşer, state değişmez. Backend'in bunu yakalayıp ona göre hata göstermesi şart.

### S5: Dias RFID PoC'sinde bu pattern nasıl uygulanır?

**Aynı 4 adım** — sadece TX'in `data` alanı `register(tagId, data)` fonksiyon çağrısı olur. Nethereum'un kontrat wrapper'ı (`ContractHandler`) sign+send'i otomatik yapar; ama altında bu lab'deki akış var.

---

## Kapanış kontrol listesi

Lab bittikten sonra şu cümleleri doğrulayabiliyorsan başarılı:

- ☐ Sepolia'ya .NET ile bağlanabilirim, chainId ile doğrularım
- ☐ Bir Ethereum adresi tamamen offline üretebilirim
- ☐ Faucet ile bir adrese test ETH alabilirim, balance'ı pollarım
- ☐ Gas fiyatını çekip TX maliyetini tahmin edebilirim
- ☐ Signed transaction üretip `sendRawTransaction` ile yayınlarım
- ☐ Receipt pollayıp confirmation alırım
- ☐ TX'i Etherscan'de bulup state değişikliğini doğrularım
- ☐ Bu 4 adımlık akış tüm Ethereum TX türlerinde aynı (transfer / kontrat / NFT)

Hepsi ✓ ise: **Gün-1 lab'leri tamamlandı — kontrat tarafına geçmeye hazırsın.**

---

## Sonraki adım

- **Gün 2 — Smart Contract & Solidity** — kontrat deploy + Nethereum ile etkileşim.
- **Tokenization PoC** — bu lab'deki akış RFID kayıtları için kullanılacak.
