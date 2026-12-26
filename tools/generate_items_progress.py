"""Generate ISAAC_ITEMS_PROGRESS.md directly from source code, localization, and Collectible IDs."""

from __future__ import annotations

import json
import pathlib
import re

ROOT = pathlib.Path(__file__).resolve().parent.parent
RELICS_DIR = ROOT / "src" / "Relics"
ISAAC_CS = ROOT / "src" / "Core" / "IsaacPlugin.cs"
POOL_HELPER_CS = ROOT / "src" / "Utils" / "DevilAngelPoolHelper.cs"
PLANETARIUM_CS = ROOT / "src" / "Events" / "IsaacPlanetarium.cs"
ZHS_RELICS = ROOT / "assets" / "localization" / "zhs" / "relics.json"
ENG_RELICS = ROOT / "assets" / "localization" / "eng" / "relics.json"
OUT_MD = ROOT / "ISAAC_ITEMS_PROGRESS.md"

COLLECTIBLE_IDS: dict[str, int] = {
    "SadOnion": 1,
    "TheInnerEye": 2,
    "SpoonBender": 3,
    "CricketsHead": 4,
    "NumberOne": 6,
    "BloodOfTheMartyr": 7,
    "BrotherBobby": 8,
    "HaloOfFlies": 10,
    "OneUp": 11,
    "MagicMushroom": 12,
    "RawLiver": 16,
    "SkeletonKey": 17,
    "ADollar": 18,
    "Boom": 19,
    "TheCompass": 21,
    "Lunch": 22,
    "Dinner": 23,
    "Dessert": 24,
    "Breakfast": 25,
    "RottenMeat": 26,
    "WireCoatHanger": 32,
    "TheBible": 33,
    "BookOfBelial": 34,
    "Necronomicon": 35,
    "MrBoom": 37,
    "TammysHead": 38,
    "Kamikaze": 40,
    "BobsRottenHead": 42,
    "Teleport": 44,
    "YumHeart": 45,
    "DoctorsRemote": 47,
    "Steven": 50,
    "Pentagram": 51,
    "DrFetus": 52,
    "TreasureMap": 54,
    "DistantAdmiration": 57,
    "BookOfShadows": 58,
    "CharmOfTheVampire": 62,
    "TheBattery": 63,
    "SteamSale": 64,
    "AnarchistCookbook": 65,
    "SisterMaggy": 67,
    "Technology": 68,
    "ChocolateMilk": 69,
    "GrowthHormones": 70,
    "Rosary": 72,
    "CubeOfMeat": 73,
    "AQuarter": 74,
    "Phd": 75,
    "BookOfRevelations": 78,
    "TheMark": 79,
    "ThePact": 80,
    "DeadCat": 81,
    "LordOfThePit": 82,
    "DeckOfCards": 85,
    "LittleChubby": 88,
    "SpidersBite": 89,
    "SmallRock": 90,
    "SackOfPennies": 94,
    "RoboBaby": 95,
    "LittleChad": 96,
    "TheRelic": 98,
    "LittleGish": 99,
    "LittleSteven": 100,
    "Halo": 101,
    "CommonCold": 103,
    "Parasite": 104,
    "D6": 105,
    "MrMega": 106,
    "TheWafer": 108,
    "MoneyIsPower": 109,
    "TheBean": 111,
    "GuardianAngel": 112,
    "DemonBaby": 113,
    "MomsKnife": 114,
    "NineVolt": 116,
    "BrimstoneRelic": 118,
    "OddMushroomThin": 120,
    "OddMushroomLarge": 121,
    "WhoreOfBabylon": 122,
    "BobbyBomb": 125,
    "RazorBlade": 126,
    "ForeverAlone": 128,
    "BucketOfLard": 129,
    "BombBag": 131,
    "LumpOfCoal": 132,
    "GuppysPaw": 133,
    "BloodDonationBag": 135,
    "RemoteDetonator": 137,
    "Stigmata": 138,
    "BobsCurse": 140,
    "BumFriend": 144,
    "GuppysHead": 145,
    "Ipecac": 149,
    "MutantSpider": 153,
    "ChemicalPeel": 154,
    "ThePeeper": 155,
    "Habit": 156,
    "SpiritOfTheNight": 159,
    "CelticCross": 162,
    "GhostBaby": 163,
    "D20": 166,
    "HarlequinBaby": 167,
    "EpicFetus": 168,
    "Polyphemus": 169,
    "DaddyLonglegs": 170,
    "SacrificialDagger": 172,
    "Mitre": 173,
    "RainbowBaby": 174,
    "DadsKey": 175,
    "HolyWater": 178,
    "SacredHeart": 182,
    "ToothPicks": 183,
    "HolyGrail": 184,
    "DeadDove": 185,
    "GuppysHairball": 187,
    "Abel": 188,
    "Pyro": 190,
    "Meat": 193,
    "Magic8Ball": 194,
    "Squeezy": 196,
    "JesusJuice": 197,
    "MidasTouch": 202,
    "HumblingBundle": 203,
    "FannyPack": 204,
    "SharpPlug": 205,
    "Guillotine": 206,
    "BallOfBandages": 207,
    "ChampionBelt": 208,
    "ButtBombs": 209,
    "GnawedLeaf": 210,
    "GuppysCollar": 212,
    "GoatHead": 215,
    "CeremonialRobes": 216,
    "Placenta": 218,
    "OldBandage": 219,
    "SadBombs": 220,
    "Pyromaniac": 223,
    "CricketsBody": 224,
    "PiggyBank": 227,
    "Abaddon": 230,
    "BallOfTar": 231,
    "StopWatch": 232,
    "DeathsTouch": 237,
    "ContractFromBelow": 241,
    "Infamy": 242,
    "TrinityShield": 243,
    "TwentyTwenty": 245,
    "BlueMap": 246,
    "TheresOptions": 249,
    "BogoBombs": 250,
    "StarterDeck": 251,
    "LittleBaggy": 252,
    "BloodClot": 254,
    "Screw": 255,
    "HotBombs": 256,
    "FireMind": 257,
    "DarkMatter": 259,
    "BlackCandle": 260,
    "SmartFly": 264,
    "DryBaby": 265,
    "JuicySack": 266,
    "RoboBaby20": 267,
    "RottenBaby": 268,
    "HeadlessBaby": 269,
    "Leech": 270,
    "MysterySack": 271,
    "BBF": 272,
    "BobsBrain": 273,
    "BestBud": 274,
    "LilBrimstone": 275,
    "IsaacsHeart": 276,
    "LilHaunt": 277,
    "DarkBum": 278,
    "BigFan": 279,
    "SissyLonglegs": 280,
    "PunchingBag": 281,
    "D100": 283,
    "D4": 284,
    "BlankCard": 286,
    "SatanicBible": 292,
    "MagicFingers": 295,
    "UnicornStump": 298,
    "Taurus": 299,
    "Aries": 300,
    "Cancer": 301,
    "Leo": 302,
    "Virgo": 303,
    "Libra": 304,
    "Scorpio": 305,
    "Sagittarius": 306,
    "Capricorn": 307,
    "Aquarius": 308,
    "Pisces": 309,
    "MaggyBow": 312,
    "HolyMantle": 313,
    "Gemini": 318,
    "CainsOtherEye": 319,
    "BlueBabysOnlyFriend": 320,
    "SamsonsChains": 321,
    "MongoBaby": 322,
    "BreathOfLife": 326,
    "Godhead": 331,
    "TornPhoto": 341,
    "BlueCap": 342,
    "LatchKey": 343,
    "MatchBook": 344,
    "Synthoil": 345,
    "Snack": 346,
    "Diplopia": 347,
    "WoodenNickel": 349,
    "ToxicShock": 350,
    "BomberBoy": 353,
    "CarBattery": 356,
    "Incubus": 360,
    "FatesReward": 361,
    "LilChest": 362,
    "SwornProtector": 363,
    "FriendZone": 364,
    "LostFly": 365,
    "ScatterBombs": 366,
    "StickyBombs": 367,
    "MrDolly": 370,
    "CurseOfTheTower": 371,
    "ChargedBaby": 372,
    "DeadEye": 373,
    "HostHat": 375,
    "No2": 378,
    "EdensBlessing": 381,
    "LilGurdy": 384,
    "Bumbo": 385,
    "Censer": 387,
    "KeyBum": 388,
    "RuneBag": 389,
    "Seraphim": 390,
    "Zodiac": 392,
    "SerpentsKiss": 393,
    "TechX": 395,
    "MawOfTheVoid": 399,
    "SpearOfDestiny": 400,
    "Chaos": 402,
    "SpiderMod": 403,
    "FartingBaby": 404,
    "GBBug": 405,
    "MoreOptions": 414,
    "CrownOfLight": 415,
    "DeepPockets": 416,
    "Succubus": 417,
    "CircleOfProtection": 423,
    "SackHead": 424,
    "ObsessedFan": 426,
    "PJs": 428,
    "HeadOfTheKeeper": 429,
    "PapaFly": 430,
    "MultidimensionalBaby": 431,
    "GlitterBombs": 432,
    "MyShadow": 433,
    "LilLoki": 435,
    "Milk": 436,
    "Binky": 438,
    "MetalPlate": 449,
    "CompoundFracture": 453,
    "SinusInfection": 459,
    "Parasitoid": 461,
    "Contagion": 466,
    "Finger": 467,
    "Shade": 468,
    "Depression": 469,
    "Hushy": 470,
    "LilMonstro": 471,
    "KingBaby": 472,
    "BigChubby": 473,
    "VoidRelic": 477,
    "MamaMega": 483,
    "CrookedPenny": 485,
    "AcidBaby": 491,
    "YoListen": 492,
    "JacobsLadder": 494,
    "CamoUndies": 497,
    "Eucharist": 499,
    "SackOfSacks": 500,
    "GreedsGullet": 501,
    "PokeGo": 505,
    "MomsRazor": 508,
    "BloodshotEye": 509,
    "AngryFly": 511,
    "KeepersGift": 515,
    "FastBombs": 517,
    "BuddyInABox": 518,
    "LilDelirium": 519,
    "TechnologyZero": 524,
    "Leprosy": 525,
    "SevenSeals": 526,
    "AngelicPrism": 528,
    "Haemolacria": 531,
    "Lachryphagy": 532,
    "Trisagion": 533,
    "Blanket": 535,
    "LilSpewer": 537,
    "MysteryEgg": 539,
    "SlippedRib": 542,
    "HallowedGround": 543,
    "PointyRib": 544,
    "JawBone": 548,
    "Mucormycosis": 553,
    "GoldenRazor": 555,
    "Sulfur": 556,
    "RockBottom": 562,
    "NancyBombs": 563,
    "BloodPuppy": 565,
    "PaschalCandle": 567,
    "BloodOath": 569,
    "ImmaculateHeart": 573,
    "TheIntruder": 575,
    "Damocles": 577,
    "SpiritSword": 579,
    "PsyFly": 581,
    "RocketInAJar": 583,
    "AlabasterBox": 585,
    "TheStairway": 586,
    "Sol": 588,
    "Luna": 589,
    "Mercurius": 590,
    "Venus": 591,
    "Terra": 592,
    "Mars": 593,
    "Jupiter": 594,
    "Saturnus": 595,
    "Uranus": 596,
    "Neptunus": 597,
    "Pluto": 598,
    "ActOfContrition": 601,
    "MemberCard": 602,
    "OcularRift": 606,
    "BoiledBaby": 607,
    "FreezerBaby": 608,
    "BirdCage": 610,
    "LostSoul": 612,
    "BloodBombs": 614,
    "LilDumpy": 615,
    "BarOfSoap": 620,
    "RedStew": 621,
    "Genesis": 622,
    "DeathCertificate": 628,
    "BotFly": 629,
    "DogmaRelic": 633,
    "RKey": 636,
    "Eraser": 638,
    "UrnOfSouls": 640,
    "MagicSkin": 642,
    "Revelation": 643,
    "Tinytoma": 645,
    "BrimstoneBombs": 646,
    "FourPointFiveVolt": 647,
    "FruityPlum": 649,
    "PlumFlute": 650,
    "StarOfBethlehem": 651,
    "CubeBaby": 652,
    "FalsePhd": 654,
    "BingeEater": 664,
    "Strawman": 667,
    "CSection": 678,
    "LilAbaddon": 679,
    "LilPortal": 681,
    "WormFriend": 682,
    "SacredOrb": 691,
    "SanguineBond": 692,
    "VanishingTwin": 697,
    "TwistedPair": 698,
    "EchoChamber": 700,
    "Vengeance": 702,
    "Abyss": 706,
    "Suplex": 709,
    "Hemoptysis": 726,
    "GhostBombs": 727,
}


