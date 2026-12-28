# Prise en main de QuickDrop 2.1.0

[English](../README.md) · [**Téléchargements**](https://request10hour.github.io/rustdesk-quickdrop/fr/#downloads) · [Compatibilité et tests](compatibility.md)

QuickDrop est un complément non officiel de RustDesk. Collez le chemin complet, nom du fichier compris, pour lancer un transfert dans QuickDrop. La fenêtre de transfert de RustDesk peut rester fermée. QuickDrop fonctionne sans macro de clavier ou de souris.

> Une version de bureau officielle compatible de RustDesk 1.5.5 est requise. QuickDrop vérifie la bibliothèque installée avant la connexion. [Notes de version](https://github.com/request10hour/rustdesk-quickdrop/releases/tag/v2.1.0)

## Avant de commencer

- **Windows** · Ouvrez le fichier EXE portable ou installez le MSI pour votre compte. Choisissez la même architecture que RustDesk. Il faut .NET Framework 4.8 sur x64 ou 4.8.1 sur ARM64.
- **Linux** · Installez le paquet de votre distribution puis lancez quickdrop. Pour l’archive, décompressez-la et lancez ./QuickDrop/quickdrop. Python 3.9 et Tk 8.6 ou versions ultérieures sont requis. Vérifiez la compatibilité avec quickdrop --doctor.
- **macOS** · Une même archive ZIP pour Intel et Apple Silicon. Installez RustDesk dans Applications et la version de Python avec Tk adaptée à votre Mac depuis python.org. Cet aperçu sans signature ni notarisation n’a pas été testé sur Mac. macOS peut bloquer son ouverture.

Fichiers non signés. Vérifiez le SHA-256 avant de les ouvrir. [SHA-256](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/SHA256SUMS.txt)

## Choisir une session

Choisissez une session dans QuickDrop. Si Linux ou macOS masque le titre de la fenêtre, saisissez l’identifiant numérique RustDesk.

Connectez-vous au poste distant dans RustDesk, puis choisissez-le dans le menu des sessions de QuickDrop. QuickDrop lit les titres des fenêtres et des onglets de RustDesk pour repérer l’identifiant numérique. Le format `ID@machine` est accepté, les alias ne le sont pas. Choisissez **Langue** dans ce menu pour changer de langue. Faites glisser la marge blanche pour déplacer la fenêtre.

QuickDrop ouvre une connexion distincte réservée au transfert de fichiers, qui nécessite l’autorisation du poste distant. Le moteur de RustDesk peut utiliser une connexion mémorisée ou demander un mot de passe, un code de vérification ou l’accord du correspondant. QuickDrop ne lit pas les identifiants enregistrés et ne conserve ni mot de passe ni code.

## Recevoir un fichier

Collez le chemin distant, par exemple `/home/demo/exports/cover.png`, puis cliquez sur **Recevoir**. Choisissez un dossier local au premier téléchargement. QuickDrop le mémorise pour les prochains démarrages. Le bouton affiche le nom du dossier. Survolez-le pour voir le chemin complet ou cliquez dessus pour changer de dossier.

## Envoyer des fichiers

Sous Windows, glissez les éléments depuis l’Explorateur. Sous Linux et macOS, faites un clic droit dans le champ du chemin pour choisir des fichiers ou un dossier. Au premier clic sur **Envoyer**, un champ apparaît. Saisissez le chemin complet d’un dossier distant existant, par exemple `/home/demo/inbox`, puis cliquez de nouveau sur **Envoyer**. QuickDrop garde la destination de chaque poste en mémoire jusqu’à la fermeture de l’application. Un clic droit sur **Envoyer** permet de la modifier.

## Lots et annulation

- Collez un chemin par ligne. Le transfert inclut les sous-dossiers, les éléments masqués et les dossiers vides.
- QuickDrop n’écrase aucun fichier et ne fusionne pas les dossiers. En cas de doublon, changez de destination. Les liens et les noms incompatibles avec Windows sont refusés.
- Suivez la progression dans QuickDrop. **Échap** annule le transfert en cours et ceux en attente. Les éléments déjà transférés sont conservés. Des données incomplètes peuvent subsister sur le poste distant.

## Compatibilité

Projet indépendant sans affiliation avec RustDesk. Une version de bureau officielle compatible de RustDesk 1.5.5 est requise. QuickDrop vérifie la bibliothèque installée avant la connexion. [RustDesk 1.5.5](https://github.com/rustdesk/rustdesk/releases/tag/1.5.5) · [SHA-256](compatibility.md)
