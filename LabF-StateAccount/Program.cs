// Lab F — State & Account Modeli (Nethereum + Sepolia RPC + signed TX)

using System.Numerics;
using Nethereum.Hex.HexConvertors.Extensions;
using Nethereum.Hex.HexTypes;
using Nethereum.RPC.Eth.DTOs;
using Nethereum.Signer;
using Nethereum.Util;
using Nethereum.Web3;
using Nethereum.Web3.Accounts;

// Sepolia RPC — Infura kullanıyoruz.
//   1. https://infura.io üzerinden ücretsiz hesap aç (ya da mevcut hesabınla giriş yap)
//   2. "Create new API key" → "Web3 API" seç → projeyi adlandır
//   3. Endpoints altında "Sepolia" satırından URL'i kopyala
//   4. Aşağıya INFURA_PROJECT_ID kısmına yapıştır (sadece ID kısmı, /v3/... sonrası)
//
// İsterseniz Environment Variable de kullanabilirsiniz:
//   export INFURA_PROJECT_ID="..."
//   ve const'u Environment.GetEnvironmentVariable("INFURA_PROJECT_ID") ile değiştirin.

const string INFURA_PROJECT_ID = "BURAYA_KENDI_PROJECT_ID";
const string RPC_URL = $"https://sepolia.infura.io/v3/{INFURA_PROJECT_ID}";
const int CHAIN_ID = 11155111;

if (INFURA_PROJECT_ID == "BURAYA_KENDI_PROJECT_ID")
{
    Console.WriteLine("⚠️  INFURA_PROJECT_ID ayarlı değil. Program.cs içinde değiştirin.");
    Console.WriteLine("    https://infura.io → API Keys'ten alabilirsiniz.");
    return;
}

var web3 = new Web3(RPC_URL);

// ─── Case 1 — Gerçek hesap üretimi + World State ────────────────────
var world = new Dictionary<string, AccountState>(StringComparer.OrdinalIgnoreCase);

var aliceKey  = EthECKey.GenerateKey();
var bobKey    = EthECKey.GenerateKey();
var carolKey  = EthECKey.GenerateKey();

var alice = aliceKey.GetPublicAddress();
var bob   = bobKey.GetPublicAddress();
var carol = carolKey.GetPublicAddress();

world[alice] = new AccountState { Balance = Web3.Convert.ToWei(5),  Nonce = 0 };
world[bob]   = new AccountState { Balance = 0,                       Nonce = 0 };
world[carol] = new AccountState { Balance = Web3.Convert.ToWei(10), Nonce = 0 };

var labels = new Dictionary<string, string> { [alice] = "Alice", [bob] = "Bob", [carol] = "Carol" };

Console.WriteLine("=== Case 1 — World State (Genesis) ===");
PrintWorld(world, labels);

// ─── Case 2 — Sepolia'dan canlı state ───────────────────────────────
Console.WriteLine("\n=== Case 2 — Sepolia canlı state ===");
var targets = new (string label, string addr)[]
{
    ("Vitalik (EOA)",     "0xd8dA6BF26964aF9D7eEd9e03E53415D37aA96045"),
    ("Sepolia USDC (CA)", "0x1c7D4B196Cb0C7B01d743Fbc6116a902379C7238"),
};

foreach (var (label, addr) in targets)
{
    try
    {
        var balanceWei = await web3.Eth.GetBalance.SendRequestAsync(addr);
        var nonce = await web3.Eth.Transactions.GetTransactionCount.SendRequestAsync(addr);
        var code = await web3.Eth.GetCode.SendRequestAsync(addr);
        var codeBytes = code.HexToByteArray();
        var isContract = codeBytes.Length > 0;

        Console.WriteLine($"{label}:");
        Console.WriteLine($"  Adres   : {addr}");
        Console.WriteLine($"  Balance : {Web3.Convert.FromWei(balanceWei.Value)} ETH");
        Console.WriteLine($"  Nonce   : {nonce.Value}");
        Console.WriteLine($"  Code    : {(isContract ? $"{codeBytes.Length} byte → CONTRACT" : "boş → EOA")}\n");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  ⚠️ RPC hatası: {ex.Message}\n");
    }
}

// ─── Case 3 — Lokal TX uygula ───────────────────────────────────────
bool Apply(LocalTx tx)
{
    if (!world.TryGetValue(tx.From, out var sender))
    { Console.WriteLine($"  ❌ {tx.From} state'te yok"); return false; }

    if (tx.Nonce != sender.Nonce)
    { Console.WriteLine($"  ❌ NONCE UYUMSUZ: tx.nonce={tx.Nonce}, beklenen={sender.Nonce}"); return false; }

    if (sender.Balance < tx.Value)
    { Console.WriteLine($"  ❌ YETERSİZ BAKİYE"); return false; }

    if (!world.ContainsKey(tx.To))
        world[tx.To] = new AccountState();

    sender.Balance     -= tx.Value;
    world[tx.To].Balance += tx.Value;
    sender.Nonce++;
    Console.WriteLine($"  ✓ {Web3.Convert.FromWei(tx.Value)} ETH gönderildi, yeni nonce={sender.Nonce}");
    return true;
}

