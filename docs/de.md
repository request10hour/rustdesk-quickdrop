# Schnellstart mit QuickDrop 2.0.0

[English](../README.md) · [QuickDrop.exe herunterladen](https://github.com/request10hour/rustdesk-quickdrop/releases/latest/download/QuickDrop.exe)

QuickDrop ist eine inoffizielle Erweiterung für RustDesk. Fügen Sie den vollständigen Pfad samt Dateinamen ein und starten Sie die Übertragung direkt in QuickDrop. Das Dateiübertragungsfenster von RustDesk kann geschlossen bleiben. QuickDrop kommt ohne Maus- und Tastaturmakros aus.

> Erforderlich sind Windows x64, .NET Framework 4.8 und die installierte Version von **RustDesk 1.5.5+73 für Windows x64**. Nur der Build mit der [geprüften SHA-256-Prüfsumme](../README.md#compatibility-and-privacy) wird unterstützt.

## Sitzung auswählen

Verbinden Sie sich in RustDesk mit dem Zielgerät und wählen Sie es im Sitzungsmenü von QuickDrop aus. QuickDrop liest die numerische ID aus den Fenster- und Tabtiteln von RustDesk. Das Format `ID@Rechnername` wird unterstützt, Aliasnamen werden nicht erkannt. Unter **Sprache** können Sie die Anzeigesprache ändern. Ziehen Sie am weißen Rand, um das Fenster zu verschieben.

QuickDrop öffnet eine eigene Verbindung nur für die Dateiübertragung. Dafür muss die Gegenseite die Übertragung erlauben. RustDesk kann eine gespeicherte Anmeldung verwenden oder ein Passwort, einen Bestätigungscode oder eine Freigabe anfordern. QuickDrop liest keine gespeicherten Zugangsdaten aus und speichert weder Passwörter noch Codes.

## Datei empfangen

Fügen Sie den Pfad auf dem entfernten Gerät ein, etwa `/home/demo/exports/cover.png`, und klicken Sie auf **Empfangen**. Den beim ersten Download gewählten lokalen Ordner merkt sich QuickDrop auch nach einem Neustart. Auf der Schaltfläche steht nur der Ordnername. Bewegen Sie den Mauszeiger darüber, um den vollständigen Pfad zu sehen. Mit einem Klick ändern Sie den Ordner.

## Dateien senden

Ziehen Sie Dateien oder Ordner aus dem Explorer in QuickDrop oder fügen Sie einen vollständigen lokalen Pfad ein. Beim ersten Klick auf **Senden** erscheint ein Eingabefeld. Geben Sie den vollständigen Pfad eines vorhandenen Ordners auf dem Zielgerät ein, etwa `/home/demo/inbox`, und klicken Sie erneut auf **Senden**. QuickDrop merkt sich das Ziel pro Gerät bis zum Beenden der App. Ein Rechtsklick auf **Senden** ändert das Ziel.

## Mehrere Elemente und Abbruch

- Fügen Sie pro Zeile einen Pfad ein. Unterordner, ausgeblendete Elemente und leere Ordner werden mit übertragen.
- QuickDrop überschreibt keine Dateien und führt keine Ordner zusammen. Wählen Sie bei Namenskonflikten einen anderen Zielordner. Verknüpfungen und unter Windows unzulässige Namen werden abgelehnt.
- QuickDrop zeigt den Fortschritt an. **Esc** bricht die laufende und alle wartenden Übertragungen ab. Bereits übertragene Elemente bleiben erhalten. Auf dem entfernten Gerät können unvollständige Daten zurückbleiben.

## Kompatibilität

QuickDrop nutzt die `librustdesk.dll` Ihrer separat installierten RustDesk-Version. Die [interne Flutter-Schnittstelle](https://github.com/rustdesk/rustdesk/blob/1.5.5/src/flutter_ffi.rs) kann sich von Build zu Build ändern. QuickDrop lädt die DLL nur bei übereinstimmender SHA-256-Prüfsumme.
