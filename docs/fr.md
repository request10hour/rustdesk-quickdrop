# Prise en main de QuickDrop 2.0.0

[English](../README.md) · [Télécharger QuickDrop.exe](https://github.com/request10hour/rustdesk-quickdrop/releases/latest/download/QuickDrop.exe)

QuickDrop est un complément non officiel de RustDesk. Collez le chemin complet, nom du fichier compris, pour lancer un transfert dans QuickDrop. La fenêtre de transfert de RustDesk peut rester fermée. QuickDrop fonctionne sans macro de clavier ou de souris.

> Windows x64, .NET Framework 4.8 et la version installée de **RustDesk 1.5.5+73 pour Windows x64** sont nécessaires. Seule la compilation dont [l’empreinte SHA-256 a été vérifiée](../README.md#compatibility-and-privacy) est prise en charge.

## Choisir une session

Connectez-vous au poste distant dans RustDesk, puis choisissez-le dans le menu des sessions de QuickDrop. QuickDrop lit les titres des fenêtres et des onglets de RustDesk pour repérer l’identifiant numérique. Le format `ID@machine` est accepté, les alias ne le sont pas. Choisissez **Langue** dans ce menu pour changer de langue. Faites glisser la marge blanche pour déplacer la fenêtre.

QuickDrop ouvre une connexion distincte réservée au transfert de fichiers, qui nécessite l’autorisation du poste distant. Le moteur de RustDesk peut utiliser une connexion mémorisée ou demander un mot de passe, un code de vérification ou l’accord du correspondant. QuickDrop ne lit pas les identifiants enregistrés et ne conserve ni mot de passe ni code.

## Recevoir un fichier

Collez le chemin distant, par exemple `/home/demo/exports/cover.png`, puis cliquez sur **Recevoir**. Choisissez un dossier local au premier téléchargement. QuickDrop le mémorise pour les prochains démarrages. Le bouton affiche le nom du dossier. Survolez-le pour voir le chemin complet ou cliquez dessus pour changer de dossier.

## Envoyer des fichiers

Glissez des fichiers ou dossiers depuis l’Explorateur ou collez un chemin local complet. Au premier clic sur **Envoyer**, un champ apparaît. Saisissez le chemin complet d’un dossier distant existant, par exemple `/home/demo/inbox`, puis cliquez de nouveau sur **Envoyer**. QuickDrop garde la destination de chaque poste en mémoire jusqu’à la fermeture de l’application. Un clic droit sur **Envoyer** permet de la modifier.

## Lots et annulation

- Collez un chemin par ligne. Le transfert inclut les sous-dossiers, les éléments masqués et les dossiers vides.
- QuickDrop n’écrase aucun fichier et ne fusionne pas les dossiers. En cas de doublon, changez de destination. Les liens et les noms incompatibles avec Windows sont refusés.
- Suivez la progression dans QuickDrop. **Échap** annule le transfert en cours et ceux en attente. Les éléments déjà transférés sont conservés. Des données incomplètes peuvent subsister sur le poste distant.

## Compatibilité

RustDesk est distribué séparément. QuickDrop utilise la bibliothèque `librustdesk.dll` installée avec RustDesk. Son [interface Flutter interne](https://github.com/rustdesk/rustdesk/blob/1.5.5/src/flutter_ffi.rs) peut changer d’une compilation à l’autre. QuickDrop vérifie donc l’empreinte SHA-256 de la DLL avant de la charger.
