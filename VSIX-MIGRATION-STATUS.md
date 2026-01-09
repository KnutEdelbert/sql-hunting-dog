# VSIX Migration Status - SQL Hunting Dog

**Stand**: 2026-01-09
**Branch**: `vsix`
**Commit**: `39f690f` - "Add VSIX extension for SSMS 18-22 compatibility"

## ✅ Was wurde implementiert

Die **komplette VSIX-Migration für SSMS 18-22** ist abgeschlossen und committed. Alle kritischen Komponenten wurden nach dem genehmigten Plan umgesetzt.

### Neue VSIX-Komponenten (HuntingDog.VSIX/)

| Datei | Zweck | Status |
|-------|-------|--------|
| `HuntingDog.VSIX.csproj` | VSIX-Projektdatei (.NET 4.8, VS SDK 17.0) | ✅ |
| `source.extension.vsixmanifest` | VSIX-Manifest für Installation | ✅ |
| `HuntingDogPackage.cs` | AsyncPackage (ersetzt COM Connect.cs) | ✅ |
| `HuntingDogToolWindow.cs` | ToolWindowPane (hostet WPF UI) | ✅ |
| `HuntingDogCommand.cs` | Command Handler für Ctrl+D | ✅ |
| `SSMSServiceProvider.cs` | Service Abstraction (ersetzt ServiceCache) | ✅ |
| `HuntingDogPackage.vsct` | Command Table (Keyboard Bindings) | ✅ |
| `Properties/AssemblyInfo.cs` | Assembly-Metadaten | ✅ |
| `Resources/footprint.png` | Extension-Icon | ✅ |

### Geänderte Core-Komponenten

| Datei | Änderung | Grund |
|-------|----------|-------|
| `HuntingDog/Engine/ObjectExplorerManager.cs` | TreeView-basierte Event-Subscription | IObjectExplorerEventProvider existiert nicht mehr in SSMS 18+ |
| `HuntingDog/DogFace/Face.xaml.cs` | HideRequested Event hinzugefügt | VSIX Tool Window Hide-Integration |
| `HuntingDog/Engine/ManagementStudioController.cs` | Hybrid ServiceCache/SSMSServiceProvider | Rückwärtskompatibilität zu COM Add-in |
| `HuntingDog.sln` | VSIX-Projekt hinzugefügt | Build-Integration |

### Build-Infrastruktur

- **`build-vsix.ps1`**: PowerShell-Skript für Windows-Build (3 Schritte: HuntingDog → Restore → VSIX)

## 🎯 Nächste Schritte

### 1. Projekt auf Windows clonen

```powershell
# In PowerShell auf Windows
cd C:\dev
git clone <repository-url> sql-hunting-dog
cd sql-hunting-dog
git checkout vsix
```

### 2. Build durchführen

```powershell
# Automatischer Build (empfohlen)
.\build-vsix.ps1

# Oder manuell mit MSBuild
$msbuild = "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
& $msbuild HuntingDog\HuntingDog.csproj /p:Configuration=Debug
& $msbuild HuntingDog.VSIX\HuntingDog.VSIX.csproj /t:Restore /p:Configuration=Debug
& $msbuild HuntingDog.VSIX\HuntingDog.VSIX.csproj /p:Configuration=Debug
```

**Voraussetzungen**:
- Visual Studio 2022 mit VS SDK
- SSMS 20.x (für SqlWorkbench.Interfaces.dll)

### 3. Testen in SSMS 20

**Installation**:
```powershell
# Manuelle Kopie (VSIXInstaller funktioniert nicht für SSMS 18-20)
$source = "HuntingDog.VSIX\bin\Debug"
$target = "C:\Program Files (x86)\Microsoft SQL Server Management Studio 20\Common7\IDE\Extensions\HuntingDog"
New-Item -ItemType Directory -Force -Path $target
Copy-Item -Recurse -Force "$source\*" $target
```

**Verifizierung**:
1. SSMS 20 starten
2. `Ctrl+D` drücken
3. "Hunting Dog" Tool Window sollte erscheinen
4. Mit SQL Server verbinden → Server sollte in Dropdown erscheinen
5. Suche testen: z.B. "Customer" → Tabellen/Views/SPs sollten gefunden werden
6. Doppelklick auf Ergebnis → Navigation zu Object Explorer sollte funktionieren

## 📋 Offene Aufgaben

### Testing (Priorität: HOCH)

- [ ] **Build auf Windows durchführen**
  - [ ] Compilation erfolgreich
  - [ ] Keine Warnungen/Fehler
  - [ ] VSIX-Datei wird erzeugt

- [ ] **Funktionstest in SSMS 20**
  - [ ] Extension lädt ohne Fehler
  - [ ] Tool Window öffnet mit Ctrl+D
  - [ ] Server-Erkennung funktioniert
  - [ ] Suche findet Objekte
  - [ ] Navigation zu Object Explorer funktioniert
  - [ ] Rechtsklick-Aktionen (SELECT, MODIFY, EXECUTE, DESIGN) funktionieren

