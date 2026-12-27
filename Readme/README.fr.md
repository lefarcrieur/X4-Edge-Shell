# X4 Edge Shell

**Affichez le cockpit X4 Telemetry Live sur un écran secondaire, sans jamais perdre
le focus du jeu.**

X4 Edge Shell est une petite application Windows qui affiche la page du mod
[X4 Telemetry Live](https://www.nexusmods.com/x4foundations/mods/2605) dans une
fenêtre plein écran, sans barre de navigateur ni onglet.

Elle est née d'un problème précis : le mod envoie ses commandes au jeu par des
touches clavier, et un navigateur fait perdre le focus à X4 dès qu'on clique
dedans. Ici, la fenêtre **ne devient jamais active**, et les touches sont postées
directement à la fenêtre du jeu. Vous cliquez sur un bouton du cockpit, X4 réagit,
et votre partie ne bronche pas.

Elle a été écrite pour un **Corsair Xeneon Edge** (14,5 pouces, 2560 × 720, soit
32:9), mais fonctionne sur n'importe quel écran — y compris une tablette ou un
second moniteur classique.

---

## Sommaire

- [Fonctionnalités](#fonctionnalités)
- [Aperçu](#aperçu)
- [Prérequis](#prérequis)
- [Installation](#installation)
- [Compilation depuis les sources](#compilation-depuis-les-sources)
- [Utilisation](#utilisation)
- [Raccourcis](#raccourcis)
- [Réglages](#réglages)
- [Dépannage](#dépannage)
- [Comment ça marche](#comment-ça-marche)
- [Publier l'application](#publier-lapplication)
- [Crédits et licence](#crédits-et-licence)

---

## Fonctionnalités

- **Fenêtre plein écran sans chrome** — ni bordure, ni barre d'adresse, ni onglet.
  Pour vous, c'est une application, pas une page web.
- **Le focus du jeu est préservé** — la fenêtre ne s'active jamais, même au clic.
- **Relais de touches direct** — les commandes sont postées à la fenêtre de X4.
- **Placement automatique** — la fenêtre se place sur l'écran à la résolution
  demandée, sans dépendre de son numéro.
- **Bande des raccourcis** — un rappel discret en bas de l'écran, qui laisse le
  cockpit intact.
- **Arrêt propre** — à la fermeture, le serveur du mod est arrêté avec l'application.
- **Portable** — aucun installateur, aucune inscription dans le registre, aucun
  fichier système touché.

---

## Aperçu

```
┌──────────────────────────────────────────────────────┐
│                                                      │
│            cockpit du mod, plein écran               │
│                                                      │
├──────────────────────────────────────────────────────┤
│  Ctrl+Maj+Q fermer    Ctrl+Maj+H masquer    …        │
└──────────────────────────────────────────────────────┘
```

---

## Prérequis

| Élément | Remarque |
|---|---|
| Windows | 10 ou 11, 64 bits |
| X4: Foundations | avec le mod **X4 Telemetry Live** installé |
| Serveur du mod | `X4Telemetry_Server.exe`, à lancer avant l'application |
| WebView2 Runtime | présent sur Windows 11 ; sinon à installer (gratuit, Microsoft) |
| Pour compiler | Visual Studio 2022 ou 2026, charge **Développement .NET Desktop** |

> L'application ne remplace **pas** le mod ni son serveur. Elle affiche leur page :
> les deux doivent être installés et le serveur lancé.
>
> **C'est la cause de l'erreur « site inaccessible »** : sans le serveur en
> marche, il n'y a aucune page à afficher, quel que soit le port.

---

## Installation

### Avec un exécutable fourni

1. Décompressez l'archive où vous voulez.
2. Lancez `X4EdgeShell.exe`.

Aucune installation, aucun droit administrateur.

### Premier lancement

Un fichier `X4EdgeShell.json` se crée à côté de l'exécutable. Ouvrez-le et vérifiez
deux valeurs :

```json
{
  "serverUrl": "http://localhost:8080/",
  "monitorIndex": 0
}
```

- `serverUrl` — l'adresse affichée par la console du serveur du mod
- `monitorIndex` — l'écran cible (`0` = premier, `1` = second)

### Comment la fenêtre choisit son écran

Le placement se fait en deux temps, dans cet ordre :

1. **Par la résolution** — `targetWidth` et `targetHeight` (2560 × 720 par défaut).
   C'est l'écran dont la résolution correspond exactement qui est choisi.
2. **Par le numéro** — `monitorIndex`, utilisé seulement si aucun écran ne
   correspond à la résolution demandée.

Ces valeurs par défaut visent un **Corsair Xeneon Edge** (2560 × 720). Si votre
écran secondaire a une autre résolution, `monitorIndex` restera donc sans effet :
la fenêtre s'ouvrira sur votre écran principal.

**Pour viser votre écran, deux solutions :**

- Renseignez sa résolution exacte dans `targetWidth` et `targetHeight` — c'est la
  méthode fiable, indépendante de l'ordre de branchement.
- Ou mettez `monitorIndex` à `-1` : la fenêtre se place au centre, et vous la
  déplacez vous-même sur l'écran voulu.

---

## Compilation depuis les sources

### Ce qu'il faut

- **Visual Studio 2022 ou 2026** avec la charge *Développement .NET Desktop*
- Le **.NET 8 SDK** (inclus dans Visual Studio à jour)

### Étapes

1. Ouvrez `X4EdgeShell.sln` dans Visual Studio.
2. Choisissez **Release** et **x64** dans la barre d'outils.
3. Menu **Générer ▸ Générer la solution** (`Ctrl+Maj+B`).
4. L'exécutable se trouve dans :

```
X4EdgeShell\bin\x64\Release\net8.0-windows\win-x64\X4EdgeShell.exe
```

En ligne de commande :

```bash
dotnet build -c Release
```

---

## Utilisation

### Ordre de démarrage

1. Lancez `X4Telemetry_Server.exe` — laissez la console ouverte.
2. Lancez `X4EdgeShell.exe`.
3. Lancez X4: Foundations et chargez une partie.

Le cockpit suit automatiquement le vaisseau que vous pilotez.

### Fermer

Utilisez `Ctrl+Maj+Q`. L'application ferme le serveur du mod dans la foulée, s'il
tourne encore.

---

## Raccourcis

| Raccourci | Action |
|---|---|
| `Ctrl+Maj+Q` | Fermer le cockpit et le serveur du mod |
| `Ctrl+Maj+H` | Masquer ou afficher la fenêtre |
| `Ctrl+Maj+R` | Recharger la page du cockpit |
| `Ctrl+Maj+F` | Passer en plein écran ou en fenêtre |

Ces raccourcis sont enregistrés au niveau du système : ils fonctionnent même
lorsque X4 est au premier plan.

---

## Réglages

Le fichier `X4EdgeShell.json` se trouve à côté de l'exécutable.

| Champ | Défaut | Rôle |
|---|---|---|
| `serverUrl` | `http://localhost:8080/` | Adresse du serveur du mod |
| `monitorIndex` | `0` | Écran cible (`-1` = choisir à la main) |
| `targetWidth` | `2560` | Largeur de l'écran visé (prioritaire sur `monitorIndex`) |
| `targetHeight` | `720` | Hauteur de l'écran visé |
| `showOnStart` | `true` | Afficher la fenêtre au démarrage |
| `hideWhenGameFocused` | `false` | Masquer quand X4 est au premier plan |
| `targetProcessName` | `X4` | Nom du processus du jeu |
| `serverPath` | *(vide)* | Dossier du serveur (facultatif : sinon recherche par nom) |
| `stopServerOnExit` | `true` | Arrêter le serveur à la fermeture |
| `keyHoldMs` | `60` | Durée d'un appui de touche |
| `pollIntervalMs` | `400` | Fréquence de recherche de la fenêtre X4 |

Pour repartir des valeurs par défaut, supprimez le fichier : il sera recréé au
lancement suivant.

---

## Dépannage

| Symptôme | Cause probable |
|---|---|
| Écran noir, « Cockpit injoignable » | Le serveur du mod n'est pas lancé |
| « Site inaccessible » ou « Impossible d'atteindre cette page » | Le serveur du mod n'est pas lancé, ou `serverUrl` ne correspond pas à l'adresse de sa console |
| La fenêtre n'apparaît nulle part | Mauvais `monitorIndex` — mettez `-1` pour choisir à la main |
| Le texte est flou | Le manifeste DPI n'est pas pris en compte : recompilez |
| Les boutons du cockpit ne réagissent pas | X4 n'est pas la fenêtre active, ou la touche n'est pas assignée dans le jeu |
| Aucun raccourci ne répond | Une autre application occupe déjà la combinaison |
| « WebView2 Runtime introuvable » | Installez le runtime Evergreen de Microsoft |

### « Site inaccessible » — la cause la plus fréquente

Si l'application affiche une page d'erreur du type **« site inaccessible »**,
**« impossible d'atteindre cette page »** ou **« cockpit injoignable »**, la cause
est presque toujours la même : **le serveur du mod n'est pas lancé**.

L'application n'affiche pas sa propre interface — elle affiche la page servie par
`X4Telemetry_Server.exe`. Sans lui, il n'y a rien à afficher.

**À vérifier dans l'ordre :**

1. `X4Telemetry_Server.exe` est-il lancé ? Sa console doit être ouverte.
2. La console affiche-t-elle `Cockpit available at:` suivi d'une adresse ?
3. Cette adresse correspond-elle à `serverUrl` dans `X4EdgeShell.json` ?
   Par défaut : `http://localhost:8080/`.
4. Le serveur a-t-il échoué au démarrage ? Sa console indique alors
   `Could not start the web server on port …` — un autre programme occupe le port,
   et il faut le changer dans le `config.json` du serveur.

### Les autres repères de la console

La console du serveur affiche son état en permanence. La ligne
`X4 connected, receiving telemetry` confirme que le jeu et le serveur se parlent.

---

## Comment ça marche

### Le focus, préservé en deux temps

**La fenêtre ne s'active jamais.** Elle est créée avec le style étendu
`WS_EX_NOACTIVATE` et `ShowActivated="False"`. Windows ne l'active donc pas, et X4
reste la fenêtre active en permanence.

**Les touches sont postées, pas simulées.** `KeyRelay.cs` retrouve la fenêtre de X4
par `EnumWindows`, puis lui adresse les touches avec `PostMessage` :

```csharp
PostMessage(hwndX4, WM_KEYDOWN, vk, scan);
PostMessage(hwndX4, WM_KEYUP,   vk, scan);
```

Un message posté arrive dans la file de la fenêtre ciblée sans qu'elle soit activée :
X4 traite la touche, votre fenêtre ne bouge pas.

### La bande du bas, et le piège du WebView2

Le WebView2 est une surface native : il recouvre systématiquement ce que WPF
dessine par-dessus. La bande des raccourcis est donc placée **à côté** du cockpit,
dans une seconde ligne de la grille — jamais superposée.

---

## Publier l'application

### Contenu de l'archive

L'application est portable : rien à installer, rien à inscrire dans le système.
Deux dossiers créés à l'usage, et c'est tout :

- `X4EdgeShell.json` — vos réglages, à côté de l'exécutable
- `%LOCALAPPDATA%\X4EdgeShell\` — le cache du WebView2

### Exécutable autonome

Pour qu'un utilisateur n'ait pas besoin d'installer .NET :

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

L'archive passe alors de quelques centaines de kilo-octets à une soixantaine de
mégaoctets, mais elle démarre sur n'importe quelle machine Windows.

> Le **WebView2 Runtime** reste nécessaire et n'est pas inclus. Installez-le depuis
> le site de Microsoft s'il manque.

### Ce qu'il faut joindre

- L'exécutable, ou les sources complètes avec le fichier de solution
- Cette notice
- Un rappel : le mod X4 Telemetry Live et son serveur ne sont pas inclus

---

## Crédits et licence

- **X4 Telemetry Live** — [Adrian_Wir](https://www.nexusmods.com/x4foundations/mods/2605),
  licence MIT. Le mod, son serveur et ses cockpits sont son travail.
- **SirNukes Mod Support APIs** — SirNuke. Requis par le mod, non modifié.
- **Civ-et-Web / WebView2** — Microsoft, pour le moteur de rendu embarqué.
- **X4: Foundations** © EGOSOFT. Ce projet n'est affilié ni à EGOSOFT ni à Corsair.

---

*Projet né d'un besoin : jouer à X4 sur un écran secondaire au format 32:9, sans
que le cockpit ne vole le focus du pilotage.*
