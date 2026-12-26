using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading.Tasks;
using Godot;
using Godot.Bridge;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Platform.Steam;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Managers;
using MegaCrit.Sts2.Core.Saves.Runs;
using Steamworks;
using BindingOfTheSpire.Actions;
using BindingOfTheSpire.Cards;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Consumables.Pills;
using BindingOfTheSpire.Entities.Cards;
using BindingOfTheSpire.Multiplayer;
using BindingOfTheSpire.Patches;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.Suits;
using BindingOfTheSpire.Trinkets;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire;

[ModInitializer("Initialize")]
public class IsaacPlugin
{
	private const string RunSaveFileName = "sts2_isaac_current_run.save";
	private const string MetadataSaveFileName = "sts2_isaac_metadata.save";

	public class RunSaveManagerPatch
	{
		[HarmonyPatch(typeof(RunSaveManager), "LoadRunSave")]
		public static class PatchLoadRunSave
		{
			private static void Postfix(RunSaveManager __instance, ref ReadSaveResult<SerializableRun> __result)
			{
				Log.Info("RunSaveManager.LoadRunSave");
				Loaded?.Invoke(__result);
			}
		}

		[HarmonyPatch(typeof(RunSaveManager), "LoadMultiplayerRunSave")]
		public static class PatchLoadMultiplayerRunSave
		{
			private static void Postfix(RunSaveManager __instance, ref ReadSaveResult<SerializableRun> __result)
			{
				Log.Info("RunSaveManager.LoadMultiplayerRunSave");
				Loaded?.Invoke(__result);
			}
		}

		[HarmonyPatch(typeof(RunSaveManager), "DeleteCurrentRun")]
		public static class PatchDeleteSave
		{
			private static void Postfix(RunSaveManager __instance)
			{
				Log.Info("RunSaveManager.DeleteCurrentRun");
				ClearCurrentRunSaveState();

				ReadSaveResult<SerializableRun> saveResult = __instance.LoadRunSave();
				if (saveResult.Status != ReadSaveStatus.Success)
				{
					return;
				}

				SerializablePlayer? localPlayer = saveResult.SaveData.Players.Find(player => player.NetId == 1);
				if (localPlayer != null && HasEdensBlessing(localPlayer))
				{
					ScheduleEdensBlessingForNextRun();
				}
			}
		}

		[HarmonyPatch(typeof(RunSaveManager), "DeleteCurrentMultiplayerRun")]
		public static class PatchDeleteCurrentMultiplayerRun
		{
			private static void Postfix(RunSaveManager __instance)
			{
				Log.Info("RunSaveManager.DeleteCurrentMultiplayerRun");
				ClearCurrentRunSaveState();
				RKey.IsLoopActive = false;
			}
		}

		private static void ClearCurrentRunSaveState()
		{
			string runSavePath = RunSaveManager.GetRunSavePath(SaveManager.Instance.CurrentProfileId, RunSaveFileName);
			SaveStore.DeleteFile(runSavePath);
			modSave.EquippedTrinkets?.Clear();
			modSave.SwallowedTrinkets?.Clear();
			TrinketManager.ClearAllRuntimeState();
			_loadedFromSave = false;
		}

		private static bool HasEdensBlessing(SerializablePlayer player)
		{
			ModelId edensBlessingId = ModelDb.GetId<EdensBlessing>();
			return player.Relics.Any(relic => relic.Id == edensBlessingId);
		}

		private static void ScheduleEdensBlessingForNextRun()
		{
			Log.Info("Eden's Blessing will available at the next run.");
			modMetaData.EdenBlessingThisRun = true;
			PersistMetaState();
		}
	}

	private static class NRelicPatch
	{
		private sealed class ConnectedRelicBox
		{
			public IClickableRelic? Relic;
			public Callable Callable;
		}

		[HarmonyPatch(typeof(NRelic), "set_Model")]
		public static class PatchReload
		{
			private static readonly ConditionalWeakTable<NRelic, ConnectedRelicBox> ConnectedRelics = new();

			public static void Postfix(NRelic __instance)
			{
				if (__instance.Model is not IClickableRelic clickableRelic || !__instance.Model.IsMutable)
				{
					return;
				}

				ConnectedRelicBox connection = ConnectedRelics.GetOrCreateValue(__instance);
				if (connection.Relic == clickableRelic)
				{
					return;
				}

				if (connection.Relic != null && __instance.IsConnected(Control.SignalName.GuiInput, connection.Callable))
				{
					__instance.Disconnect(Control.SignalName.GuiInput, connection.Callable);
				}

				Log.Info("Checking clickable relic signal connection.");
				Callable guiInputCallback = Callable.From<InputEvent>(clickableRelic.OnGuiInput);
				if (!__instance.IsConnected(Control.SignalName.GuiInput, guiInputCallback))
				{
					__instance.Connect(Control.SignalName.GuiInput, guiInputCallback);
				}

				connection.Relic = clickableRelic;
				connection.Callable = guiInputCallback;
			}
		}
	}

	private static class RunManagerSyncPatch
	{
		[HarmonyPatch(typeof(RunManager), "InitializeShared")]
		private static class PatchInitializeShared
		{
			private static void Postfix()
			{
				BindSoulHeartPacketListener();
			}
		}

		[HarmonyPatch(typeof(RunManager), nameof(RunManager.SetUpNewSingleplayer))]
		private static class PatchSetUpNewSingleplayer
		{
			private static void Postfix(RunState state)
			{
				_loadedFromSave = false;
				TrinketManager.ResetForNewRun(state);
			}
		}

		[HarmonyPatch(typeof(RunManager), nameof(RunManager.SetUpNewMultiplayer))]
		private static class PatchSetUpNewMultiplayer
		{
			private static void Postfix(RunState state)
			{
				_loadedFromSave = false;
				TrinketManager.ResetForNewRun(state);
			}
		}

		[HarmonyPatch(typeof(RunManager), "SetUpSavedMultiplayer")]
		private static class PatchSetUpSavedMultiplayer
		{
			private static void Postfix()
			{
				BroadcastRunStateIfHost();
			}
		}

		[HarmonyPatch(typeof(RunManager), "InitializeSavedRun")]
		private static class PatchInitializeSavedRun
		{
			private static void Postfix()
			{
				BroadcastRunStateIfHost();
			}
		}

		[HarmonyPatch(typeof(RunManager), "CleanUp")]
		private static class PatchCleanUp
		{
			private static void Postfix()
			{
				ClearNetworkBindings();
				ResetSnapshotSyncGate();
				TrinketManager.ClearAllRuntimeState();
				NTopBarTrinketPatch.ResetUiRefs();
				_loadedFromSave = false;
			}
		}
	}

	public static PersistentRunState modSave = new();

	public static PersistentProfileState modMetaData = new();

	private static ISaveStore? _saveStore;

	private static bool _loadedFromSave;

	private static bool _hasReceivedInitialSnapshot;