- [ ] **Performance-Test**
  - [ ] 10.000+ Objekte indexieren
  - [ ] Mehrere Server gleichzeitig
  - [ ] Memory Leak-Test (50x Öffnen/Schließen)

### Bugfixes (falls beim Testing gefunden)

Siehe Plan-Datei: `.claude/plans/peaceful-crunching-shannon.md`

### Dokumentation

- [ ] README.md aktualisieren mit VSIX-Installationsanweisungen
- [ ] Changelog/Release Notes erstellen
- [ ] Screenshots für SSMS 20 hinzufügen

### Release

- [ ] Release-Build erstellen
- [ ] Signierung (optional)
- [ ] GitHub Release mit VSIX-Artefakt
- [ ] Website aktualisieren (sql-hunting-dog.com)

## 🔧 Technische Details

### Architektur-Änderungen

**Vorher (COM Add-in für SSMS 2008-2014)**:
```
Connect.cs (IDTExtensibility2)
    ↓
AddinCreater.cs (Windows2.CreateToolWindow2)
    ↓
ucHost.cs (WinForms ElementHost)
    ↓
Face.xaml (WPF UI)
```

**Nachher (VSIX für SSMS 18-22)**:
```
HuntingDogPackage.cs (AsyncPackage)
    ↓
HuntingDogToolWindow.cs (ToolWindowPane)
    ↓
ucHost.cs (WinForms ElementHost) [unverändert]
    ↓
Face.xaml (WPF UI) [minimal geändert]
```

### Event-Subscription-Änderung

**Alt (SSMS 2008-2014)**:
```csharp
IObjectExplorerEventProvider provider = ...;
provider.SelectionChanged += Handler;
```

**Neu (SSMS 18-22)**:
```csharp
var treeProperty = objectExplorer.GetType()
    .GetProperty("Tree", BindingFlags.NonPublic | ...);
TreeView tree = (TreeView)treeProperty.GetValue(objectExplorer, null);
tree.AfterSelect += TreeView_AfterSelect;
```

### Hybrid Service Provider

Beide Systeme (COM Add-in + VSIX) verwenden jetzt denselben Code:

```csharp
// Versuche VSIX zuerst, Fallback zu COM Add-in
try {
    if (HuntingDog.VSIX.SSMSServiceProvider.Instance != null)
        return SSMSServiceProvider.Instance.ScriptFactory;
} catch {
    return ServiceCache.ScriptFactory; // COM Add-in
}
```

## 🐛 Bekannte Einschränkungen

1. **Manuelle Installation**: SSMS 18-20 unterstützen keinen VSIXInstaller
2. **SqlWorkbench.Interfaces**: Muss aus SSMS-Installation referenziert werden (nicht als NuGet verfügbar)
3. **Reflection-basiert**: TreeView-Event-Subscription ist fragil (könnte in zukünftigen SSMS-Versionen brechen)
4. **COM-Interop auf WSL2**: Build nur auf nativem Windows möglich

## 📚 Wichtige Referenzen

### Recherchierte Extensions (Beweis, dass Ansatz funktioniert)
- [SSMS-Schema-Folders](https://github.com/nicholas-ross/SSMS-Schema-Folders) - SSMS 18-22
- [SSMSPlus](https://github.com/akarzazi/SSMSPlus) - SSMS 18-20
- [Object Explorer Menu](https://github.com/brink-daniel/ssms-object-explorer-menu) - SSMS 18+

### Microsoft Dokumentation
- [SMO v161 Changelog](https://raw.githubusercontent.com/Microsoft/sqlmanagementobjects/master/Nuget/CHANGELOG.md)
- [Install Extensions in SSMS](https://learn.microsoft.com/en-us/ssms/install-extensions-in-sql-server-management-studio-ssms)
- [VS Extensibility GUIDs](https://learn.microsoft.com/en-us/visualstudio/extensibility/internals/guids-and-ids-of-visual-studio-commands)

### Detaillierter Plan
Siehe `.claude/plans/peaceful-crunching-shannon.md` für vollständige Recherche-Ergebnisse, Risikobewertung und Implementierungsdetails.

## 💡 Claude Code Kontext

Wenn Sie mit Claude Code weiterarbeiten, können Sie direkt fragen:

- "Führe den Build auf Windows durch und zeige die Ergebnisse"
- "Teste die Extension in SSMS 20 und dokumentiere Probleme"
- "Behebe Fehler XYZ aus dem Build"
- "Erstelle einen Release-Build mit Signierung"

Alle notwendigen Informationen sind in:
- Diese Datei (VSIX-MIGRATION-STATUS.md)
- `.claude/plans/peaceful-crunching-shannon.md` (Detaillierter Plan)
- `CLAUDE.md` (Projektübersicht und Build-Commands)
- `build-vsix.ps1` (Build-Skript)

---

**Erstellt von**: Claude Sonnet 4.5
**Letztes Update**: 2026-01-09 09:00 CET
