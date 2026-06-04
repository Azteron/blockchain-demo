# Blockchain Lab

Bu klasör Gün-1 blockchain lab'lerinin **README'lerini + çalışan .NET referans kodunu** bir arada içerir. Her lab için ayrı bir console projesi vardır; hepsi `BlockchainLab.sln` solution'ı altında.

## Yapı

```
12-Blockchain-Lab/
├── BlockchainLab.sln
├── README.md
├── labs/                            ← lab README dosyaları (talimat + kavram)
│   ├── LAB-A-HASH.md
│   ├── LAB-B-MERKLE.md
│   ├── LAB-C-ECDSA.md
│   ├── LAB-D-CUZDAN.md
│   ├── LAB-E-BLOCKCHAIN-ANATOMI.md
│   ├── LAB-F-STATE-ACCOUNT.md
│   └── LAB-H-EVM-OBSERVE.md
├── LabA-Hash/                       ← çalışan .NET kodları
├── LabB-Merkle/
├── LabC-Ecdsa/
├── LabD-Cuzdan/
├── LabE-BlockchainAnatomi/
├── LabF-StateAccount/
└── LabH-Sepolia/
```

> **Not:** Reorg lab'i (Lab G) eğitimden çıkarıldı; H bu yüzden F'den sonra geliyor.

## Akış

Her lab için:

1. `labs/LAB-X-...md` → kavramları, case açıklamalarını ve adım adım talimatları oku.
2. Sıfırdan kendin yaz **veya** `LabX-...` klasöründeki referans `Program.cs`'ye bak.
3. Çalıştır:
   ```bash
   dotnet run --project LabA-Hash
   ```

## Kullanım

### Tüm solution'ı build et

```bash
cd 12-Blockchain-Lab
dotnet build
```

### Tek bir lab'i çalıştır

```bash
dotnet run --project LabA-Hash
dotnet run --project LabB-Merkle
# ...
dotnet run --project LabH-Sepolia
```

### IDE ile aç

`BlockchainLab.sln` dosyasını Visual Studio, Rider veya VS Code (C# Dev Kit) ile aç.

## Önkoşullar

- .NET 8 SDK (`dotnet --version` → 8.0.x)
- LabF ve LabH için internet bağlantısı (Sepolia RPC)

## Lab → Proje eşleştirmesi

| Lab README | Proje | Paketler |
|---|---|---|
| `labs/LAB-A-HASH.md` | `LabA-Hash` | Nethereum.Util |
| `labs/LAB-B-MERKLE.md` | `LabB-Merkle` | Nethereum.Util |
| `labs/LAB-C-ECDSA.md` | `LabC-Ecdsa` | Nethereum.Signer, Nethereum.Util |
| `labs/LAB-D-CUZDAN.md` | `LabD-Cuzdan` | Nethereum.HdWallet, NBitcoin |
| `labs/LAB-E-BLOCKCHAIN-ANATOMI.md` | `LabE-BlockchainAnatomi` | Nethereum.Util, Nethereum.RLP, Nethereum.Hex |
| `labs/LAB-F-STATE-ACCOUNT.md` | `LabF-StateAccount` | Nethereum.Web3, Nethereum.Signer, Nethereum.Hex |
| `labs/LAB-H-EVM-OBSERVE.md` | `LabH-Sepolia` | Nethereum.Web3, Nethereum.Signer, Nethereum.Hex |

## Notlar

- Her `Program.cs` ilgili README'deki **case'leri sırayla** uygular — okuyup çalıştırarak ilerlemek en faydalı yol.
- LabF ve LabH **canlı Sepolia RPC** çağırıyor; offline çalışmaz. Her ikisi de **Infura** kullanıyor — `Program.cs` içinde `INFURA_PROJECT_ID` sabitini kendi key'inle değiştir (<https://infura.io> üzerinden ücretsiz al, README'lerde detaylı kurulum var).
- LabH'de faucet'ten test ETH alma adımı **manuel** — kod kullanıcı ENTER'a basana kadar bekler.
