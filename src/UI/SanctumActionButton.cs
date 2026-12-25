using System;
using Godot;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Pure C# Devil/Angel statue display control centered at the top of the room.
/// </summary>
public sealed class SanctumActionButton : NButton
{
	public delegate void MerchantOpenedEventHandler(SanctumActionButton devilButton);

	public bool IsLocalPlayerDead { get; set; }

	public event MerchantOpenedEventHandler? MerchantOpened;

	private readonly TextureRect _statueRect;

	public SanctumActionButton()
	{
		Name = "DevilButton";
		TextureFilter = TextureFilterEnum.Nearest;
		MouseFilter = MouseFilterEnum.Ignore;

		_statueRect = new TextureRect
		{
			Name = "StatueTexture",
			TextureFilter = TextureFilterEnum.Nearest,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			MouseFilter = MouseFilterEnum.Ignore
		};
		_statueRect.SetAnchorsPreset(LayoutPreset.FullRect);
		if (ResourceLoader.Exists("res://BindingOfTheSpire/ui/satan.png"))
		{
			_statueRect.Texture = ResourceLoader.Load<Texture2D>("res://BindingOfTheSpire/ui/satan.png");
		}
		AddChild(_statueRect);
	}

	public void SetStatueTexture(string path)
	{
		if (ResourceLoader.Exists(path))
		{
			_statueRect.Texture = ResourceLoader.Load<Texture2D>(path);
		}
	}

	public override void _Ready()
	{
		ConnectSignals();
	}

	protected override void OnRelease()
	{
		if (!IsLocalPlayerDead)
		{
			MerchantOpened?.Invoke(this);
		}
	}
}
