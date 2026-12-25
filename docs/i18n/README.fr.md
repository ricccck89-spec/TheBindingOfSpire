<div align="center">

<img src="../../assets/embedded/hud_devil_chance.png" width="48" alt="Devil" />&nbsp;
<img src="../../assets/images/map/bumbino_boss_icon.png" width="52" alt="Bumbino" />&nbsp;
<img src="../../assets/images/map/heretic_boss_icon.png" width="52" alt="Heretic" />&nbsp;
<img src="../../assets/images/relics/rock_bottom.png" width="52" alt="Rock Bottom" />&nbsp;
<img src="../../assets/embedded/dogma_icon.png" width="56" alt="Dogma" />&nbsp;
<img src="../../assets/images/map/baby_plum_boss_icon.png" width="48" alt="Baby Plum" />&nbsp;
<img src="../../assets/images/map/siren_boss_icon.png" width="48" alt="Siren" />&nbsp;
<img src="../../assets/embedded/hud_angel_chance.png" width="48" alt="Angel" />

# Binding of the Spire

**The Binding of Isaac débarque dans Slay the Spire 2 ! Un mod complet réunissant reliques, bibelots, consommables, boss et mécaniques d'Isaac.**

🌐 [简体中文](../../README.md) | [English](README.en.md) | [繁體中文](README.zh-TW.md) | [日本語](README.ja.md) | [한국어](README.ko.md) | [Русский](README.ru.md) | **Français** | [Deutsch](README.de.md) | [Español](README.es.md) | [Português](README.pt-BR.md)

