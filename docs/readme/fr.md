<p align="center">
  <img src="../banner.jpg" alt="TslGameTrim" width="100%">
</p>

<p align="center">
  <a href="../../README.md">English</a> ·
  <a href="../../README.ru.md">Русский</a> ·
  <a href="uk.md">Українська</a> ·
  <a href="es.md">Español</a> ·
  <a href="pt.md">Português (Brasil)</a> ·
  <a href="de.md">Deutsch</a> ·
  <b>Français</b> ·
  <a href="pl.md">Polski</a> ·
  <a href="tr.md">Türkçe</a> ·
  <a href="ko.md">한국어</a> ·
  <a href="zh.md">简体中文</a> ·
  <a href="ja.md">日本語</a> ·
  <a href="vi.md">Tiếng Việt</a>
</p>

# TslGameTrim: Optimisation de PUBG

Programme gratuit et open source pour Windows 10 et 11. Un processus TslGame superflu reste en mémoire et peut provoquer des saccades même sur un PC puissant. Le programme le fermera pour vous.

<p align="center">
  <img src="fr.png" width="820" alt="TslGameTrim">
</p>

Ce que cela peut apporter:

- **Moins d'input lag.** La souris répond mieux.
- **Moins de saccades.** Le jeu se fige moins, avec moins de chutes de FPS.

Cela dépend de l'ordinateur. Comparez le jeu avec le programme actif puis en pause.

## Installation

**[Télécharger TslGameTrim.exe](https://github.com/Artyom1337/TslGameTrim/releases/latest/download/TslGameTrim.exe)**

Ouvrez le fichier et cliquez sur **Oui** quand Windows demande les droits d'administrateur. Un seul fichier, rien à décompresser.

1. Le navigateur peut dire que le fichier est rarement téléchargé : choisissez **Conserver**.
2. Fenêtre bleue « Windows a protégé votre ordinateur » : cliquez sur **Informations complémentaires**, puis sur **Exécuter quand même**. Elle apparaît parce que le programme n'a pas de signature numérique payante.
3. Droits d'administrateur : cliquez sur **Oui**.
4. Dans le programme, cliquez sur **Terminé** et jouez.

Vous pouvez fermer cette fenêtre. Le programme démarre seul avec le jeu et se ferme quand il a terminé.

## Comment ça marche

1. **Trouve le jeu.** C'est le plus gros processus TslGame.exe. Le programme ne le ferme jamais de lui-même.
2. **Reconnaît le processus superflu.** Il est petit, sans fenêtre, lancé depuis le même fichier, et sa taille ne change pas.
3. **Attend la fin de la pause et le ferme.** Le programme demande à Windows de terminer le processus, comme le fait le Gestionnaire des tâches.
4. **Vérifie que le jeu tourne toujours.** Si le jeu se ferme en moins d'une minute, la prochaine pause sera plus longue.

## Questions et réponses

**Que faire si le jeu plante ou ne démarre pas ?**<br>
Ouvrez les paramètres et choisissez le mode « Prudent » : le programme attendra 2 minutes que le jeu se charge. Toujours rien ? Appuyez sur « Mettre en pause » et lancez le jeu : si l'erreur persiste, elle ne vient pas du programme.

**Puis-je être banni pour cela ?**<br>
Nous ne connaissons aucun bannissement lié à la fermeture de ce processus. Mais c'est le développeur du jeu qui décide, il n'y a donc aucune garantie.

**Le jeu voit-il qui a fermé le processus ?**<br>
C'est Windows qui termine le processus, comme depuis le Gestionnaire des tâches. Mais l'anti-triche peut voir quels programmes tournent et ce qu'ils font, y compris TslGameTrim. Le programme ne se cache pas et ne touche ni à la mémoire ni aux fichiers du jeu.

## Soutenir le projet

<a href="https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1?currency=EUR"><img src="../cat.gif" width="90" alt="Nourrir mon chat"></a>

[Nourrir mon chat](https://app.lava.top/products/9632184a-2d1f-4216-9f99-16419bec3c95/51a44e8b-2345-4471-9d82-011fc63f6ef1?currency=EUR)

---

Les paramètres, la compilation et les autres détails sont [en anglais](../../README.md). Une erreur de traduction ? [Écrivez-nous](https://github.com/Artyom1337/TslGameTrim/issues).

Ce programme n'est pas officiel. Il n'est ni affilié à KRAFTON ou PUBG Studios, ni approuvé par eux. PUBG: BATTLEGROUNDS est une marque de KRAFTON, Inc. Licence du programme : MIT.
