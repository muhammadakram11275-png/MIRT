<p align="center">
  <img src="MIRT.png" width="148" alt="MIRT logo">
</p>
<h1 align="center">MIRT</h1>
<p align="center">Build small apps, run local tools and verify file deliveries from a Windows desktop.</p>
<p align="center">
  <a href="https://github.com/muhammadakram11275-png/MIRT/releases/tag/v1.1.0-preview.1">Download preview</a> ·
  <a href="DESKTOP-BN.txt">বাংলা গাইড</a> ·
  <a href="LOCAL-TESTS.txt">Test results</a> ·
  <a href="COPYING">MIT license</a>
</p>

## Start with MIRT Desktop

Download the [Windows x64 installer](https://github.com/muhammadakram11275-png/MIRT/releases/download/v1.1.0-preview.1/MIRT-Desktop-1.1-Setup.exe) or the [portable app](https://github.com/muhammadakram11275-png/MIRT/releases/download/v1.1.0-preview.1/MIRT-Desktop.exe). Choose one. Windows 10 or 11 with .NET Framework 4.8 is recommended. This preview is unsigned. Compare the download with [SHA256SUMS.txt](SHA256SUMS.txt) before opening it.

| Try this | What happens |
| --- | --- |
| `খরচের হিসাব বানাও` | Creates an expense tracker with local storage and JSON export |
| `make a task list` | Builds a checklist you can open in a browser |
| `notes app` | Creates a notebook in your projects folder |
| `cmd dir` | Lists files in your local workspace |
| `receipt` | Creates or checks a SHA-256 file receipt |
| `help` | Shows the available commands |

Choose **My projects** and open **index.html** to use your new app. Export a backup before moving a project to a different computer or browser.

### Verify a delivery

A creator can send a small `.mirtwork` receipt with a file. The recipient chooses **Verify a delivery**, selects the receipt and then the original file. The check runs locally. Compare the receipt with a copy from a trusted channel. A match confirms the bytes only. It cannot establish authorship, payment or safety.

### Optional tools

- Docker and Ubuntu commands require a running Docker engine or WSL installation.
- AI connection supports a local or HTTPS chat-completions endpoint. Each request asks for confirmation. Providers may charge for use.
- Custom `/cmd` commands run with your Windows permissions after confirmation. Review the full command first. AI replies are never executed automatically.

## MIRT Core 31.3

**Development source only.** MIRT Core is an independent C++/Qt fork of [Bitweb Core v31.3](https://github.com/bitweb-project/bitweb/releases/tag/v31.3). The Desktop download does not include a compiled Core wallet. No public mainnet, exchange listing or live payments are available. Do not send funds or reuse a wallet from another chain.

The proposed issuance ceiling is 270 million MIRT, including a 100,000 MIRT founder allocation. The receiving key is unset and block 1 is blocked. A paid Work request on a future configured network would propose a separate 0.10 MIRT founder payment for review. File verification is free.

### Build and verify

The Desktop sources are directly available in this repository. On Windows, use PowerShell to run `.\build-desktop.ps1` followed by `.\build-setup.ps1` from the root. Outputs are written to `dist/Desktop`.

1. Download the [local build kit](https://github.com/muhammadakram11275-png/MIRT/releases/download/v1.1.0-preview.1/MIRT-Local-Kit-Windows-x64.zip) and extract the outer ZIP. Leave the source ZIP beside `MIRT-Local-Build.exe`.
2. Select **Verify chain** with Node.js 26 installed, or **Build Desktop** to rebuild the app and setup locally. [বাংলা বিল্ড নির্দেশনা](LOCAL-BN.txt)
3. For the full C++ and Qt tree, extract [MIRT-Core-31.3-Local-Source.zip](MIRT-Core-31.3-Local-Source.zip) and follow its INSTALL.md. From the extracted project root, run the following offline checks.

```sh
node mirt/genesis.cjs --check
node mirt/check-chain.cjs
python -B mirt/vectors.py
```

The 102-block regtest fixture uses publicly known test keys. Offline proof and signature checks passed. Compiled-node replay, two-node synchronization and the Qt wallet still need verification.

## Contributing

Please report reproducible, non-sensitive bugs in [Issues](https://github.com/muhammadakram11275-png/MIRT/issues). Include the operating system, build version and steps to reproduce. Keep private keys, wallet files, API tokens and personal documents out of public reports. See [SECURITY.md](SECURITY.md) before reporting security concerns.

The software is distributed under the [MIT license](COPYING). Original Bitcoin Core and Bitweb notices are preserved. MIRT is an independent project.