[![Version](https://img.shields.io/badge/Version-v1.0.0-e63946?style=flat-square)](#overview)
[![Game](https://img.shields.io/badge/Game-Slay%20the%20Spire%202-1d3557?style=flat-square)](#overview)
[![Relics](https://img.shields.io/badge/Relics-385-f4a261?style=flat-square)](#relics)
[![Bosses](https://img.shields.io/badge/Bosses-5%20(Act%201%E2%80%933)-6d597a?style=flat-square)](#boss-and-events)
[![Trinkets](https://img.shields.io/badge/Trinkets-14-2a9d8f?style=flat-square)](#trinkets)
[![Consumables](https://img.shields.io/badge/Consumables-125-457b9d?style=flat-square)](#consumables)

[Aperçu](#overview) • [Galerie](#visual-gallery) • [Reliques (385)](#relics) • [Bibelots (14)](#trinkets) • [Consommables (125)](#consumables) • [Boss & Événements](#boss-and-events) • [Build & Installation](#build-and-install)

</div>

---

<a id="overview"></a>
## Aperçu du Mod

**Binding of the Spire** porte *The Binding of Isaac: Repentance* dans *Slay the Spire 2* :

| Module | Échelle | Points clés |
| :--- | :---: | :--- |
| **Reliques d'Isaac** | **385** | Classiques, Diable (40), Ange (31), Planétarium (11), bombes (24), familiers (~100) |
| **Boss (Actes 1–3)** | **5** | **Acte 1** : Baby Plum, Bumbino ｜ **Acte 2** : Siren, Heretic ｜ **Acte 3** : Dogma (2 phases) |
| **Brûlure & Cartes Anciennes** | **Burn + Shader** | `BurnPower` avec aperçu sur la barre de PV ; 8 cartes `598×842` avec shaders dynamiques |
| **Ressources natives** | **250+** | Audio `.wav`, Giantbook, VFX ANM2, sprites de familiers et boss |
| **Transformations & Familiers** | **4 + 9 emplacements** | Guppy, Bookworm, Seraphim, Leviathan et 9 emplacements de familiers |
| **Système de bibelots** | **14** | Emplacement dédié, échange sur place, bibelots dorés, synchronisation multijoueur |
| **Consommables** | **125** | 44 Tarots + 11 Runes + 17 Pierres d'âme + 3 Spéciaux + 22 Cartes + 28 apparences / 50 effets de pilules |
| **Salles & HUD** | **Diable/Ange/Planétarium** | HUD de probabilité, Planétarium (11 planètes), `Darv`, `Neow`, Salle rouge, Mendiant |

> 📋 **Catalogue des reliques** : [ISAAC_ITEMS_PROGRESS.md](../../ISAAC_ITEMS_PROGRESS.md) ｜ 🧪 **Catalogue des 125 consommables** : [ISAAC_CONSUMABLES_PROGRESS.md](../../ISAAC_CONSUMABLES_PROGRESS.md)

---

<a id="visual-gallery"></a>
## Galerie visuelle

<table>
  <tr>
    <td align="center" width="50%"><img src="../../assets/images/ui/devil_room.png" alt="Salle du Diable" width="100%" /><br/><b>Salle du Diable</b></td>
    <td align="center" width="50%"><img src="../../assets/images/ui/angel_room.png" alt="Salle de l'Ange" width="100%" /><br/><b>Salle de l'Ange</b></td>
  </tr>
  <tr>
    <td align="center" width="50%"><img src="../../assets/images/backgrounds/dogma_home_bg.png" alt="Dogma Phase 1" width="100%" /><br/><b>Acte 3 Dogma · Phase 1</b></td>
    <td align="center" width="50%"><img src="../../assets/images/backgrounds/dogma_phase2_bg.png" alt="Dogma Phase 2" width="100%" /><br/><b>Acte 3 Dogma · Phase 2</b></td>
  </tr>
</table>

---

<a id="relics"></a>
## Reliques (385)

Toutes les **385** reliques disposent d'icônes originales, de VFX `.anm2` et de SFX `.wav` (voir **[RelicPresentationCatalog.md](../../RelicPresentationCatalog.md)** et **[ISAAC_ITEMS_PROGRESS.md](../../ISAAC_ITEMS_PROGRESS.md)**).

---

<a id="trinkets"></a>
## Bibelots (14)

Taux d'apparition : Combat normal **5%** / Élite **10%** / Boss **20%** / Coffre **20%**. Échange sur place, versions dorées et absorption via `Gulp!`.

---

<a id="consumables"></a>
## Consommables (125)

Représentent **25%** du pool de potions (`SharedPotionPool`). Voir **[ISAAC_CONSUMABLES_PROGRESS.md](../../ISAAC_CONSUMABLES_PROGRESS.md)**.

---

<a id="boss-and-events"></a>
## Boss (5) & Événements

| Boss | Acte | PV (Normal / Haut) | Particularités |
| :--- | :---: | :---: | :--- |
| **Baby Plum** (`baby_plum_boss`) | Acte 1 | — | Animations `.anm2` et attaques fidèles |
| **Bumbino** (`bumbino_boss`) | Acte 1 | `258` / `285` | Vole de l'or pour gagner en Force ; à 12 or, rembourse, donne une relique et part |
| **Siren** (`siren_boss`) | Acte 2 | — | Invocations et attaques musicales |
| **Heretic** (`heretic_boss`) | Acte 2 | `420` / `460` | 3 cultistes protecteurs, boules de feu violettes et Soufre en chaîne |
| **Dogma** (`dogma_boss`) | Acte 3 | `260`→`380` / `290`→`420` | Boss en 2 phases offrant `DogmaRelic` |

---

<a id="build-and-install"></a>
## Build & Installation

- **Dépendances** : **Aucune** (chargeur Godot 4 `IsaacAnm2Loader` intégré).
- **Prérequis** : `.NET 9 SDK`, Python 3 (ou PowerShell) et *Slay the Spire 2*.
- **Compiler & déployer dans `mods/BindingOfTheSpire/`** :
  ```powershell
  .\deploy.ps1
  ```
- **Générer le PCK** :
  ```powershell
  powershell -ExecutionPolicy Bypass -File tools\build_pck.ps1 -Output bin\Release\BindingOfTheSpire.pck
  ```
- **Commandes de débogage** : `fight bumbino_boss`, `fight heretic_boss`, `fight dogma_boss`, `fight baby_plum_boss`, `fight siren_boss`, `trinket ...`, `consumable ...`, `pill ...`.
