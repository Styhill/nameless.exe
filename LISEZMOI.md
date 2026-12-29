# Nameless — la nuit où l'on se souvient

Jeu d'énigmes à la première personne. Double-cliquez sur `Nameless.exe`.
Windows 10 ou 11 (64 bits), rien à installer.

## Commandes

| Action | Touche |
|---|---|
| Se déplacer | ZQSD, WASD ou flèches |
| Courir | Maj |
| Regarder | souris |
| Agir / parler | E ou clic |
| Carnet de souvenirs | Tab |
| Prendre un polaroïd (sauvegarder) | P ou F5 |
| Indice | H |
| Objet en main : tourner / retourner / ranger | glisser la souris / Espace / E |
| Pause | Échap |
| Plein écran | F11 |

## Voix

Les 328 répliques sont enregistrées dans le jeu (voix de synthèse Google Gemini), sans connexion nécessaire.
Le prénom choisi s'affiche mais n'est pas prononcé. Le volume se règle dans Options.

## Durée

Neuf chapitres, 18 souvenirs.

## Sauvegarde

Chaque sauvegarde est un **polaroïd** de votre héros, plus net à mesure qu'il se souvient, épinglé sur le mur des souvenirs
(6 emplacements). Le jeu sauvegarde aussi tout seul à chaque lieu et à chaque souvenir :
c'est le bouton « Continuer ».

Les fichiers sont dans le dossier `souvenirs`, à côté du jeu (avec votre carte postale à la fin).
Pour repartir de zéro, supprimez ce dossier.

## Modifier le jeu

Le code est dans `src`. Les textes, personnages et énigmes sont dans `src/Levels.cs`.
Lancez `build.bat` pour recompiler (le compilateur est déjà dans Windows).

`Nameless.exe --test dossier` rejoue toute l'aventure automatiquement et enregistre des captures.
