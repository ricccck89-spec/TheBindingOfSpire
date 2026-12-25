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

**The Binding of Isaac comes to Slay the Spire 2! アイザックの象徴的なアイテム、トリンケット、消費アイテム、ボス、システムを完全移植。**

🌐 [简体中文](../../README.md) | [English](README.en.md) | [繁體中文](README.zh-TW.md) | **日本語** | [한국어](README.ko.md) | [Русский](README.ru.md) | [Français](README.fr.md) | [Deutsch](README.de.md) | [Español](README.es.md) | [Português](README.pt-BR.md)

[![Version](https://img.shields.io/badge/Version-v1.0.0-e63946?style=flat-square)](#overview)
[![Game](https://img.shields.io/badge/Game-Slay%20the%20Spire%202-1d3557?style=flat-square)](#overview)
[![Relics](https://img.shields.io/badge/Relics-385-f4a261?style=flat-square)](#relics)
[![Bosses](https://img.shields.io/badge/Bosses-5%20(Act%201%E2%80%933)-6d597a?style=flat-square)](#boss-and-events)
[![Trinkets](https://img.shields.io/badge/Trinkets-14-2a9d8f?style=flat-square)](#trinkets)
[![Consumables](https://img.shields.io/badge/Consumables-125-457b9d?style=flat-square)](#consumables)

[概要](#overview) • [ギャラリー](#visual-gallery) • [レリック (385)](#relics) • [トリンケット (14)](#trinkets) • [消費アイテム (125)](#consumables) • [ボス＆イベント](#boss-and-events) • [ビルド＆導入](#build-and-install)

</div>

---

<a id="overview"></a>
## 概要

**Binding of the Spire** は『The Binding of Isaac: Repentance』のアイテム、メカニクス、外観、部屋、ボスを『Slay the Spire 2』に移植した大型 Mod です：

| モジュール | 規模 | 特徴 |
| :--- | :---: | :--- |
| **レリック** | **385 種** | クラシック、悪魔プール (40)、天使プール (31)、プラネタリウム (11)、爆弾シナジー (24)、ファミリア (~100) |
| **原版ボス (Act 1–3)** | **5 体** | **Act 1**：Baby Plum、Bumbino ｜ **Act 2**：Siren、Heretic ｜ **Act 3**：Dogma (2 段階) |
| **燃焼＆古代カード** | **燃焼 + Shader** | `BurnPower` 燃焼ダメージ予測バー、8 枚の象徴カードに `598×842` 高解像度アート＆動的 Shader |
| **ネイティブ資産** | **250+ 点** | 原版 `.wav` 効果音、Giantbook、ANM2 エフェクト、ファミリア/ボス スプライト |
| **変身セット＆ファミリア** | **4 種 + 9 枠** | Guppy、Bookworm、Seraphim、Leviathan 変身セット、9 つの非重複ファミリア枠 |
| **独立トリンケット** | **14 種** | ポーション欄右の専用枠、部屋別ドロップ率、その場交換、黄金トリンケット、マルチ同期 |
| **消費アイテム** | **125 種** | タロット正逆 44 枚 + ルーン 11 + ソウルストーン 17 + 特殊 3 + トランプ/特殊カード 22 + ピル外観 28 / 効果 50 |
| **原版部屋＆HUD** | **悪魔/天使/星象/特殊** | 確率 HUD 付き悪魔/天使部屋、11 惑星プラネタリウム、`Darv`、`Neow`、レッドルーム、物乞い |

> 📋 **全レリック対照表**：[ISAAC_ITEMS_PROGRESS.md](../../ISAAC_ITEMS_PROGRESS.md) ｜ 🧪 **125 種消費アイテム図鑑**：[ISAAC_CONSUMABLES_PROGRESS.md](../../ISAAC_CONSUMABLES_PROGRESS.md)

---

<a id="visual-gallery"></a>
## ギャラリー

<table>
  <tr>
    <td align="center" width="50%"><img src="../../assets/images/ui/devil_room.png" alt="悪魔部屋" width="100%" /><br/><b>悪魔部屋（Devil Room）</b></td>
    <td align="center" width="50%"><img src="../../assets/images/ui/angel_room.png" alt="天使部屋" width="100%" /><br/><b>天使部屋（Angel Room）</b></td>
  </tr>
  <tr>
    <td align="center" width="50%"><img src="../../assets/images/backgrounds/dogma_home_bg.png" alt="ドグマ第1段階" width="100%" /><br/><b>Act 3 ドグマ · 第1段階</b></td>
    <td align="center" width="50%"><img src="../../assets/images/backgrounds/dogma_phase2_bg.png" alt="ドグマ第2段階" width="100%" /><br/><b>Act 3 ドグマ · 第2段階</b></td>
  </tr>
</table>

---

<a id="relics"></a>
## レリック (385 種)

全 **385 種**のレリックに原版アイコン、`.anm2` VFX、`.wav` SFX を収録。詳細は **[RelicPresentationCatalog.md](../../RelicPresentationCatalog.md)** と **[ISAAC_ITEMS_PROGRESS.md](../../ISAAC_ITEMS_PROGRESS.md)** を参照。

---

<a id="trinkets"></a>
## 独立トリンケットシステム (14 種)

通常戦 **5%** / エリート **10%** / ボス **20%** / 宝箱 **20%** でドロップ。その場交換、黄金トリンケット、`Gulp!` 永久吸収に対応。

---

<a id="consumables"></a>
## 消費アイテムシステム (125 種)

`SharedPotionPool` の **25%** を占める 125 種の消費アイテムを収録。詳細は **[ISAAC_CONSUMABLES_PROGRESS.md](../../ISAAC_CONSUMABLES_PROGRESS.md)** を参照。

---

<a id="boss-and-events"></a>
## ボス (5 体) & イベント

| ボス | Act | HP (通常 / 高難易度) | 特徴 |
| :--- | :---: | :---: | :--- |
| **Baby Plum** (`baby_plum_boss`) | Act 1 | — | 原版 `.anm2` アニメ＆弾幕 |
| **Bumbino** (`bumbino_boss`) | Act 1 | `258` / `285` | ゴールド強奪で筋力強化、12G で返金＆レリックドロップして退場 |
| **Siren** (`siren_boss`) | Act 2 | — | 召喚と歌のギミック |
| **Heretic** (`heretic_boss`) | Act 2 | `420` / `460` | 信者 3 体による無敵盾、紫炎連撃＆連鎖ブリムストーン |
| **Dogma** (`dogma_boss`) | Act 3 | `260`→`380` / `290`→`420` | 2 段階ボス、移行時に `DogmaRelic` を付与 |

---

<a id="build-and-install"></a>
## ビルド＆導入

- **前提 Mod**：**なし**（Godot 4 `IsaacAnm2Loader` 内蔵）
- **必要環境**：`.NET 9 SDK`、Python 3（または PowerShell）、*Slay the Spire 2* 本体
- **ビルド＆ `mods/BindingOfTheSpire/` へ配置**：
  ```powershell
  .\deploy.ps1
  ```
- **PCK 単体生成**：
  ```powershell
  powershell -ExecutionPolicy Bypass -File tools\build_pck.ps1 -Output bin\Release\BindingOfTheSpire.pck
  ```
- **デバッグコマンド**：`fight bumbino_boss`、`fight heretic_boss`、`fight dogma_boss`、`fight baby_plum_boss`、`fight siren_boss`、`trinket ...`、`consumable ...`、`pill ...`。
