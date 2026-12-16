# Third-party components

Components shipped in the clawPDF installer. License texts are installed to
`docs\licenses` and are in [`src/clawPDF/docs/licenses`](../src/clawPDF/docs/licenses).

Only files **built from this repository** by GitHub Actions are signed by this project (see
[CODE_SIGNING_POLICY.md](../CODE_SIGNING_POLICY.md)). Third-party binaries are shipped as
published by their authors.

## Built from source in this repository

| Component | Files | License |
|-----------|-------|---------|
| clawPDF (application, Bridge, SetupHelper, libraries) | `clawPDF.exe`, `clawPDF.Bridge.exe`, `SetupHelper.exe`, `clawPDF.*.dll` | AGPL-3.0 |
| clawmon port monitor (based on MFILEMON) | `clawmon\*\clawmon.dll`, `clawmonui.dll` | GPL-2.0 |
| ftplib | `clawSoft.ftplib.dll` | MIT |
| SystemWrapper | `SystemWrapper.dll`, `SystemInterface.dll` | Ms-PL |

## Open-source binaries (NuGet packages and releases)

| Component | Files | License |
|-----------|-------|---------|
| Ghostscript 10.08.1 (Artifex), including Tesseract OCR | `gsdll32.dll`, `gsdll64.dll`, `clawmon\*\ghostpdf.ppd` | AGPL-3.0 |
| Tesseract language data | `tessdata\*.traineddata` | Apache-2.0 |
| iText 7 | `itext.*.dll` | AGPL-3.0 |
| BouncyCastle | `BouncyCastle.Crypto.dll` | MIT |
| NLog | `NLog.dll` | BSD-3-Clause |
| PdfToSvg.NET | `PdfToSvg.dll` | MIT |
| Newtonsoft.Json, Microsoft.Extensions.*, System.* (.NET packages) | various | MIT |
| Modern UI Icons | embedded icons | CC BY-ND 3.0 |

## Closed-source binaries

These files were already part of the original clawPDF 0.9.3 and are redistributed unchanged:

| Component | Files | License |
|-----------|-------|---------|
| pdfforge DataStorage, DynamicTranslator (settings storage, translations) | `DataStorage.dll`, `DynamicTranslator.dll` | pdfforge Freeware License |
| Microsoft PostScript printer driver (the printer driver that clawPDF's printer uses) | `clawmon\*\PSCRIPT5.DLL`, `PS5UI.DLL`, `PSCRIPT.NTF`, `PSCRIPT.HLP` | Microsoft, part of Windows |
| WPF Aero2 theme (.NET Framework) | `PresentationFramework.Aero2.dll` | Microsoft .NET Framework |
