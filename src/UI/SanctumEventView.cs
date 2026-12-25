using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Runs;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Pure C# custom event room for Devil Room and Angel Room (no .tscn dependency).
/// </summary>
public sealed class SanctumEventView : Control, ICustomEventNode, IScreenContext
{
	private readonly List<Player> _players = new();
	private readonly TextureRect _bgRect;
	private readonly SanctumStockView _inventory;
	private readonly SanctumActionButton _statueButton;
	private NProceedButton? _proceedButton;

	private EventModel? _eventModel;
	private IsaacDevilRoom? _devilEvent;
	private IsaacAngelRoom? _angelEvent;
	private int _musicVoiceIndex = -1;

	public Control? DefaultFocusedControl => null;
	public SanctumStockView Inventory => _inventory;
	public SanctumActionButton DevilButton => _statueButton;
	public static SanctumEventView? Instance { get; private set; }
	public IScreenContext CurrentScreenContext => this;

	public SanctumEventView()
	{
		Name = "IsaacDevilAngelEventRoom";
		SetAnchorsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Ignore;

		_bgRect = new TextureRect
		{
			Name = "RoomBackground",
			TextureFilter = TextureFilterEnum.Nearest,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			MouseFilter = MouseFilterEnum.Ignore
		};
		_bgRect.SetAnchorsPreset(LayoutPreset.FullRect);
		AddChild(_bgRect);

		_statueButton = new SanctumActionButton
		{
			AnchorLeft = 0.5f,
			AnchorRight = 0.5f,
			AnchorTop = 0f,
			AnchorBottom = 0f,
			OffsetLeft = -148f,
			OffsetRight = 148f,
			OffsetTop = 110f,
			OffsetBottom = 406f,
			PivotOffset = new Vector2(148f, 148f)
		};
		AddChild(_statueButton);

		_inventory = new SanctumStockView();
		AddChild(_inventory);

		Ready += OnRoomReady;
		TreeEntered += OnRoomEntered;
		TreeExiting += OnRoomExiting;
	}

	public void Initialize(EventModel eventModel)
	{
		_eventModel = eventModel;
		_devilEvent = eventModel as IsaacDevilRoom;
		_angelEvent = eventModel as IsaacAngelRoom;
		_players.Clear();
		if (eventModel.Owner?.RunState?.Players != null)
		{
			_players.AddRange(eventModel.Owner.RunState.Players);
		}
	}

	private void OnRoomReady()
	{
		bool isAngel = _angelEvent != null;

		_proceedButton = PreloadManager.Cache.GetScene("res://scenes/ui/proceed_button.tscn")
			.Instantiate<NProceedButton>(PackedScene.GenEditState.Disabled);
		AddChild(_proceedButton);
		_proceedButton.Connect(NClickableControl.SignalName.Released, Callable.From<NButton>(OnProceedClicked));
		_proceedButton.UpdateText(NProceedButton.ProceedLoc);
		_proceedButton.SetPulseState(isPulsing: false);
		_proceedButton.Enable();

		int styleIndex = ComputeRoomStyleIndex(isAngel);
		string prefix = isAngel ? "angel_room" : "devil_room";
		string bgPath = styleIndex == 0 ? $"res://BindingOfTheSpire/ui/{prefix}.png" : $"res://BindingOfTheSpire/ui/{prefix}_{styleIndex}.png";
		if (ResourceLoader.Exists(bgPath))
		{
			_bgRect.Texture = ResourceLoader.Load<Texture2D>(bgPath);
		}
		if (isAngel)
		{
			_statueButton.SetStatueTexture("res://BindingOfTheSpire/ui/angel_statue.png");
		}
		Player? me = _players.Count > 0 ? LocalContext.GetMe(_players) : null;
		_statueButton.IsLocalPlayerDead = me?.Creature.IsDead ?? false;
		_statueButton.Disable();

		Callable.From(() =>
		{
			if (!GodotObject.IsInstanceValid(_statueButton))
			{
				return;
			}
			Vector2 viewSize = GetViewportRect().Size;
			if (viewSize.X > 100f)
			{
				_statueButton.GlobalPosition = new Vector2(viewSize.X * 0.5f - _statueButton.Size.X * 0.5f, _statueButton.GlobalPosition.Y);
			}
		}).CallDeferred();

		if (isAngel && _angelEvent != null)
		{
			_inventory.Initialize(_angelEvent.Inventory);
		}
		else if (_devilEvent != null)
		{
			_inventory.Initialize(_devilEvent.Inventory);
		}
		_inventory.ShowDirectlyInRoom(styleIndex);

		NMapScreen.Instance?.SetTravelEnabled(enabled: true);
		NGame.Instance?.SetScreenShakeTarget(this);
		Instance = this;
	}

	private int ComputeRoomStyleIndex(bool isAngel)
	{
		if (_eventModel?.Owner?.RunState == null)
		{
			return 0;
		}
		RunState? rs = _eventModel.Owner.RunState as RunState;
		int seedHash = rs != null ? rs.Rng.StringSeed.GetHashCode() : 0;
		int raw = (_eventModel.Owner.RunState.TotalFloor * 31)
			^ (_eventModel.Owner.RunState.CurrentActIndex * 7)
			^ seedHash
			^ (isAngel ? 13 : 0);
		return Math.Abs(raw == int.MinValue ? 0 : raw) % 4;
	}

	private void OnRoomEntered()
	{
		ActiveScreenContext.Instance.Updated += OnActiveScreenUpdated;
		if (_angelEvent == null)
		{
			_musicVoiceIndex = AudioPlaybackService.Instance?.PlaySoundLoop("res://BindingOfTheSpire/audio/music/deal with the devil.ogg", 0.5f) ?? -1;
		}
	}

	private void OnRoomExiting()
	{
		if (Instance == this)
		{
			Instance = null;
		}
		NGame.Instance?.ClearScreenShakeTarget();
		ActiveScreenContext.Instance.Updated -= OnActiveScreenUpdated;
		if (_musicVoiceIndex >= 0)
		{
			AudioPlaybackService.Instance?.StopLoopSound(_musicVoiceIndex);
			_musicVoiceIndex = -1;
		}
	}

	private void OnActiveScreenUpdated()
	{
		if (_proceedButton == null || !GodotObject.IsInstanceValid(_proceedButton))
		{
			return;
		}
		if (ActiveScreenContext.Instance.IsCurrent(this))
		{
			if (!_proceedButton.IsEnabled)
			{
				_proceedButton.Enable();
			}
		}
		else
		{
			_proceedButton.Disable();
		}
	}

	private void OnProceedClicked(NButton _)
	{
		_proceedButton?.Disable();
		if (ConsumableHelpers.HasActiveSubEvent || IsaacJokerRoom.OpenedViaJoker)
		{
			IsaacJokerRoom.OpenedViaJoker = false;
			TaskHelper.RunSafely(ConsumableHelpers.ExitSubEventRoomAsync());
			return;
		}
		RunManager.Instance.ActChangeSynchronizer.SetLocalPlayerReady();
	}
}