def camel_to_snake(name: str) -> str:
    s1 = re.sub(r"(.)([A-Z][a-z]+)", r"\1_\2", name)
    s2 = re.sub(r"([a-z0-9])([A-Z])", r"\1_\2", s1)
    s2 = s2.replace("C_Section", "c_section").replace("P_Js", "p_js")
    return s2.lower()


def resolve_loc_key(cls_name: str, zhs: dict[str, str]) -> str:
    specials = {
        "CSection": "C_SECTION",
        "PJs": "P_JS",
        "ADollar": "A_DOLLAR",
        "AQuarter": "A_QUARTER",
        "RKey": "R_KEY",
        "D4": "D4",
        "D6": "D6",
        "D20": "D20",
        "D100": "D100",
        "OneUp": "ONE_UP",
        "Magic8Ball": "MAGIC8_BALL",
        "FourPointFiveVolt": "FOUR_POINT_FIVE_VOLT",
        "RoboBaby20": "ROBO_BABY_2",
    }
    if cls_name in specials and f"{specials[cls_name]}.title" in zhs:
        return specials[cls_name]
    cand = camel_to_snake(cls_name).upper()
    if f"{cand}.title" in zhs:
        return cand
    norm = cls_name.lower()
    for k in zhs:
        if k.endswith(".title"):
            stem = k[:-6]
            if stem.replace("_", "").lower() == norm:
                return stem
    return cand


