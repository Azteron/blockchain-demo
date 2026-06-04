// Lab H — Sepolia End-to-End Transfer
// Bağlan → 2 hesap üret → faucet → balance polla → signed TX → receipt

using System.Numerics;
using Nethereum.Hex.HexTypes;
using Nethereum.RPC.Eth.DTOs;
using Nethereum.Signer;
using Nethereum.Web3;
using Nethereum.Web3.Accounts;

// Sepolia RPC — Infura kullanıyoruz.
//   1. https://infura.io üzerinden ücretsiz hesap aç
//   2. "Create new API key" → "Web3 API" seç → projeyi adlandır
//   3. Endpoints altında "Sepolia" satırından Project ID'yi (URL'in /v3/ sonrası) kopyala
//   4. INFURA_PROJECT_ID'yi aşağı yapıştır

const string INFURA_PROJECT_ID = "BURAYA_KENDI_PROJECT_ID";
const string RPC_URL  = $"https://sepolia.infura.io/v3/{INFURA_PROJECT_ID}";
const int    CHAIN_ID = 11155111;

if (INFURA_PROJECT_ID == "BURAYA_KENDI_PROJECT_ID")
{
    Console.WriteLine("⚠️  INFURA_PROJECT_ID ayarlı değil. Program.cs içinde değiştirin.");
    Console.WriteLine("    https://infura.io → API Keys'ten alabilirsiniz.");
    return;
}

var web3 = new Web3(RPC_URL);

// ─── Case 1 — Sepolia'ya bağlan ─────────────────────────────────────
Console.WriteLine("=== Case 1 — Sepolia bağlantı ===");
Console.WriteLine($"RPC URL: {RPC_URL}");

var chainId = await web3.Eth.ChainId.SendRequestAsync();
Console.WriteLine($"chainId: {chainId.Value}");
if (chainId.Value != CHAIN_ID)
{
    Console.WriteLine($"⚠️ Beklenmedik chainId. Sepolia = {CHAIN_ID}");
    return;
}
Console.WriteLine("✓ Sepolia testnet'e bağlısın.\n");

// ─── Case 2 — Alice'i üret ──────────────────────────────────────────
Console.WriteLine("=== Case 2 — Alice ===");
var aliceKey  = EthECKey.GenerateKey();
var alicePriv = aliceKey.GetPrivateKey();
var aliceAddr = aliceKey.GetPublicAddress();
Console.WriteLine($"Private key: {alicePriv}");
Console.WriteLine($"Adres      : {aliceAddr}");
Console.WriteLine();
Console.WriteLine("⚠️  PRIVATE KEY'İ HEMEN BİR YERE KOPYALA — programı yeniden çalıştırırsan kaybolur.\n");

// ─── Case 3 — Faucet + balance polla ────────────────────────────────
Console.WriteLine("=== Case 3 — Faucet ===");
Console.WriteLine($"→ Faucet'e git: https://www.alchemy.com/faucets/ethereum-sepolia");
Console.WriteLine($"→ Adresi yapıştır: {aliceAddr}");
Console.Write("→ TX'i gönder, sonra ENTER'a bas...");
Console.ReadLine();

Console.WriteLine("\nBalance polleniyor:");

BigInteger balance = 0;
var deadline = DateTime.UtcNow.AddMinutes(3);

while (DateTime.UtcNow < deadline)
{
    var bal = await web3.Eth.GetBalance.SendRequestAsync(aliceAddr);
    balance = bal.Value;
    Console.WriteLine($"  [{DateTime.Now:HH:mm:ss}] balance = {Web3.Convert.FromWei(balance)} ETH");
    if (balance > 0) break;
    await Task.Delay(5000);
}

if (balance == 0)
{
    Console.WriteLine("\n❌ 3 dakika içinde balance gelmedi. Faucet'i yeniden kontrol et.");
    return;
}

Console.WriteLine($"\n✓ Alice'e {Web3.Convert.FromWei(balance)} ETH geldi.\n");

// ─── Case 4 — Bob + gas hesabı ──────────────────────────────────────
Console.WriteLine("=== Case 4 — Bob + gas ===");
var bobKey  = EthECKey.GenerateKey();
var bobAddr = bobKey.GetPublicAddress();
Console.WriteLine($"Bob adres: {bobAddr}");
var bobStart = await web3.Eth.GetBalance.SendRequestAsync(bobAddr);
Console.WriteLine($"Bob başlangıç balance: {Web3.Convert.FromWei(bobStart.Value)} ETH\n");

var gasPrice = await web3.Eth.GasPrice.SendRequestAsync();
var gasLimit = new BigInteger(21_000);
var feeWei = gasPrice.Value * gasLimit;
Console.WriteLine($"Güncel gas fiyatı : {Web3.Convert.FromWei(gasPrice.Value, 9)} gwei");
Console.WriteLine($"Gas limit (transfer): 21,000");
Console.WriteLine($"Tahmini fee        : {Web3.Convert.FromWei(feeWei)} ETH\n");

// ─── Case 5 — Alice → Bob transfer ──────────────────────────────────
Console.WriteLine("=== Case 5 — Alice → Bob transfer ===");

var nonce = await web3.Eth.Transactions.GetTransactionCount.SendRequestAsync(aliceAddr);
Console.WriteLine($"Alice nonce: {nonce.Value}");

// Bakiyenin yarısını gönder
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

string rawHex = await aliceWeb3.TransactionManager.SignTransactionAsync(txInput);
Console.WriteLine($"Raw TX: {rawHex[..40]}...");

// Send raw TX — orijinal web3 instance üzerinden de gönderebiliriz (aliceWeb3 de olur)
var txHash = await web3.Eth.Transactions.SendRawTransaction.SendRequestAsync(rawHex);
Console.WriteLine($"\nTX gönderildi → hash: {txHash}");
Console.WriteLine($"Etherscan: https://sepolia.etherscan.io/tx/{txHash}");

Console.WriteLine("\nReceipt bekleniyor");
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
    Console.Write(".");
    await Task.Delay(3000);
}

// ─── Case 6 — On-chain doğrulama ────────────────────────────────────
Console.WriteLine("\n\n=== Case 6 — Sonuç ===\n");
var aliceFinal = await web3.Eth.GetBalance.SendRequestAsync(aliceAddr);
var bobFinal   = await web3.Eth.GetBalance.SendRequestAsync(bobAddr);
var aliceFinalNonce = await web3.Eth.Transactions.GetTransactionCount.SendRequestAsync(aliceAddr);

Console.WriteLine($"Alice ({aliceAddr})");
Console.WriteLine($"  Balance: {Web3.Convert.FromWei(aliceFinal.Value)} ETH");
Console.WriteLine($"  Nonce  : {aliceFinalNonce.Value}");
Console.WriteLine($"\nBob ({bobAddr})");
Console.WriteLine($"  Balance: {Web3.Convert.FromWei(bobFinal.Value)} ETH");
Console.WriteLine();
Console.WriteLine($"→ Etherscan:");
Console.WriteLine($"  Alice: https://sepolia.etherscan.io/address/{aliceAddr}");
Console.WriteLine($"  Bob  : https://sepolia.etherscan.io/address/{bobAddr}");
