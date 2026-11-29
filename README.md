# NumberCraft

A fast, friendly number base converter for the Windows desktop, written in C#.

Type a value in any field — decimal, binary, octal, hexadecimal or any base up to 36 —
and every other field follows immediately. Decimal is the primary field, so the app
opens ready for everyday numbers, but the engine is arbitrary-precision and has no
64-bit ceiling.

[![Build](https://github.com/sonuslucis-debug/NumberCraft/actions/workflows/build.yml/badge.svg)](https://github.com/sonuslucis-debug/NumberCraft/actions/workflows/build.yml)

![NumberCraft, dark theme](docs/screenshots/dark.png)

## Features

- **Live conversion across 14 fields** — decimal, binary, octal, hexadecimal, ternary,
  quaternary, quinary, senary, septenary, duodecimal, vigesimal, base 32, base 36, and
  a custom base selector for anything from 2 to 36.
- **Arbitrary precision** — values are `BigInteger`, so million-digit numbers work as
  well as `255`. Input is capped at 4,096 characters per field.
- **Two's complement views** at 8, 16, 32 and 64 bits, with signed and unsigned
  interpretations and overflow badges.
- **Encodings** — Roman numerals, Unicode code point (character, block and category),
  UTF-8, UTF-16, UTF-32, Base64, HTML entity, IPv4, IPv6 and CSS colours with a swatch.
- **Display options** — toggle `0b` / `0o` / `0x` prefixes, digit grouping, and
  uppercase letters in bases above 10.
- **History** — the last 25 conversions, restorable with one click and kept across
  launches.
- **Light and dark themes** built on the Sonus Lucis house style, with the Montserrat
  typeface bundled under the SIL Open Font License.
- **Keyboard-first** — `Ctrl+1` to `Ctrl+5` jump to a field, `F1` opens About,
  `Esc` reverts an invalid edit.

![NumberCraft, light theme](docs/screenshots/light.png)

## Number syntax

| Input | Meaning |
| --- | --- |
| `255` | Plain digits in the field's own base |
| `-FF`, `+255` | Leading sign |
| `0b1111`, `0o377`, `0xFF`, `0d255` | Prefix, accepted only when it matches the field's base |
| `1111 1111`, `1_000`, `1'000`, `1,000` | Grouping separators are ignored |

Digits outside the base are rejected with an inline message that names the offending
character.

## Download

The latest Windows x64 build is attached to [Releases](https://github.com/sonuslucis-debug/NumberCraft/releases/latest).
Unzip it and run `NumberCraft.exe` — the package is self-contained, so no .NET installation
is required. WebView2 ships with Windows 10 and 11; older systems can install the
[WebView2 runtime](https://developer.microsoft.com/microsoft-edge/webview2/).

## Running

Requirements: Windows 10 or 11 with the
[WebView2 runtime](https://developer.microsoft.com/microsoft-edge/webview2/) (already
present on current Windows builds) and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
dotnet run --project src/NumberCraft.App
```

To produce a self-contained folder you can copy elsewhere:

```powershell
dotnet publish src/NumberCraft.App -c Release -r win-x64 --self-contained false -o publish
```

Then run `publish\NumberCraft.exe`.

## Building and testing

```powershell
dotnet build NumberCraft.sln
dotnet test NumberCraft.sln
```

The test suite covers parsing, formatting, analysis, Roman numerals and encodings
(86 tests). The GitHub Actions workflow builds, tests and publishes a Windows x64
artifact on every push to `main`.

## Project layout

```
NumberCraft.sln
src/
  NumberCraft.Core/          conversion engine, no UI dependencies
    NumberParser.cs          text to BigInteger, with error positions
    NumberFormatter.cs       BigInteger to text, prefixes and grouping
    NumberAnalyzer.cs        bit widths, encodings, properties
    RomanNumerals.cs         classical Roman numerals
    UnicodeDetails.cs        blocks, categories and ASCII names
  NumberCraft.App/           Photino.NET desktop host
    Program.cs               window, icon, message bridge
    Bridge/                  request/response DTOs and the conversion service
    wwwroot/                 HTML, CSS, JavaScript, fonts and images
tests/
  NumberCraft.Core.Tests/    xUnit suite
```

The UI is HTML/CSS/JavaScript rendered in WebView2. Conversions happen in C#: the page
posts JSON through `window.external.sendMessage`, the host replies through
`receiveMessage`, and the page fills every field from the response. All number work
therefore lives in one tested place rather than being duplicated in JavaScript.

## Credits

- **Programming** — OpenCode agent · DeepSeek V4.1 Flash Free
- **Design language** — Sonus Lucis house style, light and dark
- **Typeface** — Montserrat, bundled under the SIL Open Font License (`wwwroot/fonts/OFL.txt`)
- **Runtime** — C#, .NET 8, [Photino.NET](https://github.com/tryphotino/photino.NET) and WebView2

Website: [sonuslucis.com](https://sonuslucis.com)

## Licence

MIT — see [LICENSE](LICENSE).