def load_global_consts() -> dict[str, str]:
    consts: dict[str, str] = {}
    for folder in (ROOT / "src" / "Powers", ROOT / "src" / "Pets", ROOT / "src" / "Relics"):
        if not folder.exists():
            continue
        for cs_file in folder.glob("*.cs"):
            txt = cs_file.read_text(encoding="utf-8")
            cls = cs_file.stem
            local: dict[str, str] = {}
            for m in re.finditer(r"(?:const|static\s+readonly)\s+(?:int|decimal|float|double)\s+(\w+)\s*=\s*([0-9.]+)m?[fF]?\s*;", txt):
                local[m.group(1)] = m.group(2)
                consts[f"{cls}.{m.group(1)}"] = m.group(2)
            for m in re.finditer(r"(?:const|static\s+readonly)\s+(?:int|decimal|float|double)\s+(\w+)\s*=\s*(\w+)\s*\+\s*(\w+)\s*;", txt):
                a, b = local.get(m.group(2)), local.get(m.group(3))
                if a and b:
                    val = str(int(float(a) + float(b)))
                    local[m.group(1)] = val
                    consts[f"{cls}.{m.group(1)}"] = val
    return consts


def parse_dynamic_vars(cs_text: str, global_consts: dict[str, str]) -> dict[str, str]:
    consts: dict[str, str] = {}
    for m in re.finditer(r"(?:const|static\s+readonly)\s+(?:int|decimal|float|double)\s+(\w+)\s*=\s*([0-9.]+)m?[fF]?\s*;", cs_text):
        consts[m.group(1)] = m.group(2)
    for m in re.finditer(r"(?:const|static\s+readonly)\s+(?:int|decimal|float|double)\s+(\w+)\s*=\s*(\w+)\s*\+\s*(\w+)\s*;", cs_text):
        a, b = consts.get(m.group(2)), consts.get(m.group(3))
        if a and b:
            consts[m.group(1)] = str(int(float(a) + float(b)))
    for m in re.finditer(r"(?:public|private|protected)\s+(?:override\s+)?(?:int|decimal)\s+(\w+)\s*=>\s*([0-9.]+)m?\s*;", cs_text):
        consts.setdefault(m.group(1), m.group(2))

    def resolve(tok: str) -> str | None:
        t = tok.strip().rstrip("mM")
        if re.fullmatch(r"[0-9]+(?:\.[0-9]+)?", t):
            return t
        if t in consts:
            return consts[t]
        if t in global_consts:
            return global_consts[t]
        return None

    vals: dict[str, str] = {}
    simple_vars = {
        "DamageVar": "Damage",
        "BlockVar": "Block",
        "HealVar": "Heal",
        "GoldVar": "Gold",
        "MaxHpVar": "MaxHp",
        "CardsVar": "Cards",
        "ChargeVar": "Charge",
        "RelicChargeVar": "Charge",
        "HpLossVar": "HpLoss",
        "RepeatVar": "Repeat",
    }
    for ctor, key in simple_vars.items():
        for m in re.finditer(rf"new\s+{ctor}\(\s*([A-Za-z0-9_.]+)", cs_text):
            v = resolve(m.group(1))
            if v is not None:
                vals[key] = v
    for m in re.finditer(r"new\s+EnergyVar\(\s*([A-Za-z0-9_.]+)", cs_text):
        v = resolve(m.group(1))
        if v is not None:
            vals["Energy"] = v
    for m in re.finditer(r"new\s+PowerVar<(\w+)>\(\s*([A-Za-z0-9_.]+)", cs_text):
        v = resolve(m.group(2))
        if v is not None:
            vals[m.group(1)] = v
            if m.group(1) == "StrengthPower":
                vals.setdefault("Strength", v)
            elif m.group(1) == "DexterityPower":
                vals.setdefault("Dexterity", v)
            elif m.group(1) == "PoisonPower":
                vals.setdefault("Poison", v)
            elif m.group(1) == "WeakPower":
                vals.setdefault("Weak", v)
            elif m.group(1) == "VulnerablePower":
                vals.setdefault("Vulnerable", v)
            elif m.group(1) == "BurnPower":
                vals.setdefault("Burn", v)
    for m in re.finditer(r'new\s+(?:IntVar|DecimalVar|DynamicVar|HealVar|DamageVar|BlockVar|GoldVar|MaxHpVar|CardsVar|PowerVar<\w+>)\(\s*"([^"]+)"\s*,\s*([A-Za-z0-9_.]+)', cs_text):
        v = resolve(m.group(2))
        if v is not None:
            vals[m.group(1)] = v
    return vals