	private static TaskCompletionSource<bool> _initialSnapshotTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);

	private static readonly ConditionalWeakTable<INetGameService, object> RegisteredNetServices = new();

	internal static bool HasReceivedInitialSnapshot => _hasReceivedInitialSnapshot;

	private static void ResetSnapshotSyncGate()
	{
		_hasReceivedInitialSnapshot = false;
		_initialSnapshotTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
	}

	internal static async Task WaitForInitialSnapshotAsync(int timeoutMs = 3000)
	{
		if (RunManager.Instance?.NetService?.Type != NetGameType.Client || _hasReceivedInitialSnapshot)
		{
			return;
		}
		Task snapshotTask = _initialSnapshotTcs.Task;
		Task completed = await Task.WhenAny(snapshotTask, Task.Delay(timeoutMs));
		if (completed != snapshotTask && !_hasReceivedInitialSnapshot)
		{
			Log.Warn($"[IsaacPlugin] Timed out waiting {timeoutMs}ms for initial RunSnapshotPacket from host before combat start.");
		}
	}

	public static ISaveStore SaveStore
	{
		get
		{
			if (_saveStore == null)
			{
				ISaveStore localStore = new GodotFileIo(UserDataPathProvider.GetAccountScopedBasePath(null));
				if (SteamInitializer.Initialized)
				{
					Log.Info($"Steam is enabled, we will write saves to steam storage. Enabled for account: {SteamRemoteStorage.IsCloudEnabledForAccount()}, app: {SteamRemoteStorage.IsCloudEnabledForApp()} ");
					_saveStore = new CloudSaveStore(localStore, new SteamRemoteSaveStore());
				}
				else
				{
					_saveStore = localStore;
				}
			}

			return _saveStore;
		}
	}

	public static event Action<ReadSaveResult<SerializableRun>>? Loaded;

	public static void Initialize()
	{
		if (!ModConflictGuard.EnsureExclusiveSelf(typeof(IsaacPlugin).Assembly))
		{
			return;
		}

		Harmony harmony = new("BindingOfTheSpire");
		harmony.PatchAll();
		ScriptManagerBridge.LookupScriptsInAssembly(typeof(IsaacPlugin).Assembly);

		Log.Info("NGame._Ready");
		NGame.Instance.AddChild(new AudioPlaybackService(), forceReadableName: false, Node.InternalMode.Disabled);

		SaveManager.Instance.Saved += HandleSaveRequested;
		Loaded += HandleSaveLoaded;
		RunManager.Instance.RoomEntered += HandleRoomTransition;
		RunManager.Instance.RoomEntered += RelicPresentationHelper.TryPlayPendingTeleportIn;
		RunManager.Instance.RunStarted += InitializeSuitsForRun;

		SaveManager.Instance.InitProfileId();
		string metadataPath = GetRunSavePath(SaveManager.Instance.CurrentProfileId, MetadataSaveFileName);
		modMetaData = ReadSerializedFile(metadataPath, ModSerializationContext.Default.PersistentProfileState);

		CombatManager.Instance.CombatWon += HandleBossVictoryRoll;

		TrinketRegistry.RegisterBuiltInTrinkets();
		TrinketHookRegistrar.EnsureSubscribed();
		SuitHookRegistrar.EnsureSubscribed();

		RegisterRelicModels();
		RegisterCardModels();

		ConsumableRegistry.Initialize();
		ConsumableManager.Initialize();
	}

	private static void InitializeSuitsForRun(RunState state)
	{
		TransformationTracker.InitializeRun(state);
	}

	private static void RegisterRelicModels()
	{
		// Core relics
		ModHelper.AddModelToPool<SharedRelicPool, Neptunus>();
		ModHelper.AddModelToPool<SharedRelicPool, GoldenRazor>();
		ModHelper.AddModelToPool<SharedRelicPool, D6>();
		ModHelper.AddModelToPool<SharedRelicPool, BloodDonationBag>();
		ModHelper.AddModelToPool<SharedRelicPool, Necronomicon>();
		ModHelper.AddModelToPool<SharedRelicPool, EdensBlessing>();
		ModHelper.AddModelToPool<SharedRelicPool, Eraser>();
		ModHelper.AddModelToPool<SharedRelicPool, MoneyIsPower>();
		ModHelper.AddModelToPool<SharedRelicPool, MagicFingers>();
		ModHelper.AddModelToPool<SharedRelicPool, DeadEye>();
		ModHelper.AddModelToPool<SharedRelicPool, KeepersGift>();
		ModHelper.AddModelToPool<SharedRelicPool, DeadCat>();
		ModHelper.AddModelToPool<SharedRelicPool, UnicornStump>();
		ModHelper.AddModelToPool<SharedRelicPool, BrimstoneRelic>();
		ModHelper.AddModelToPool<SharedRelicPool, GuppysPaw>();
		ModHelper.AddModelToPool<SharedRelicPool, GuppysHead>();
		ModHelper.AddModelToPool<SharedRelicPool, YumHeart>();
		ModHelper.AddModelToPool<SharedRelicPool, BlankCard>();
		ModHelper.AddModelToPool<SharedRelicPool, BookOfBelial>();
		ModHelper.AddModelToPool<SharedRelicPool, GuppysCollar>();
		ModHelper.AddModelToPool<SharedRelicPool, DoctorsRemote>();
		ModHelper.AddModelToPool<SharedRelicPool, TheBean>();
		ModHelper.AddModelToPool<SharedRelicPool, TheBible>();
		ModHelper.AddModelToPool<SharedRelicPool, GnawedLeaf>();
		ModHelper.AddModelToPool<SharedRelicPool, SteamSale>();
		ModHelper.AddModelToPool<SharedRelicPool, Diplopia>();
		ModHelper.AddModelToPool<SharedRelicPool, GuppysHairball>();
		ModHelper.AddModelToPool<SharedRelicPool, BookOfShadows>();
		ModHelper.AddModelToPool<SharedRelicPool, AnarchistCookbook>();
		ModHelper.AddModelToPool<SharedRelicPool, MagicMushroom>();
		ModHelper.AddModelToPool<SharedRelicPool, BookOfRevelations>();
		ModHelper.AddModelToPool<SharedRelicPool, ChampionBelt>();
		ModHelper.AddModelToPool<SharedRelicPool, SharpPlug>();
		ModHelper.AddModelToPool<SharedRelicPool, D4>();
		ModHelper.AddModelToPool<SharedRelicPool, PunchingBag>();
		ModHelper.AddModelToPool<SharedRelicPool, PokeGo>();
		ModHelper.AddModelToPool<SharedRelicPool, Chaos>();
		ModHelper.AddModelToPool<SharedRelicPool, RottenBaby>();
		ModHelper.AddModelToPool<SharedRelicPool, TheWafer>();
		ModHelper.AddModelToPool<SharedRelicPool, Habit>();
		ModHelper.AddModelToPool<SharedRelicPool, TheRelic>();
		ModHelper.AddModelToPool<SharedRelicPool, SacredHeart>();
		ModHelper.AddModelToPool<SharedRelicPool, HolyGrail>();
		ModHelper.AddModelToPool<SharedRelicPool, CrownOfLight>();
		ModHelper.AddModelToPool<SharedRelicPool, TheBattery>();
		ModHelper.AddModelToPool<SharedRelicPool, Damocles>();
		ModHelper.AddModelToPool<SharedRelicPool, NineVolt>();
		ModHelper.AddModelToPool<SharedRelicPool, RedStew>();
		ModHelper.AddModelToPool<SharedRelicPool, Mucormycosis>();
		ModHelper.AddModelToPool<SharedRelicPool, Sulfur>();
		ModHelper.AddModelToPool<SharedRelicPool, BloodOath>();
		ModHelper.AddModelToPool<SharedRelicPool, RKey>();
		ModHelper.AddModelToPool<SharedRelicPool, Sol>();
		ModHelper.AddModelToPool<SharedRelicPool, Luna>();
		ModHelper.AddModelToPool<SharedRelicPool, Mercurius>();
		ModHelper.AddModelToPool<SharedRelicPool, Venus>();
		ModHelper.AddModelToPool<SharedRelicPool, Terra>();
		ModHelper.AddModelToPool<SharedRelicPool, Suplex>();
		ModHelper.AddModelToPool<SharedRelicPool, AlabasterBox>();
		ModHelper.AddModelToPool<SharedRelicPool, Hemoptysis>();
		ModHelper.AddModelToPool<SharedRelicPool, PlumFlute>();
		ModHelper.AddModelToPool<SharedRelicPool, MomsKnife>();
		ModHelper.AddModelToPool<SharedRelicPool, ChocolateMilk>();
		ModHelper.AddModelToPool<SharedRelicPool, CamoUndies>();
		ModHelper.AddModelToPool<SharedRelicPool, Contagion>();
		ModHelper.AddModelToPool<SharedRelicPool, EchoChamber>();
		ModHelper.AddModelToPool<SharedRelicPool, MutantSpider>();
		ModHelper.AddModelToPool<SharedRelicPool, BloodPuppy>();
		ModHelper.AddModelToPool<SharedRelicPool, MagicSkin>();
		ModHelper.AddModelToPool<SharedRelicPool, StarOfBethlehem>();
		ModHelper.AddModelToPool<SharedRelicPool, ImmaculateHeart>();
		ModHelper.AddModelToPool<SharedRelicPool, CrookedPenny>();
		ModHelper.AddModelToPool<SharedRelicPool, DeckOfCards>();
		ModHelper.AddModelToPool<SharedRelicPool, RockBottom>();
		ModHelper.AddModelToPool<SharedRelicPool, BlackCandle>();
		ModHelper.AddModelToPool<SharedRelicPool, CricketsHead>();
		ModHelper.AddModelToPool<SharedRelicPool, OneUp>();
		ModHelper.AddModelToPool<SharedRelicPool, SpoonBender>();
		ModHelper.AddModelToPool<SharedRelicPool, Kamikaze>();
		ModHelper.AddModelToPool<SharedRelicPool, Teleport>();
		ModHelper.AddModelToPool<SharedRelicPool, VoidRelic>();
		ModHelper.AddModelToPool<SharedRelicPool, Taurus>();
		ModHelper.AddModelToPool<SharedRelicPool, Aries>();
		ModHelper.AddModelToPool<SharedRelicPool, Cancer>();
		ModHelper.AddModelToPool<SharedRelicPool, Leo>();
		ModHelper.AddModelToPool<SharedRelicPool, Virgo>();
		ModHelper.AddModelToPool<SharedRelicPool, Libra>();
		ModHelper.AddModelToPool<SharedRelicPool, Scorpio>();
		ModHelper.AddModelToPool<SharedRelicPool, Sagittarius>();
		ModHelper.AddModelToPool<SharedRelicPool, Capricorn>();
		ModHelper.AddModelToPool<SharedRelicPool, Aquarius>();
		ModHelper.AddModelToPool<SharedRelicPool, Pisces>();
		ModHelper.AddModelToPool<SharedRelicPool, Gemini>();
		ModHelper.AddModelToPool<SharedRelicPool, Zodiac>();
		ModHelper.AddModelToPool<SharedRelicPool, TheInnerEye>();
		ModHelper.AddModelToPool<SharedRelicPool, CharmOfTheVampire>();
		ModHelper.AddModelToPool<SharedRelicPool, DogmaRelic>();
		ModHelper.AddModelToPool<SharedRelicPool, ADollar>();
		ModHelper.AddModelToPool<SharedRelicPool, Abaddon>();
		ModHelper.AddModelToPool<SharedRelicPool, TwistedPair>();
		ModHelper.AddModelToPool<SharedRelicPool, Pentagram>();
		ModHelper.AddModelToPool<SharedRelicPool, GoatHead>();
		ModHelper.AddModelToPool<SharedRelicPool, ThePact>();
		ModHelper.AddModelToPool<SharedRelicPool, WhoreOfBabylon>();
		ModHelper.AddModelToPool<SharedRelicPool, DeathsTouch>();
		ModHelper.AddModelToPool<SharedRelicPool, SatanicBible>();
		ModHelper.AddModelToPool<SharedRelicPool, LumpOfCoal>();

		// Angel Room, Classic/VFX, and Synergy batch
		ModHelper.AddModelToPool<SharedRelicPool, Godhead>();
		ModHelper.AddModelToPool<SharedRelicPool, Revelation>();
		ModHelper.AddModelToPool<SharedRelicPool, HolyMantle>();
		ModHelper.AddModelToPool<SharedRelicPool, Eucharist>();
		ModHelper.AddModelToPool<SharedRelicPool, SacredOrb>();
		ModHelper.AddModelToPool<SharedRelicPool, Genesis>();
		ModHelper.AddModelToPool<SharedRelicPool, TheStairway>();
		ModHelper.AddModelToPool<SharedRelicPool, TammysHead>();
		ModHelper.AddModelToPool<SharedRelicPool, TwentyTwenty>();
		ModHelper.AddModelToPool<SharedRelicPool, TechX>();
		ModHelper.AddModelToPool<SharedRelicPool, Technology>();
		ModHelper.AddModelToPool<SharedRelicPool, DeathCertificate>();
		ModHelper.AddModelToPool<SharedRelicPool, D100>();
		ModHelper.AddModelToPool<SharedRelicPool, CSection>();
		ModHelper.AddModelToPool<SharedRelicPool, BingeEater>();
		ModHelper.AddModelToPool<SharedRelicPool, CarBattery>();
		ModHelper.AddModelToPool<SharedRelicPool, Phd>();
		ModHelper.AddModelToPool<SharedRelicPool, FalsePhd>();
		ModHelper.AddModelToPool<SharedRelicPool, StarterDeck>();
		ModHelper.AddModelToPool<SharedRelicPool, LittleBaggy>();
		ModHelper.AddModelToPool<SharedRelicPool, MemberCard>();

		// Batch 2 (25 relics -> 153 total)
		ModHelper.AddModelToPool<SharedRelicPool, Trisagion>();
		ModHelper.AddModelToPool<SharedRelicPool, SpiritSword>();
		ModHelper.AddModelToPool<SharedRelicPool, GuardianAngel>();
		ModHelper.AddModelToPool<SharedRelicPool, Censer>();
		ModHelper.AddModelToPool<SharedRelicPool, TrinityShield>();
		ModHelper.AddModelToPool<SharedRelicPool, SpiritOfTheNight>();
		ModHelper.AddModelToPool<SharedRelicPool, CeremonialRobes>();
		ModHelper.AddModelToPool<SharedRelicPool, TheMark>();
		ModHelper.AddModelToPool<SharedRelicPool, MawOfTheVoid>();
		ModHelper.AddModelToPool<SharedRelicPool, DarkBum>();
		ModHelper.AddModelToPool<SharedRelicPool, DrFetus>();
		ModHelper.AddModelToPool<SharedRelicPool, Ipecac>();
		ModHelper.AddModelToPool<SharedRelicPool, TechnologyZero>();
		ModHelper.AddModelToPool<SharedRelicPool, JacobsLadder>();
		ModHelper.AddModelToPool<SharedRelicPool, Polyphemus>();
		ModHelper.AddModelToPool<SharedRelicPool, Haemolacria>();
		ModHelper.AddModelToPool<SharedRelicPool, StopWatch>();
		ModHelper.AddModelToPool<SharedRelicPool, Pyromaniac>();
		ModHelper.AddModelToPool<SharedRelicPool, HumblingBundle>();
		ModHelper.AddModelToPool<SharedRelicPool, ContractFromBelow>();
		ModHelper.AddModelToPool<SharedRelicPool, SackHead>();
		ModHelper.AddModelToPool<SharedRelicPool, D20>();
		ModHelper.AddModelToPool<SharedRelicPool, FourPointFiveVolt>();
		ModHelper.AddModelToPool<SharedRelicPool, Magic8Ball>();
		ModHelper.AddModelToPool<SharedRelicPool, Infamy>();

		// Batch 100 (153 -> 253 total)
		ModHelper.AddModelToPool<SharedRelicPool, Mitre>();
		ModHelper.AddModelToPool<SharedRelicPool, Rosary>();
		ModHelper.AddModelToPool<SharedRelicPool, DeadDove>();
		ModHelper.AddModelToPool<SharedRelicPool, CircleOfProtection>();
		ModHelper.AddModelToPool<SharedRelicPool, SwornProtector>();
		ModHelper.AddModelToPool<SharedRelicPool, SpearOfDestiny>();
		ModHelper.AddModelToPool<SharedRelicPool, BreathOfLife>();
		ModHelper.AddModelToPool<SharedRelicPool, UrnOfSouls>();
		ModHelper.AddModelToPool<SharedRelicPool, Seraphim>();
		ModHelper.AddModelToPool<SharedRelicPool, ActOfContrition>();
		ModHelper.AddModelToPool<SharedRelicPool, LordOfThePit>();
		ModHelper.AddModelToPool<SharedRelicPool, Incubus>();
		ModHelper.AddModelToPool<SharedRelicPool, Succubus>();
		ModHelper.AddModelToPool<SharedRelicPool, BrotherBobby>();
		ModHelper.AddModelToPool<SharedRelicPool, SisterMaggy>();
		ModHelper.AddModelToPool<SharedRelicPool, RoboBaby>();
		ModHelper.AddModelToPool<SharedRelicPool, LittleGish>();
		ModHelper.AddModelToPool<SharedRelicPool, LittleSteven>();
		ModHelper.AddModelToPool<SharedRelicPool, DemonBaby>();
		ModHelper.AddModelToPool<SharedRelicPool, GhostBaby>();
		ModHelper.AddModelToPool<SharedRelicPool, RainbowBaby>();
		ModHelper.AddModelToPool<SharedRelicPool, LilBrimstone>();
		ModHelper.AddModelToPool<SharedRelicPool, DryBaby>();
		ModHelper.AddModelToPool<SharedRelicPool, HarlequinBaby>();
		ModHelper.AddModelToPool<SharedRelicPool, Abel>();
		ModHelper.AddModelToPool<SharedRelicPool, CainsOtherEye>();
		ModHelper.AddModelToPool<SharedRelicPool, MongoBaby>();
		ModHelper.AddModelToPool<SharedRelicPool, MultidimensionalBaby>();
		ModHelper.AddModelToPool<SharedRelicPool, LilLoki>();
		ModHelper.AddModelToPool<SharedRelicPool, LilMonstro>();
		ModHelper.AddModelToPool<SharedRelicPool, BloodshotEye>();
		ModHelper.AddModelToPool<SharedRelicPool, LilSpewer>();
		ModHelper.AddModelToPool<SharedRelicPool, BoiledBaby>();
		ModHelper.AddModelToPool<SharedRelicPool, FreezerBaby>();
		ModHelper.AddModelToPool<SharedRelicPool, LilAbaddon>();
		ModHelper.AddModelToPool<SharedRelicPool, RoboBaby20>();
		ModHelper.AddModelToPool<SharedRelicPool, BlueBabysOnlyFriend>();
		ModHelper.AddModelToPool<SharedRelicPool, ThePeeper>();
		ModHelper.AddModelToPool<SharedRelicPool, HaloOfFlies>();
		ModHelper.AddModelToPool<SharedRelicPool, DistantAdmiration>();
		ModHelper.AddModelToPool<SharedRelicPool, CubeOfMeat>();
		ModHelper.AddModelToPool<SharedRelicPool, ForeverAlone>();
		ModHelper.AddModelToPool<SharedRelicPool, Guillotine>();
		ModHelper.AddModelToPool<SharedRelicPool, BallOfBandages>();
		ModHelper.AddModelToPool<SharedRelicPool, BigFan>();
		ModHelper.AddModelToPool<SharedRelicPool, FriendZone>();
		ModHelper.AddModelToPool<SharedRelicPool, MomsRazor>();
		ModHelper.AddModelToPool<SharedRelicPool, Leprosy>();
		ModHelper.AddModelToPool<SharedRelicPool, AngelicPrism>();
		ModHelper.AddModelToPool<SharedRelicPool, SlippedRib>();
		ModHelper.AddModelToPool<SharedRelicPool, PointyRib>();
		ModHelper.AddModelToPool<SharedRelicPool, PsyFly>();
		ModHelper.AddModelToPool<SharedRelicPool, BotFly>();
		ModHelper.AddModelToPool<SharedRelicPool, Tinytoma>();
		ModHelper.AddModelToPool<SharedRelicPool, BestBud>();
		ModHelper.AddModelToPool<SharedRelicPool, LittleChubby>();
		ModHelper.AddModelToPool<SharedRelicPool, DaddyLonglegs>();
		ModHelper.AddModelToPool<SharedRelicPool, SmartFly>();
		ModHelper.AddModelToPool<SharedRelicPool, HeadlessBaby>();
		ModHelper.AddModelToPool<SharedRelicPool, Leech>();
		ModHelper.AddModelToPool<SharedRelicPool, BBF>();
		ModHelper.AddModelToPool<SharedRelicPool, LilHaunt>();
		ModHelper.AddModelToPool<SharedRelicPool, SissyLonglegs>();
		ModHelper.AddModelToPool<SharedRelicPool, SamsonsChains>();
		ModHelper.AddModelToPool<SharedRelicPool, LostFly>();
		ModHelper.AddModelToPool<SharedRelicPool, LilGurdy>();
		ModHelper.AddModelToPool<SharedRelicPool, ObsessedFan>();
		ModHelper.AddModelToPool<SharedRelicPool, PapaFly>();
		ModHelper.AddModelToPool<SharedRelicPool, MyShadow>();
		ModHelper.AddModelToPool<SharedRelicPool, Shade>();
		ModHelper.AddModelToPool<SharedRelicPool, BigChubby>();
		ModHelper.AddModelToPool<SharedRelicPool, AngryFly>();
		ModHelper.AddModelToPool<SharedRelicPool, JawBone>();
		ModHelper.AddModelToPool<SharedRelicPool, TheIntruder>();
		ModHelper.AddModelToPool<SharedRelicPool, FruityPlum>();
		ModHelper.AddModelToPool<SharedRelicPool, CubeBaby>();
		ModHelper.AddModelToPool<SharedRelicPool, WormFriend>();
		ModHelper.AddModelToPool<SharedRelicPool, SackOfPennies>();
		ModHelper.AddModelToPool<SharedRelicPool, LittleChad>();
		ModHelper.AddModelToPool<SharedRelicPool, BumFriend>();
		ModHelper.AddModelToPool<SharedRelicPool, JuicySack>();
		ModHelper.AddModelToPool<SharedRelicPool, FatesReward>();
		ModHelper.AddModelToPool<SharedRelicPool, LilChest>();
		ModHelper.AddModelToPool<SharedRelicPool, ChargedBaby>();
		ModHelper.AddModelToPool<SharedRelicPool, Bumbo>();
		ModHelper.AddModelToPool<SharedRelicPool, KeyBum>();
		ModHelper.AddModelToPool<SharedRelicPool, RuneBag>();
		ModHelper.AddModelToPool<SharedRelicPool, AcidBaby>();
		ModHelper.AddModelToPool<SharedRelicPool, YoListen>();
		ModHelper.AddModelToPool<SharedRelicPool, SackOfSacks>();
		ModHelper.AddModelToPool<SharedRelicPool, MysteryEgg>();
		ModHelper.AddModelToPool<SharedRelicPool, SpiderMod>();
		ModHelper.AddModelToPool<SharedRelicPool, GBBug>();
		ModHelper.AddModelToPool<SharedRelicPool, LostSoul>();
		ModHelper.AddModelToPool<SharedRelicPool, HolyWater>();
		ModHelper.AddModelToPool<SharedRelicPool, IsaacsHeart>();
		ModHelper.AddModelToPool<SharedRelicPool, FartingBaby>();
		ModHelper.AddModelToPool<SharedRelicPool, Milk>();
		ModHelper.AddModelToPool<SharedRelicPool, Finger>();
		ModHelper.AddModelToPool<SharedRelicPool, Depression>();
		ModHelper.AddModelToPool<SharedRelicPool, Hushy>();
		ModHelper.AddModelToPool<SharedRelicPool, KingBaby>();
		ModHelper.AddModelToPool<SharedRelicPool, BuddyInABox>();
		ModHelper.AddModelToPool<SharedRelicPool, LilDelirium>();
		ModHelper.AddModelToPool<SharedRelicPool, SevenSeals>();
		ModHelper.AddModelToPool<SharedRelicPool, HallowedGround>();
		ModHelper.AddModelToPool<SharedRelicPool, BirdCage>();
		ModHelper.AddModelToPool<SharedRelicPool, LilDumpy>();
		ModHelper.AddModelToPool<SharedRelicPool, Strawman>();
		ModHelper.AddModelToPool<SharedRelicPool, LilPortal>();
		ModHelper.AddModelToPool<SharedRelicPool, VanishingTwin>();
		ModHelper.AddModelToPool<SharedRelicPool, DarkMatter>();
		ModHelper.AddModelToPool<SharedRelicPool, RazorBlade>();
		ModHelper.AddModelToPool<SharedRelicPool, SacrificialDagger>();
		ModHelper.AddModelToPool<SharedRelicPool, Vengeance>();
		ModHelper.AddModelToPool<SharedRelicPool, OcularRift>();
		ModHelper.AddModelToPool<SharedRelicPool, SanguineBond>();
		ModHelper.AddModelToPool<SharedRelicPool, Abyss>();
		ModHelper.AddModelToPool<SharedRelicPool, SadOnion>();
		ModHelper.AddModelToPool<SharedRelicPool, NumberOne>();
		ModHelper.AddModelToPool<SharedRelicPool, BloodOfTheMartyr>();
		ModHelper.AddModelToPool<SharedRelicPool, Halo>();
		ModHelper.AddModelToPool<SharedRelicPool, Synthoil>();
		ModHelper.AddModelToPool<SharedRelicPool, GrowthHormones>();
		ModHelper.AddModelToPool<SharedRelicPool, Steven>();
		ModHelper.AddModelToPool<SharedRelicPool, SmallRock>();
		ModHelper.AddModelToPool<SharedRelicPool, Stigmata>();
		ModHelper.AddModelToPool<SharedRelicPool, JesusJuice>();
		ModHelper.AddModelToPool<SharedRelicPool, TornPhoto>();
		ModHelper.AddModelToPool<SharedRelicPool, WireCoatHanger>();
		ModHelper.AddModelToPool<SharedRelicPool, ToothPicks>();
		ModHelper.AddModelToPool<SharedRelicPool, Screw>();
		ModHelper.AddModelToPool<SharedRelicPool, Squeezy>();
		ModHelper.AddModelToPool<SharedRelicPool, MrDolly>();
		ModHelper.AddModelToPool<SharedRelicPool, Binky>();
		ModHelper.AddModelToPool<SharedRelicPool, BarOfSoap>();
		ModHelper.AddModelToPool<SharedRelicPool, PaschalCandle>();
		ModHelper.AddModelToPool<SharedRelicPool, ChemicalPeel>();
		ModHelper.AddModelToPool<SharedRelicPool, BloodClot>();
		ModHelper.AddModelToPool<SharedRelicPool, CricketsBody>();
		ModHelper.AddModelToPool<SharedRelicPool, Parasite>();
		ModHelper.AddModelToPool<SharedRelicPool, Lachryphagy>();
		ModHelper.AddModelToPool<SharedRelicPool, CompoundFracture>();
		ModHelper.AddModelToPool<SharedRelicPool, Dinner>();
		ModHelper.AddModelToPool<SharedRelicPool, Lunch>();
		ModHelper.AddModelToPool<SharedRelicPool, Dessert>();
		ModHelper.AddModelToPool<SharedRelicPool, Breakfast>();
		ModHelper.AddModelToPool<SharedRelicPool, RottenMeat>();
		ModHelper.AddModelToPool<SharedRelicPool, Snack>();
		ModHelper.AddModelToPool<SharedRelicPool, Meat>();
		ModHelper.AddModelToPool<SharedRelicPool, RawLiver>();
		ModHelper.AddModelToPool<SharedRelicPool, Placenta>();
		ModHelper.AddModelToPool<SharedRelicPool, OldBandage>();
		ModHelper.AddModelToPool<SharedRelicPool, LatchKey>();
		ModHelper.AddModelToPool<SharedRelicPool, PJs>();
		ModHelper.AddModelToPool<SharedRelicPool, Blanket>();
		ModHelper.AddModelToPool<SharedRelicPool, MetalPlate>();
		ModHelper.AddModelToPool<SharedRelicPool, CelticCross>();
		ModHelper.AddModelToPool<SharedRelicPool, MaggyBow>();
		ModHelper.AddModelToPool<SharedRelicPool, BlueCap>();
		ModHelper.AddModelToPool<SharedRelicPool, OddMushroomThin>();
		ModHelper.AddModelToPool<SharedRelicPool, OddMushroomLarge>();
		ModHelper.AddModelToPool<SharedRelicPool, BucketOfLard>();
		ModHelper.AddModelToPool<SharedRelicPool, BobsRottenHead>();
		ModHelper.AddModelToPool<SharedRelicPool, CommonCold>();
		ModHelper.AddModelToPool<SharedRelicPool, ToxicShock>();
		ModHelper.AddModelToPool<SharedRelicPool, SerpentsKiss>();
		ModHelper.AddModelToPool<SharedRelicPool, FireMind>();
		ModHelper.AddModelToPool<SharedRelicPool, HotBombs>();
		ModHelper.AddModelToPool<SharedRelicPool, Uranus>();
		ModHelper.AddModelToPool<SharedRelicPool, Pluto>();
		ModHelper.AddModelToPool<SharedRelicPool, Mars>();
		ModHelper.AddModelToPool<SharedRelicPool, Jupiter>();
		ModHelper.AddModelToPool<SharedRelicPool, Saturnus>();
		ModHelper.AddModelToPool<SharedRelicPool, SpidersBite>();
		ModHelper.AddModelToPool<SharedRelicPool, BallOfTar>();
		ModHelper.AddModelToPool<SharedRelicPool, SinusInfection>();
		ModHelper.AddModelToPool<SharedRelicPool, Parasitoid>();
		ModHelper.AddModelToPool<SharedRelicPool, MidasTouch>();
		ModHelper.AddModelToPool<SharedRelicPool, DeepPockets>();
		ModHelper.AddModelToPool<SharedRelicPool, PiggyBank>();
		ModHelper.AddModelToPool<SharedRelicPool, AQuarter>();
		ModHelper.AddModelToPool<SharedRelicPool, FannyPack>();
		ModHelper.AddModelToPool<SharedRelicPool, HeadOfTheKeeper>();
		ModHelper.AddModelToPool<SharedRelicPool, WoodenNickel>();
		ModHelper.AddModelToPool<SharedRelicPool, GreedsGullet>();
		ModHelper.AddModelToPool<SharedRelicPool, DadsKey>();
		ModHelper.AddModelToPool<SharedRelicPool, TheCompass>();
		ModHelper.AddModelToPool<SharedRelicPool, TreasureMap>();
		ModHelper.AddModelToPool<SharedRelicPool, BlueMap>();
		ModHelper.AddModelToPool<SharedRelicPool, TheresOptions>();
		ModHelper.AddModelToPool<SharedRelicPool, MoreOptions>();
		ModHelper.AddModelToPool<SharedRelicPool, SkeletonKey>();
		ModHelper.AddModelToPool<SharedRelicPool, Pyro>();
		ModHelper.AddModelToPool<SharedRelicPool, FastBombs>();
		ModHelper.AddModelToPool<SharedRelicPool, GlitterBombs>();
		ModHelper.AddModelToPool<SharedRelicPool, Boom>();
		ModHelper.AddModelToPool<SharedRelicPool, MrBoom>();
		ModHelper.AddModelToPool<SharedRelicPool, MrMega>();
		ModHelper.AddModelToPool<SharedRelicPool, BobbyBomb>();
		ModHelper.AddModelToPool<SharedRelicPool, BombBag>();
		ModHelper.AddModelToPool<SharedRelicPool, RemoteDetonator>();
		ModHelper.AddModelToPool<SharedRelicPool, BobsCurse>();
		ModHelper.AddModelToPool<SharedRelicPool, EpicFetus>();
		ModHelper.AddModelToPool<SharedRelicPool, ButtBombs>();
		ModHelper.AddModelToPool<SharedRelicPool, SadBombs>();
		ModHelper.AddModelToPool<SharedRelicPool, BogoBombs>();
		ModHelper.AddModelToPool<SharedRelicPool, BobsBrain>();
		ModHelper.AddModelToPool<SharedRelicPool, BomberBoy>();
		ModHelper.AddModelToPool<SharedRelicPool, ScatterBombs>();
		ModHelper.AddModelToPool<SharedRelicPool, StickyBombs>();
		ModHelper.AddModelToPool<SharedRelicPool, CurseOfTheTower>();
		ModHelper.AddModelToPool<SharedRelicPool, HostHat>();
		ModHelper.AddModelToPool<SharedRelicPool, No2>();
		ModHelper.AddModelToPool<SharedRelicPool, MamaMega>();
		ModHelper.AddModelToPool<SharedRelicPool, NancyBombs>();
		ModHelper.AddModelToPool<SharedRelicPool, RocketInAJar>();
		ModHelper.AddModelToPool<SharedRelicPool, BloodBombs>();
		ModHelper.AddModelToPool<SharedRelicPool, BrimstoneBombs>();
		ModHelper.AddModelToPool<SharedRelicPool, GhostBombs>();
		ModHelper.AddModelToPool<SharedRelicPool, MatchBook>();
		ModHelper.AddModelToPool<SharedRelicPool, MysterySack>();
	}

	private static void RegisterCardModels()
	{
		ModHelper.AddModelToPool<EventCardPool, BrimstoneCard>();
		ModHelper.AddModelToPool<EventCardPool, MomsKnifeCard>();
		ModHelper.AddModelToPool<EventCardPool, CSectionCard>();
		ModHelper.AddModelToPool<EventCardPool, IpecacCard>();
		ModHelper.AddModelToPool<EventCardPool, DrFetusCard>();
		ModHelper.AddModelToPool<EventCardPool, EpicFetusCard>();
		ModHelper.AddModelToPool<EventCardPool, TechnologyCard>();
		ModHelper.AddModelToPool<EventCardPool, TechXCard>();
		ModHelper.AddModelToPool<EventCardPool, SpiritSwordCard>();
		ModHelper.AddModelToPool<CurseCardPool, BlackCandleCard>();
		ModHelper.AddModelToPool<StatusCardPool, DogmaStaticCard>();

		foreach (Type reversedTarotType in InvertedArcanaCatalog.AllTypes)
		{
			ModHelper.AddModelToPool(typeof(TokenCardPool), reversedTarotType);
		}
	}

	public static string GetRunSavePath(int profileId, string fileName)
	{
		return Path.Combine(UserDataPathProvider.GetProfileDir(profileId), UserDataPathProvider.SavesDir, fileName);
	}

	public static void HandleBossVictoryRoll(CombatRoom room)
	{
		if (room.CombatState.RunState.CurrentActIndex > 1)
		{
			RewardScreenSanctumHook.PatchOnProceedButtonPressed.continueOriginal = true;
			return;
		}

		ActMap actMap = room.CombatState.RunState.Map;
		IReadOnlyList<MapCoord> visitedCoords = ((RunState)room.CombatState.RunState).VisitedMapCoords;
		MapCoord currentCoord = visitedCoords[^1];
		if (actMap.BossMapPoint.coord != currentCoord)
		{
			RewardScreenSanctumHook.PatchOnProceedButtonPressed.continueOriginal = true;
			return;
		}

		NetGameType netType = RunManager.Instance.NetService.Type;
		Log.Info($"NetService.Type: {netType}");
		if (netType is not (NetGameType.Host or NetGameType.Singleplayer))
		{
			return;
		}

		Player? localPlayer = LocalContext.GetMe(room.CombatState);
		if (localPlayer == null)
		{
			return;
		}

		int roll = localPlayer.PlayerRng.Rewards.NextInt(0, 100);
		DevilAngelPoolHelper.GetEffectiveRoomRates(
			room.CombatState.RunState,
			modSave.DevilRoomOpenRate,
			modSave.AngelRoomOpenRate,
			out float effectiveDevilRate,
			out float effectiveAngelRate);

		RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(
			new SanctumRollAction(localPlayer, roll, effectiveDevilRate, effectiveAngelRate));
	}

	public static void PersistMetaState()
	{
		string metadataPath = RunSaveManager.GetRunSavePath(SaveManager.Instance.CurrentProfileId, MetadataSaveFileName);
		WriteSerializedFile(metadataPath, modMetaData, ModSerializationContext.Default.PersistentProfileState);
	}

	private static void HandleSaveRequested()
	{
		Log.Info("BindingOfTheSpire.HandleSaveRequested");
		TrinketManager.SyncAllToSave();
		string runSavePath = RunSaveManager.GetRunSavePath(SaveManager.Instance.CurrentProfileId, RunSaveFileName);
		WriteSerializedFile(runSavePath, modSave, ModSerializationContext.Default.PersistentRunState);
	}

	private static void WriteSerializedFile<T>(string savePath, T data, JsonTypeInfo<T> jsonTypeInfo)
	{
		using MemoryStream buffer = new();
		JsonSerializer.Serialize(buffer, data, jsonTypeInfo);
		buffer.Seek(0L, SeekOrigin.Begin);
		SaveStore.WriteFile(savePath, buffer.ToArray());
	}

	private static void HandleSaveLoaded(ReadSaveResult<SerializableRun> saveResult)
	{
		Log.Info("BindingOfTheSpire.HandleSaveLoaded");
		Log.Info($"ReadSaveStatus: {saveResult.Status}");
		string runSavePath = RunSaveManager.GetRunSavePath(SaveManager.Instance.CurrentProfileId, RunSaveFileName);
		Log.Info($"savePath: {runSavePath}");

		if (!SaveStore.FileExists(runSavePath))
		{
			Log.Warn("Save file does not exist.");
			modSave.EquippedTrinkets?.Clear();
			modSave.SwallowedTrinkets?.Clear();
			TrinketManager.ClearAllRuntimeState();
			_loadedFromSave = false;
			return;
		}

		modSave = ReadSerializedFile(runSavePath, ModSerializationContext.Default.PersistentRunState);
		modSave.EquippedTrinkets ??= new Dictionary<ulong, List<SerializableTrinketSlot>>();
		modSave.SwallowedTrinkets ??= new Dictionary<ulong, List<SerializableTrinketSlot>>();
		modSave.Bombs ??= new Dictionary<ulong, int>();
		modSave.CollectedSuitPieces ??= new Dictionary<ulong, List<string>>();
		ConsumableManager.OnSaveLoaded();
		_loadedFromSave = true;

		RunState? activeRun = RunManager.Instance?.DebugOnlyGetState();
		if (activeRun != null)
		{
			TrinketManager.RestoreFromSave(activeRun, forceRehydrate: true);
			TransformationTracker.RestoreAllPlayersFromSave(activeRun);
		}

		NTopBarDevilAngelPatch.Refresh(force: true);
		NTopBarTrinketPatch.Refresh(force: true);
		NTopBarBombPatch.Refresh(playFeedback: false);
		BroadcastRunStateIfHost();
	}

	private static T ReadSerializedFile<T>(string loadPath, JsonTypeInfo<T> jsonTypeInfo)
	{
		string? rawJson = SaveStore.ReadFile(loadPath);
		T? deserialized = JsonSerializer.Deserialize(rawJson ?? "{}", jsonTypeInfo);
		if (deserialized == null)
		{
			Log.Error($"Failed to deserialize {loadPath}");
			throw new IOException($"Failed to deserialize {loadPath}");
		}

		return deserialized;
	}

	public static void HandleRoomTransition()
	{
		RunState runState = AccessTools.FieldRefAccess<NRun, RunState>(NRun.Instance, "_state");
		RewardScreenSanctumHook.PatchOnProceedButtonPressed.continueOriginal = true;
		RewardScreenSanctumHook.PatchOnProceedButtonPressed.roomToEnter = null;
		RewardScreenSanctumHook.PatchOnProceedButtonPressed.devilAngelRoomSynchronizer = new SanctumTransitionSync(runState);

		foreach (Player player in runState.Players)
		{
			modSave.DealWithDevil.TryAdd(player.NetId, false);
			modSave.SoulHeart.TryAdd(player.NetId, 0);
		}

		ConsumableManager.EnsurePlayersInitialized(runState);
		PillSystemManager.EnsureRunMappingInitialized(runState);
		Log.Info("Initialized DealWithDevil state and SoulHeart value");

		BindSoulHeartPacketListener();
		BroadcastRunStateIfHost();

		if (NRun.Instance.EventRoom != null && runState.TotalFloor == 1)
		{
			NEventRoom eventRoom = NRun.Instance.EventRoom;
			EventModel eventModel = AccessTools.FieldRefAccess<NEventRoom, EventModel>(eventRoom, "_event");
			Log.Info($"Current floor: {runState.TotalFloor}");
			if (eventModel is not Neow)
			{
				return;
			}

			Log.Info("Start run.");
			// modSave is static and survives across runs: clear both dictionaries first so stale player IDs
			// from a previous multiplayer run cannot leave DealWithDevil=true or old SoulHeart entries behind.
			modSave.SoulHeart.Clear();
			modSave.DealWithDevil.Clear();
			foreach (Player freshPlayer in runState.Players)
			{
				modSave.SoulHeart[freshPlayer.NetId] = 0;
				modSave.DealWithDevil[freshPlayer.NetId] = false;
			}

			ConsumableManager.ResetForNewRun(runState);

			foreach (Player player in runState.Players)
			{
				if (modMetaData.EdenBlessingAvailable && modMetaData.EdenBlessingThisRun && LocalContext.IsMe(player))
				{
					RelicModel bonusRelic = RelicFactory.PullNextRelicFromBack(player, RelicRarity.Rare, _ => true);
					RelicModel obtainedBonus = RelicCmd.Obtain(bonusRelic.ToMutable(), player).Result;
					RunManager.Instance.RewardSynchronizer.SyncLocalObtainedRelic(obtainedBonus.ToMutable());
				}
			}

			modSave.DevilRateReduced = false;
			modSave.DevilRoomOpenRate = 100f;
			modSave.AngelRoomOpenRate = 0f;
			modSave.DevilRelicPool = BuildDevilPoolSnapshot();
			modSave.AngelRelicPool = BuildAngelPoolSnapshot();

			if (!_loadedFromSave)
			{
				TrinketManager.ResetForNewRun(runState);
				BombCmd.ResetForNewRun(runState);
			}

			BroadcastRunStateIfHost();
		}
		else if (modMetaData.EdenBlessingThisRun)
		{
			modMetaData.EdenBlessingThisRun = false;
			modMetaData.EdenBlessingAvailable = false;
			PersistMetaState();
		}

		TrinketManager.RestoreFromSave(runState);
		_loadedFromSave = false;
		NTopBarDevilAngelPatch.Refresh(force: true);
		NTopBarTrinketPatch.Refresh(force: true);
		NTopBarBombPatch.Refresh(playFeedback: false);
	}

	private static void BindSoulHeartPacketListener()
	{
		INetGameService? netService = RunManager.Instance?.NetService;
		if (netService == null || RegisteredNetServices.TryGetValue(netService, out _))
		{
			return;
		}

		try
		{
			netService.RegisterMessageHandler<RunSnapshotPacket>(ReceiveSoulHeartSnapshot);
			RegisteredNetServices.AddOrUpdate(netService, new object());
			Log.Info($"Registered RunSnapshotPacket handler for NetService ({netService.Type}).");
		}
		catch (Exception ex)
		{
			RegisteredNetServices.AddOrUpdate(netService, new object());
			Log.Warn($"RegisterMessageHandler<RunSnapshotPacket> note: {ex.Message}");
		}
	}

	internal static void ClearNetworkBindings()
	{
		// Per-instance registration is tracked weakly via RegisteredNetServices.
	}

	internal static void BroadcastRunStateIfHost()
	{
		INetGameService? netService = RunManager.Instance?.NetService;
		if (netService == null || netService.Type != NetGameType.Host || !netService.IsConnected)
		{
			return;
		}

		netService.SendMessage(new RunSnapshotPacket
		{
			ModSave = modSave
		});
		Log.Info($"Broadcast modSave snapshot to clients. SoulHeartCount={modSave.SoulHeart.Count}");
	}

	private static void ReceiveSoulHeartSnapshot(RunSnapshotPacket message, ulong senderId)
	{
		if (RunManager.Instance?.NetService?.Type != NetGameType.Client)
		{
			return;
		}

		bool preserveCombatLockstepState = _hasReceivedInitialSnapshot && CombatManager.Instance?.IsInProgress == true;
		Dictionary<ulong, int>? prevBombs = preserveCombatLockstepState ? modSave.Bombs : null;
		Dictionary<ulong, int>? prevSoulHearts = preserveCombatLockstepState ? modSave.SoulHeart : null;

		modSave = message.ModSave;
		modSave.EquippedTrinkets ??= new Dictionary<ulong, List<SerializableTrinketSlot>>();
		modSave.SwallowedTrinkets ??= new Dictionary<ulong, List<SerializableTrinketSlot>>();
		modSave.Bombs ??= new Dictionary<ulong, int>();
		modSave.CollectedSuitPieces ??= new Dictionary<ulong, List<string>>();

		if (preserveCombatLockstepState)
		{
			if (prevBombs != null)
			{
				modSave.Bombs = prevBombs;
			}
			if (prevSoulHearts != null)
			{
				modSave.SoulHeart = prevSoulHearts;
			}
		}

		ConsumableManager.OnSaveLoaded();
		Log.Info($"Received modSave snapshot from host. SoulHeartCount={modSave.SoulHeart.Count}, BombPlayers={modSave.Bombs.Count}, InCombatPreserved={preserveCombatLockstepState}");
		if (!preserveCombatLockstepState)
		{
			TrinketManager.RestoreFromSave(RunManager.Instance?.DebugOnlyGetState(), forceRehydrate: true);
		}
		_hasReceivedInitialSnapshot = true;
		_initialSnapshotTcs.TrySetResult(true);
		NTopBarDevilAngelPatch.Refresh(force: true);
		NTopBarTrinketPatch.Refresh(force: true);
		NTopBarBombPatch.Refresh(playFeedback: false);
	}

	public static List<ModelId> BuildDevilPoolSnapshot()
	{
		return
		[
			ModelDb.GetId<BrimstoneRelic>(),
			ModelDb.GetId<DeadCat>(),
			ModelDb.GetId<GuppysPaw>(),
			ModelDb.GetId<GuppysHead>(),
			ModelDb.GetId<GuppysCollar>(),
			ModelDb.GetId<GuppysHairball>(),
			ModelDb.GetId<RottenBaby>(),
			ModelDb.GetId<Damocles>(),
			ModelDb.GetId<Sulfur>(),
			ModelDb.GetId<BloodOath>(),
			ModelDb.GetId<MomsKnife>(),
			ModelDb.GetId<MagicSkin>(),
			ModelDb.GetId<VoidRelic>(),
			ModelDb.GetId<BookOfBelial>(),
			ModelDb.GetId<Necronomicon>(),
			ModelDb.GetId<Abaddon>(),
			ModelDb.GetId<TwistedPair>(),
			ModelDb.GetId<Pentagram>(),
			ModelDb.GetId<GoatHead>(),
			ModelDb.GetId<ThePact>(),
			ModelDb.GetId<WhoreOfBabylon>(),
			ModelDb.GetId<DeathsTouch>(),
			ModelDb.GetId<SatanicBible>(),
			ModelDb.GetId<LumpOfCoal>(),
			ModelDb.GetId<SpiritOfTheNight>(),
			ModelDb.GetId<CeremonialRobes>(),
			ModelDb.GetId<TheMark>(),
			ModelDb.GetId<MawOfTheVoid>(),
			ModelDb.GetId<DarkBum>(),
			ModelDb.GetId<ContractFromBelow>(),
			ModelDb.GetId<LordOfThePit>(),
			ModelDb.GetId<Incubus>(),
			ModelDb.GetId<Succubus>(),
			ModelDb.GetId<DarkMatter>(),
			ModelDb.GetId<RazorBlade>(),
			ModelDb.GetId<SacrificialDagger>(),
			ModelDb.GetId<Vengeance>(),
			ModelDb.GetId<OcularRift>(),
			ModelDb.GetId<SanguineBond>(),
			ModelDb.GetId<Abyss>()
		];
	}

	public static List<ModelId> BuildAngelPoolSnapshot()
	{
		return
		[
			ModelDb.GetId<TheBible>(),
			ModelDb.GetId<TheWafer>(),
			ModelDb.GetId<Habit>(),
			ModelDb.GetId<TheRelic>(),
			ModelDb.GetId<SacredHeart>(),
			ModelDb.GetId<HolyGrail>(),
			ModelDb.GetId<CrownOfLight>(),
			ModelDb.GetId<StarOfBethlehem>(),
			ModelDb.GetId<ImmaculateHeart>(),
			ModelDb.GetId<Godhead>(),
			ModelDb.GetId<Revelation>(),
			ModelDb.GetId<HolyMantle>(),
			ModelDb.GetId<Eucharist>(),
			ModelDb.GetId<SacredOrb>(),
			ModelDb.GetId<Genesis>(),
			ModelDb.GetId<TheStairway>(),
			ModelDb.GetId<Trisagion>(),
			ModelDb.GetId<SpiritSword>(),
			ModelDb.GetId<GuardianAngel>(),
			ModelDb.GetId<Censer>(),
			ModelDb.GetId<TrinityShield>(),
			ModelDb.GetId<Mitre>(),
			ModelDb.GetId<Rosary>(),
			ModelDb.GetId<DeadDove>(),
			ModelDb.GetId<CircleOfProtection>(),
			ModelDb.GetId<SwornProtector>(),
			ModelDb.GetId<SpearOfDestiny>(),
			ModelDb.GetId<BreathOfLife>(),
			ModelDb.GetId<UrnOfSouls>(),
			ModelDb.GetId<Seraphim>(),
			ModelDb.GetId<ActOfContrition>()
		];
	}
}
