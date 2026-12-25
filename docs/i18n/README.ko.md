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

**The Binding of Isaac comes to Slay the Spire 2! 아이작의 상징적인 유물, 장신구, 소모품, 보스, 시스템을 슬레이 더 스파이어 2에 이식한 대형 모드입니다.**

🌐 [简体中文](../../README.md) | [English](README.en.md) | [繁體中文](README.zh-TW.md) | [日本語](README.ja.md) | **한국어** | [Русский](README.ru.md) | [Français](README.fr.md) | [Deutsch](README.de.md) | [Español](README.es.md) | [Português](README.pt-BR.md)

[![Version](https://img.shields.io/badge/Version-v1.0.0-e63946?style=flat-square)](#overview)
[![Game](https://img.shields.io/badge/Game-Slay%20the%20Spire%202-1d3557?style=flat-square)](#overview)
[![Relics](https://img.shields.io/badge/Relics-385-f4a261?style=flat-square)](#relics)
[![Bosses](https://img.shields.io/badge/Bosses-5%20(Act%201%E2%80%933)-6d597a?style=flat-square)](#boss-and-events)
[![Trinkets](https://img.shields.io/badge/Trinkets-14-2a9d8f?style=flat-square)](#trinkets)
[![Consumables](https://img.shields.io/badge/Consumables-125-457b9d?style=flat-square)](#consumables)

[개요](#overview) • [갤러리](#visual-gallery) • [유물 (385)](#relics) • [장신구 (14)](#trinkets) • [소모품 (125)](#consumables) • [보스 & 이벤트](#boss-and-events) • [빌드 & 설치](#build-and-install)

</div>

---

<a id="overview"></a>
## 개요

**Binding of the Spire**는 *The Binding of Isaac: Repentance*의 유물, 시스템, 외형, 방, 보스를 *Slay the Spire 2*에 구현한 모드입니다:

| 모듈 | 규모 | 주요 특징 |
| :--- | :---: | :--- |
| **아이작 유물** | **385종** | 클래식, 악마 풀(40), 천사 풀(31), 별자리(11), 폭탄 시너지(24), 패밀리어(~100) |
| **보스 (Act 1–3)** | **5종** | **Act 1**: Baby Plum, Bumbino ｜ **Act 2**: Siren, Heretic ｜ **Act 3**: Dogma (2페이즈) |
| **연소 & 고대 카드** | **연소 + Shader** | `BurnPower` 피해 미리보기, 대표 카드 8종 `598×842` 아트워크 & 동적 Shader |
| **네이티브 에셋** | **250+종** | 원작 `.wav` 사운드, Giantbook, ANM2 이펙트, 패밀리어/보스 스프라이트 |
| **변신 세트 & 패밀리어** | **4세트 + 9슬롯** | Guppy, Bookworm, Seraphim, Leviathan 세트, 9개의 패밀리어 슬롯 |
| **독립 장신구 시스템** | **14종** | 상단 물약 칸 오른쪽 전용 슬롯, 제자리 교체, 황금 장신구, 멀티 동기화 |
| **소모품 시스템** | **125종** | 타로 정/역 44 + 룬 11 + 영혼석 17 + 특수 3 + 트럼프/특수 카드 22 + 알약 28종 / 효과 50종 |
| **원작 방 & HUD** | **악마/천사/성좌/특수** | 확률 HUD 악마/천사 방, 11개 행성 천문관, `Darv`, `Neow`, 레드룸, 거지 이벤트 |

> 📋 **전체 유물 대조표**: [ISAAC_ITEMS_PROGRESS.md](../../ISAAC_ITEMS_PROGRESS.md) ｜ 🧪 **125종 소모품 도감**: [ISAAC_CONSUMABLES_PROGRESS.md](../../ISAAC_CONSUMABLES_PROGRESS.md)

---

<a id="visual-gallery"></a>
## 갤러리

<table>
  <tr>
    <td align="center" width="50%"><img src="../../assets/images/ui/devil_room.png" alt="악마 방" width="100%" /><br/><b>악마 방 (Devil Room)</b></td>
    <td align="center" width="50%"><img src="../../assets/images/ui/angel_room.png" alt="천사 방" width="100%" /><br/><b>천사 방 (Angel Room)</b></td>
  </tr>
  <tr>
    <td align="center" width="50%"><img src="../../assets/images/backgrounds/dogma_home_bg.png" alt="도그마 1페이즈" width="100%" /><br/><b>Act 3 도그마 · 1페이즈</b></td>
    <td align="center" width="50%"><img src="../../assets/images/backgrounds/dogma_phase2_bg.png" alt="도그마 2페이즈" width="100%" /><br/><b>Act 3 도그마 · 2페이즈</b></td>
  </tr>
</table>

---

<a id="relics"></a>
## 유물 (385종)

모든 **385종**의 유물에 원작 아이콘, `.anm2` VFX, `.wav` SFX가 포함되어 있습니다. 자세한 내용은 **[RelicPresentationCatalog.md](../../RelicPresentationCatalog.md)** 및 **[ISAAC_ITEMS_PROGRESS.md](../../ISAAC_ITEMS_PROGRESS.md)**를 참고하세요.

---

<a id="trinkets"></a>
## 독립 장신구 시스템 (14종)

일반 **5%** / 엘리트 **10%** / 보스 **20%** / 보물방 **20%** 확률로 드롭되며, 제자리 교체, 황금 장신구 2배 효과, `Gulp!` 영구 흡수를 지원합니다.

---

<a id="consumables"></a>
## 소모품 시스템 (125종)

`SharedPotionPool`의 **25%**를 차지하는 125종의 아이작 소모품을 제공합니다. 자세한 내용은 **[ISAAC_CONSUMABLES_PROGRESS.md](../../ISAAC_CONSUMABLES_PROGRESS.md)**를 참고하세요.

---

<a id="boss-and-events"></a>
## 보스 (5종) & 이벤트

| 보스 | Act | HP (일반 / 고난이도) | 특징 |
| :--- | :---: | :---: | :--- |
| **Baby Plum** (`baby_plum_boss`) | Act 1 | — | 원작 `.anm2` 애니메이션 및 탄막 |
| **Bumbino** (`bumbino_boss`) | Act 1 | `258` / `285` | 골드 강탈로 힘 강화, 12G 도달 시 환급 및 유물 드롭 후 퇴장 |
| **Siren** (`siren_boss`) | Act 2 | — | 소환 및 노래 기믹 |
| **Heretic** (`heretic_boss`) | Act 2 | `420` / `460` | 광신도 3인 무적 방패, 보라색 화염구 및 연쇄 유황불 |
| **Dogma** (`dogma_boss`) | Act 3 | `260`→`380` / `290`→`420` | 2페이즈 보스, 전환 시 `DogmaRelic` 지급 |

---

<a id="build-and-install"></a>
## 빌드 & 설치

- **선행 모드**: **없음** (Godot 4 `IsaacAnm2Loader` 내장)
- **요구 환경**: `.NET 9 SDK`, Python 3 (또는 PowerShell), *Slay the Spire 2* 설치 폴더
- **빌드 & `mods/BindingOfTheSpire/` 배포**:
  ```powershell
  .\deploy.ps1
  ```
- **PCK 단독 패키징**:
  ```powershell
  powershell -ExecutionPolicy Bypass -File tools\build_pck.ps1 -Output bin\Release\BindingOfTheSpire.pck
  ```
- **디버그 명령어**: `fight bumbino_boss`, `fight heretic_boss`, `fight dogma_boss`, `fight baby_plum_boss`, `fight siren_boss`, `trinket ...`, `consumable ...`, `pill ...`.