def format_desc(raw: str, var_vals: dict[str, str]) -> str:
    s = raw.replace("\r\n", "\n").replace("\n", " ")
    s = re.sub(r"\[/?(?:gold|blue|red|green|purple|b|i|sine|jitter|font_size=[^\]]+|color=[^\]]+)\]", "", s)

    def repl(m: re.Match[str]) -> str:
        inner = m.group(1)
        if inner == "energyPrefix:energyIcons(1)":
            return "1 点能量"
        key = inner.split(":")[0]
        if inner.endswith(":energyIcons()"):
            v = var_vals.get(key, "1")
            return f"{v} 点能量"
        if key in var_vals:
            return var_vals[key]
        return m.group(0)

    s = re.sub(r"\{([^{}]+)\}", repl, s)
    s = re.sub(r"\s+", " ", s).strip()
    return s.replace("|", "\\|")


def find_icon_src(cls_name: str, loc_key: str) -> str:
    stem = loc_key.lower()
    candidates = [
        f"assets/images/relics/{stem}.png",
        f"assets/images/relics/{camel_to_snake(cls_name)}.png",
        f"docs/images/relics/{stem}.webp",
        f"docs/images/relics/{camel_to_snake(cls_name)}.webp",
        f"docs/images/relics/{stem}_activated.webp",
    ]
    for c in candidates:
        if (ROOT / c).exists():
            return c
    return f"assets/images/relics/{stem}.png"