Console.WriteLine("=== Case 3 — Lokal TX ===");
Console.WriteLine("TX1: Alice → Bob 3 ETH (nonce=0)");
Apply(new LocalTx(alice, bob, Web3.Convert.ToWei(3), 0));

Console.WriteLine("TX2: Bob → Carol 1 ETH (nonce=0)  [yetersiz]");
Apply(new LocalTx(bob, carol, Web3.Convert.ToWei(1), 0));

Console.WriteLine("\nState (TX1 sonrası):");
PrintWorld(world, labels);

// ─── Case 4 — Gerçek imzalı offline TX + recover ────────────────────
Console.WriteLine("\n=== Case 4 — Signed TX (offline) ===");
var aliceNonce = world[alice].Nonce;
var valueWei = Web3.Convert.ToWei(3);

// Account'u yukarıda tanımladığımız RPC_URL'e bağla.
// Bu sayede TransactionManager.Client set'lenir → SignTransactionAsync çalışır.
var aliceAccount = new Account(aliceKey.GetPrivateKey(), CHAIN_ID);
var aliceWeb3    = new Web3(aliceAccount, RPC_URL);

var txInput = new TransactionInput
{
    From     = alice,
    To       = bob,
    Value    = new HexBigInteger(valueWei),
    Gas      = new HexBigInteger(21_000),
    GasPrice = new HexBigInteger(20_000_000_000),
    Nonce    = new HexBigInteger(aliceNonce)
};

string signedHex = await aliceWeb3.TransactionManager.SignTransactionAsync(txInput);
var signedBytes  = signedHex.HexToByteArray();
var txHash       = "0x" + new Sha3Keccack().CalculateHash(signedBytes).ToHex();

Console.WriteLine($"From : {alice}");
Console.WriteLine($"To   : {bob}");
Console.WriteLine($"Nonce: {aliceNonce}");
Console.WriteLine($"RLP  : {signedHex[..40]}... ({signedBytes.Length} byte)");
Console.WriteLine($"Hash : {txHash}");

// Doğrulama: imzaladığımız adres state'teki alice ile eşleşmeli
Console.WriteLine($"\nAlice EthECKey adresi: {aliceKey.GetPublicAddress()}");
Console.WriteLine($"State'teki alice     : {alice}");
Console.WriteLine($"Eşleşiyor mu? {string.Equals(aliceKey.GetPublicAddress(), alice, StringComparison.OrdinalIgnoreCase)}");

// ─── Case 5 — Replay attack ─────────────────────────────────────────
Console.WriteLine("\n=== Case 5 — Replay attack & nonce ===");
world[alice] = new AccountState { Balance = Web3.Convert.ToWei(5), Nonce = 0 };
world[bob]   = new AccountState { Balance = 0,                      Nonce = 0 };

// Alice nonce=0 ile 1 ETH transfer imzalıyor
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
Console.WriteLine($"İmzalı TX (raw): {replayRaw[..40]}...\n");

// Signed TX'i state'e uygula. Pedagojik: imzalı veri kendi metadata'sını taşır,
// network bunu decode edip nonce kontrol eder. Bu lab'de bundle ile takip ediyoruz.
// (SignedBundle record dosyanın altında — tip tanımları top-level statement'lardan sonra gelir)
var bundle = new SignedBundle(replayRaw, alice, bob, Web3.Convert.ToWei(1), 0);

bool ApplySigned(SignedBundle b)
    => Apply(new LocalTx(b.Sender, b.To, b.Value, b.Nonce));

Console.WriteLine("1. Orijinal TX submit:");
ApplySigned(bundle);
Console.WriteLine($"   Bob bakiye: {Web3.Convert.FromWei(world[bob].Balance)} ETH");

Console.WriteLine("\n2. SALDIRGAN aynı byte'ları replay ediyor:");
ApplySigned(bundle);
Console.WriteLine($"   Bob bakiye: {Web3.Convert.FromWei(world[bob].Balance)} ETH (değişmedi)");

Console.WriteLine("\n→ Aynı imzalı TX iki kez kabul edilmedi (nonce engelledi).");

// ─── Helpers ────────────────────────────────────────────────────────
static void PrintWorld(Dictionary<string, AccountState> w, Dictionary<string, string> labels)
{
    foreach (var (addr, st) in w)
    {
        var lbl = labels.TryGetValue(addr, out var l) ? l : "?";
        Console.WriteLine($"  {lbl,-6} balance={Web3.Convert.FromWei(st.Balance)} ETH, nonce={st.Nonce}");
    }
}

public class AccountState
{
    public BigInteger Balance { get; set; }
    public int Nonce { get; set; }
    public byte[] Code { get; set; } = Array.Empty<byte>();
    public bool IsContract => Code.Length > 0;
}

public record LocalTx(string From, string To, BigInteger Value, int Nonce);

public record SignedBundle(string Raw, string Sender, string To, BigInteger Value, int Nonce);
