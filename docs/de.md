# Schnellstart mit QuickDrop 2.1.0

[English](../README.md) · [**Downloads**](https://request10hour.github.io/rustdesk-quickdrop/de/#downloads) · [Kompatibilität und Tests](compatibility.md)

QuickDrop ist eine inoffizielle Erweiterung für RustDesk. Fügen Sie den vollständigen Pfad samt Dateinamen ein und starten Sie die Übertragung direkt in QuickDrop. Das Dateiübertragungsfenster von RustDesk kann geschlossen bleiben. QuickDrop kommt ohne Maus- und Tastaturmakros aus.

> Sie benötigen eine passende offizielle Desktop-Version von RustDesk 1.5.5. QuickDrop prüft die installierte Bibliothek vor dem Verbindungsaufbau. [Versionshinweise](https://github.com/request10hour/rustdesk-quickdrop/releases/tag/v2.1.0)

## Vor dem Start

- **Windows** · Starten Sie die portable EXE oder installieren Sie die MSI für Ihr Benutzerkonto. Verwenden Sie die gleiche Architektur wie RustDesk. Erforderlich ist .NET Framework 4.8 für x64 oder 4.8.1 für ARM64.
- **Linux** · Installieren Sie das Paket für Ihre Distribution und starten Sie quickdrop. Alternativ können Sie das Archiv entpacken und ./QuickDrop/quickdrop starten. Erforderlich sind Python ab 3.9 und Tk ab 8.6. Prüfen Sie die Kompatibilität mit quickdrop --doctor.
- **macOS** · Eine ZIP für Intel und Apple Silicon. Legen Sie RustDesk im Programme-Ordner ab und installieren Sie das passende Python mit Tk von python.org. Die Vorschau wurde auf dem Mac noch nicht getestet. macOS kann die unsignierte, nicht notarisierte App blockieren.

Unsignierte Downloads. Prüfen Sie vor dem Öffnen den SHA-256-Wert. [SHA-256](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/SHA256SUMS.txt)

## Sitzung auswählen

Wenn Linux oder macOS den Fenstertitel ausblendet, geben Sie die numerische RustDesk-ID ein.

Verbinden Sie sich in RustDesk mit dem Zielgerät und wählen Sie es im Sitzungsmenü von QuickDrop aus. QuickDrop liest die numerische ID aus den Fenster- und Tabtiteln von RustDesk. Das Format `ID@Rechnername` wird unterstützt, Aliasnamen werden nicht erkannt. Unter **Sprache** können Sie die Anzeigesprache ändern. Ziehen Sie am weißen Rand, um das Fenster zu verschieben.

QuickDrop öffnet eine eigene Verbindung nur für die Dateiübertragung. Dafür muss die Gegenseite die Übertragung erlauben. RustDesk kann eine gespeicherte Anmeldung verwenden oder ein Passwort, einen Bestätigungscode oder eine Freigabe anfordern. QuickDrop liest keine gespeicherten Zugangsdaten aus und speichert weder Passwörter noch Codes.

## Datei empfangen

Fügen Sie den Pfad auf dem entfernten Gerät ein, etwa `/home/demo/exports/cover.png`, und klicken Sie auf **Empfangen**. Den beim ersten Download gewählten lokalen Ordner merkt sich QuickDrop auch nach einem Neustart. Auf der Schaltfläche steht nur der Ordnername. Bewegen Sie den Mauszeiger darüber, um den vollständigen Pfad zu sehen. Mit einem Klick ändern Sie den Ordner.

## Dateien senden

Unter Windows können Sie Dateien und Ordner aus dem Explorer ziehen. Unter Linux und macOS öffnet ein Rechtsklick im Pfadfeld die Datei- oder Ordnerauswahl. Beim ersten Klick auf **Senden** erscheint ein Eingabefeld. Geben Sie den vollständigen Pfad eines vorhandenen Ordners auf dem Zielgerät ein, etwa `/home/demo/inbox`, und klicken Sie erneut auf **Senden**. QuickDrop merkt sich das Ziel pro Gerät bis zum Beenden der App. Ein Rechtsklick auf **Senden** ändert das Ziel.

## Mehrere Elemente und Abbruch

- Fügen Sie pro Zeile einen Pfad ein. Unterordner, ausgeblendete Elemente und leere Ordner werden mit übertragen.
- QuickDrop überschreibt keine Dateien und führt keine Ordner zusammen. Wählen Sie bei Namenskonflikten einen anderen Zielordner. Verknüpfungen und unter Windows unzulässige Namen werden abgelehnt.
- QuickDrop zeigt den Fortschritt an. **Esc** bricht die laufende und alle wartenden Übertragungen ab. Bereits übertragene Elemente bleiben erhalten. Auf dem entfernten Gerät können unvollständige Daten zurückbleiben.

## Kompatibilität

Unabhängiges Projekt ohne Verbindung zu RustDesk. Sie benötigen eine passende offizielle Desktop-Version von RustDesk 1.5.5. QuickDrop prüft die installierte Bibliothek vor dem Verbindungsaufbau. [RustDesk 1.5.5](https://github.com/rustdesk/rustdesk/releases/tag/1.5.5) · [SHA-256](compatibility.md)