def main() -> int:
    isaac_txt = ISAAC_CS.read_text(encoding="utf-8")
    pool_txt = POOL_HELPER_CS.read_text(encoding="utf-8")
    planet_txt = PLANETARIUM_CS.read_text(encoding="utf-8")
    zhs = json.loads(ZHS_RELICS.read_text(encoding="utf-8"))
    eng = json.loads(ENG_RELICS.read_text(encoding="utf-8"))

    registered = re.findall(r"ModHelper\.AddModelToPool<SharedRelicPool,\s*(\w+)>\(\)", isaac_txt)
    seen = set()
    relic_classes = []
    for r in registered:
        if r not in seen:
            seen.add(r)
            relic_classes.append(r)

    m_devil = re.search(r"public static List<ModelId> BuildDevilPoolSnapshot\(\)(.*?)public static List<ModelId> BuildAngelPoolSnapshot\(\)", isaac_txt, re.S)
    devil_set = set(re.findall(r"ModelDb\.GetId<(\w+)>\(\)", m_devil.group(1))) if m_devil else set()
    m_angel = re.search(r"public static List<ModelId> BuildAngelPoolSnapshot\(\)(.*?)^\t\}", isaac_txt, re.S | re.M)
    angel_set = set(re.findall(r"ModelDb\.GetId<(\w+)>\(\)", m_angel.group(1))) if m_angel else set()

    m_planet = re.search(r"public static List<ModelId> GetAllPlanetariumRelics\(\)(.*?)protected override Task BeforeEventStarted", planet_txt, re.S)
    planet_set = set(re.findall(r"ModelDb\.GetId<(\w+)>\(\)", m_planet.group(1))) if m_planet else set()

    qual_map: dict[str, str] = {}
    for q in ("Q4", "Q3", "Q2", "Q1", "Q0"):
        mq = re.search(rf"{q}Relics\s*=\s*new HashSet<ModelId>\s*\{{(.*?)\}};", pool_txt, re.S)
        if mq:
            for c in re.findall(r"ModelDb\.GetId<(\w+)>\(\)", mq.group(1)):
                qual_map[c] = q

    global_consts = load_global_consts()

    rows = []
    active_count = 0
    passive_count = 0

    for cls_name in relic_classes:
        cs_path = RELICS_DIR / f"{cls_name}.cs"
        cs_text = cs_path.read_text(encoding="utf-8") if cs_path.exists() else ""
        loc_key = resolve_loc_key(cls_name, zhs)
        title_zh = zhs.get(f"{loc_key}.title", cls_name)
        title_en = eng.get(f"{loc_key}.title", cls_name)
        raw_desc = zhs.get(f"{loc_key}.description", "")
        var_vals = parse_dynamic_vars(cs_text, global_consts)
        desc_zh = format_desc(raw_desc, var_vals)

        m_rar = re.search(r"RelicRarity\.(\w+)", cs_text)
        rarity = m_rar.group(1) if m_rar else "Common"

        pool_tags = []
        if cls_name in angel_set:
            q = qual_map.get(cls_name, "Q2")
            pool_tags.append(f"天使房·{q}")
        if cls_name in devil_set:
            q = qual_map.get(cls_name, "Q2")
            pool_tags.append(f"恶魔房·{q}")
        if cls_name in planet_set:
            pool_tags.append("星象房")
        rarity_cell = f"`{rarity}`" + (f"<br/>({' / '.join(pool_tags)})" if pool_tags else "")

        is_chargeable = "IChargeableRelic" in cs_text
        is_clickable = "IClickableRelic" in cs_text
        if is_chargeable or is_clickable:
            active_count += 1
            ch = var_vals.get("Charge")
            type_cell = f"主动<br/>({ch}充能)" if ch and ch != "0" else "主动"
        else:
            passive_count += 1
            type_cell = "被动"

        icon_src = find_icon_src(cls_name, loc_key)
        cid = COLLECTIBLE_IDS.get(cls_name, 999)

        note = ""
        if cls_name == "KeepersGift":
            note = " *（类名为 `KeepersGift`（非 ID 703））*"
        elif cls_name == "BloodDonationBag":
            note = " *（类名为 `BloodDonationBag`）*"

        rows.append({
            "cid": cid,
            "cls": cls_name,
            "title_zh": title_zh,
            "title_en": title_en,
            "rarity_cell": rarity_cell,
            "type_cell": type_cell,
            "icon_src": icon_src,
            "desc": desc_zh + note,
        })

    rows.sort(key=lambda r: (r["cid"], r["cls"]))

    buckets = [
        ("经典前期道具（ID 1 ~ 199）", [r for r in rows if r["cid"] < 200]),
        ("进阶与十二星座体系（ID 200 ~ 399）", [r for r in rows if 200 <= r["cid"] < 400]),
        ("虚空、星象与忏悔核心（ID 400 ~ 599）", [r for r in rows if 400 <= r["cid"] < 600]),
        ("高编号忏悔后期道具（ID 600 ~ 799）", [r for r in rows if r["cid"] >= 600]),
    ]

    lines: list[str] = [
        '<div align="center">',
        "",
        '<img src="docs/images/relics/sacred_heart.webp" width="52" height="52" alt="sacred_heart" />&nbsp;',
        '<img src="docs/images/relics/brimstone_relic.webp" width="52" height="52" alt="brimstone_relic" />&nbsp;',
        '<img src="docs/images/relics/moms_knife.webp" width="52" height="52" alt="moms_knife" />&nbsp;',
        '<img src="assets/images/relics/godhead.png" width="52" height="52" alt="godhead" />&nbsp;',
        '<img src="assets/images/relics/c_section.png" width="52" height="52" alt="c_section" />&nbsp;',
        '<img src="assets/images/relics/twisted_pair.png" width="52" height="52" alt="twisted_pair" />&nbsp;',
        '<img src="assets/images/relics/rock_bottom.png" width="52" height="52" alt="rock_bottom" />&nbsp;',
        '<img src="assets/images/relics/dogma_relic.png" width="52" height="52" alt="dogma_relic" />',
        "",
        "# 以撒道具全移植进度表（全量遗物图文图鉴）",
        "",
        "**《以撒的结合：忏悔》（*The Binding of Isaac: Repentance*）全量遗物与 Collectible ID（`5.100.<ID>`）可视化对照图鉴**",
        "",
        "![Version](https://img.shields.io/badge/Version-v1.0.0-e63946?style=flat-square)",
        f"[![Total Relics](https://img.shields.io/badge/Total%20Relics-{len(rows)}-f4a261?style=flat-square)](#全量统计与命名差异提示)",
        f"[![Devil Pool](https://img.shields.io/badge/Devil%20Pool-{len(devil_set)}-d62828?style=flat-square)](#全量统计与命名差异提示)",
        f"[![Angel Pool](https://img.shields.io/badge/Angel%20Pool-{len(angel_set)}-2a9d8f?style=flat-square)](#全量统计与命名差异提示)",
        f"[![Planetarium](https://img.shields.io/badge/Planetarium-{len(planet_set)}-7209b7?style=flat-square)](#全量统计与命名差异提示)",
        f"[![Active](https://img.shields.io/badge/Active-{active_count}-457b9d?style=flat-square)](#全量统计与命名差异提示)",
        f"[![Passive](https://img.shields.io/badge/Passive-{passive_count}-6d597a?style=flat-square)](#全量统计与命名差异提示)",
        "",
        "[返回主页](README.md) • [消耗品图鉴 (125)](ISAAC_CONSUMABLES_PROGRESS.md) • [ID 1~199](#经典前期道具id-1--199) • [ID 200~399](#进阶与十二星座体系id-200--399) • [ID 400~599](#虚空星象与忏悔核心id-400--599) • [ID 600~799](#高编号忏悔后期道具id-600--799)",
        "",
        "</div>",
        "",
        "---",
        "",
        "## 全量统计与命名差异提示",
        "",
        "| 统计维度 | 数量 | 说明 |",
        "| :--- | :---: | :--- |",
        f"| **已移植遗物总数** | **{len(rows)} 件** | 代码位于 [`src/Relics/`](src/Relics)，全部由 [`tools/generate_items_progress.py`](tools/generate_items_progress.py) 自动读取源码与本地化同步生成 |",
        f"| **主动 / 被动分布** | 主动 **{active_count}** / 被动 **{passive_count}** | 主动遗物支持右键使用与充能系统（含 `Void` 吸收与 `Sharp Plug`/`9 Volt`/`Car Battery` 联动） |",
        f"| **特殊房间池** | 恶魔 **{len(devil_set)}** / 天使 **{len(angel_set)}** / 星象 **{len(planet_set)}** | 独立房间事件池，全面对齐《以撒的结合：忏悔》官方 `Q0–Q4` 品质分级、权重与最大生命比例定价 |",
        "| **特殊攻击卡牌体系** | **硫磺火 / 妈刀 / 剖腹产 / 吐根 / 胎儿博士 / 科技 / 科技X / 圣灵之剑** | 拾取对应遗物向牌组加入专属特殊攻击牌，并预留 [`IsaacWeaponSynergyResolver.cs`](src/Utils/IsaacWeaponSynergyResolver.cs) 武器联动接口 |",
        "",
        "> [!NOTE]",
        "> **命名差异 & 同步说明**：",
        "> - `KeepersGift.cs` 实际对应 **ID 515 — Mystery Gift（店长的礼物盒）**，而非 ID 703（Keeper's Box）。",
        "> - `BloodDonationBag.cs` 实际对应 **ID 135 — IV Bag（献血袋）**。",
        "> - 本表全部效果说明由 [`tools/generate_items_progress.py`](tools/generate_items_progress.py) 直接从当前源码与 `assets/localization/zhs/relics.json` 生成，调整任何遗物数值或文案后重新运行即可同步。",
        "",
    ]

    for heading, items in buckets:
        lines.extend([
            "---",
            "",
            f"## {heading}",
            "",
            f"> 本区间共收录 **{len(items)}** 件遗物（按 Collectible ID 升序排列）。",
            "",
            "| 图标 | ID | 名称（中 / 英） | 稀有度 / 池 | 类型 | 代码 | 尖塔 2 效果说明 |",
            "| :---: | :---: | :--- | :---: | :---: | :--- | :--- |",
        ])
        for r in items:
            lines.append(
                f'| <img src="{r["icon_src"]}" width="48" height="48" alt="{r["title_zh"]}" /> '
                f'| `{r["cid"]}` '
                f'| **{r["title_zh"]}**<br/><sub>`{r["title_en"]}`</sub> '
                f'| {r["rarity_cell"]} '
                f'| {r["type_cell"]} '
                f'| [`{r["cls"]}.cs`](src/Relics/{r["cls"]}.cs) '
                f'| {r["desc"]} |'
            )
        lines.append("")

    lines.extend([
        "---",
        "",
        "## 本地化与相关文档",
        "",
        "- **遗物本地化文件**：[`assets/localization/zhs/relics.json`](assets/localization/zhs/relics.json) / [`assets/localization/eng/relics.json`](assets/localization/eng/relics.json)",
        "- **特殊攻击牌本地化**：[`assets/localization/zhs/cards.json`](assets/localization/zhs/cards.json) / [`assets/localization/eng/cards.json`](assets/localization/eng/cards.json)",
        "- **消耗品全量图文图鉴（125 件）**：[ISAAC_CONSUMABLES_PROGRESS.md](ISAAC_CONSUMABLES_PROGRESS.md)",
        "- **原版音画资产清单**：[RelicPresentationCatalog.md](RelicPresentationCatalog.md)",
        "- **仓库主页**：[README.md](README.md)",
        "",
    ])

    OUT_MD.write_text("\n".join(lines), encoding="utf-8")
    missing_ids = [r["cls"] for r in rows if r["cid"] == 999]
    missing_icons = [r["cls"] for r in rows if not (ROOT / r["icon_src"]).exists()]
    print(f"[generate_items_progress] Wrote {len(rows)} relics (active={active_count}, passive={passive_count}, devil={len(devil_set)}, angel={len(angel_set)}, planet={len(planet_set)})")
    if missing_ids:
        print("WARNING missing Collectible IDs:", missing_ids)
    if missing_icons:
        print("WARNING missing icon files:", missing_icons)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
