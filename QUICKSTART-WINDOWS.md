# Quick Start - VSIX Build auf Windows

**Für die Weiterarbeit nach dem Clonen auf Windows**

## 1. Repository Setup

```powershell
# Clone Repository
git clone <your-repo-url> C:\dev\sql-hunting-dog
cd C:\dev\sql-hunting-dog

# Checkout VSIX Branch
git checkout vsix

# Status prüfen
git log -1
# Sollte zeigen: "Add VSIX extension for SSMS 18-22 compatibility"
```

## 2. Voraussetzungen prüfen

```powershell
# Visual Studio 2022 vorhanden?
Test-Path "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
# Sollte: True

# SSMS 20 vorhanden?
Test-Path "C:\Program Files (x86)\Microsoft SQL Server Management Studio 20\Common7\IDE\Ssms.exe"
# Sollte: True
```

## 3. Build ausführen

```powershell
# Einfach:
.\build-vsix.ps1

# Ausgabe sollte zeigen:
# ✓ HuntingDog project built successfully
# ✓ NuGet packages restored
# ✓ VSIX extension built successfully
# VSIX package: HuntingDog.VSIX\bin\Debug\HuntingDog.VSIX.vsix
```

## 4. Installation testen

```powershell
# Extension installieren
$target = "C:\Program Files (x86)\Microsoft SQL Server Management Studio 20\Common7\IDE\Extensions\HuntingDog"
New-Item -ItemType Directory -Force -Path $target
Copy-Item -Recurse -Force "HuntingDog.VSIX\bin\Debug\*" $target

# SSMS starten
& "C:\Program Files (x86)\Microsoft SQL Server Management Studio 20\Common7\IDE\Ssms.exe"

# Nach Start:
# - Ctrl+D drücken
# - Tool Window sollte erscheinen
```

## 5. Bei Problemen

### Build schlägt fehl
```powershell
# Logs prüfen
Get-Content error.log -Tail 50

# Manueller Build für Debugging
$msbuild = "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
& $msbuild HuntingDog.VSIX\HuntingDog.VSIX.csproj /p:Configuration=Debug /v:detailed
```

### Extension lädt nicht
```powershell
# SSMS Activity Log prüfen
Get-Content "$env:APPDATA\Microsoft\SQL Server Management Studio\20.0\ActivityLog.xml" -Tail 100
```

### Mit Claude Code fortfahren
```
Claude, führe den Build aus und zeige alle Fehler.
Claude, teste die Extension in SSMS und dokumentiere Probleme.
Claude, behebe den Fehler in [Datei].
```

## 6. Nächste Schritte

Nach erfolgreichem Build und Test:

1. **Funktionstest**: Siehe `VSIX-MIGRATION-STATUS.md` → "Testing"
2. **Bugfixes**: Falls Fehler gefunden werden
3. **Release-Build**: `.\build-vsix.ps1 -Configuration Release`
4. **Dokumentation**: README.md aktualisieren

---

**Alle Details**: Siehe `VSIX-MIGRATION-STATUS.md`
