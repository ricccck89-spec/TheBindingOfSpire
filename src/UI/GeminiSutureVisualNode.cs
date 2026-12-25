using System;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using BindingOfTheSpire.Monsters;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.UI;

public sealed class GeminiSutureVisualNode : Node2D
{
	public IsaacBossAnm2Actor Actor { get; }
	private readonly Line2D _cordOuter;
	private readonly Line2D _cordInner;
	private Control? _tetherTarget;
	private bool _severed;
	private bool _enraged;
	private double _enrageElapsed;

	public GeminiSutureVisualNode()
	{
		Name = "Visuals";
		TextureFilter = TextureFilterEnum.Nearest;
		Scale = new Vector2(4.6f, 4.6f);
		Position = new Vector2(0f, -90f);

		_cordOuter = new Line2D
		{
			Name = "UmbilicalCordOuter",
			Width = 4.2f,
			DefaultColor = new Color(0.55f, 0.12f, 0.18f, 0.98f),
			JointMode = Line2D.LineJointMode.Round,
			BeginCapMode = Line2D.LineCapMode.Round,
			EndCapMode = Line2D.LineCapMode.Round,
			ZIndex = -1,
			Visible = false
		};
		AddChild(_cordOuter);

		_cordInner = new Line2D
		{
			Name = "UmbilicalCordInner",
			Width = 2.0f,
			DefaultColor = new Color(0.92f, 0.42f, 0.48f, 0.98f),
			JointMode = Line2D.LineJointMode.Round,
			BeginCapMode = Line2D.LineCapMode.Round,
			EndCapMode = Line2D.LineCapMode.Round,
			ZIndex = -1,
			Visible = false
		};
		AddChild(_cordInner);

		Actor = new IsaacBossAnm2Actor("Main", "MainAnimationPlayer");
		AddChild(Actor);
		IsaacAnm2Loader.LoadAnimatedActor("res://BindingOfTheSpire/monsters/079.010_gemini_baby.xml", Actor, "MainAnimationPlayer");
		Actor.PlayAnim("Walk01");
		SetProcess(true);
	}

	public void BindTether(Control? target)
	{
		if (_severed)
		{
			return;
		}
		_tetherTarget = target;
	}

	public void SeverTether()
	{
		_severed = true;
		_tetherTarget = null;
		_cordOuter.Visible = false;
		_cordInner.Visible = false;
		_cordOuter.ClearPoints();
		_cordInner.ClearPoints();
	}

	public void SetEnragedVisual(bool enraged)
	{
		_enraged = enraged;
		if (enraged)
		{
			SeverTether();
			Scale = new Vector2(5.15f, 5.15f);
			Actor.Modulate = new Color(1.0f, 0.25f, 0.25f, 1.0f);
		}
		else
		{
			Scale = new Vector2(4.6f, 4.6f);
			Actor.Modulate = Colors.White;
		}
	}

	private void TryAutoBindContusion()
	{
		try
		{
			NCombatRoom? room = NCombatRoom.Instance;
			if (room == null)
			{
				return;
			}
			foreach (NCreature creatureNode in room.CreatureNodes)
			{
				if (creatureNode != null
					&& GodotObject.IsInstanceValid(creatureNode)
					&& creatureNode.Entity is { IsAlive: true, Monster: GeminiContusion })
				{
					_tetherTarget = creatureNode;
					return;
				}
			}
		}
		catch
		{
		}
	}

	public override void _Process(double delta)
	{
		if (_enraged)
		{
			_enrageElapsed += delta;
			float pulse = 0.5f + 0.5f * MathF.Sin((float)_enrageElapsed * 12f);
			Actor.Modulate = new Color(1.0f, 0.18f + 0.24f * pulse, 0.18f + 0.20f * pulse, 1.0f);
		}

		if (_severed)
		{
			return;
		}

		if (_tetherTarget == null || !GodotObject.IsInstanceValid(_tetherTarget))
		{
			TryAutoBindContusion();
		}

		if (_tetherTarget is NCreature nTwin && (nTwin.Entity == null || !nTwin.Entity.IsAlive))
		{
			SeverTether();
			return;
		}

		if (_tetherTarget == null || !GodotObject.IsInstanceValid(_tetherTarget))
		{
			_cordOuter.Visible = false;
			_cordInner.Visible = false;
			return;
		}

		Vector2 start = Vector2.Zero;
		Vector2 end = ToLocal(_tetherTarget.GlobalPosition + new Vector2(0f, -120f));
		Vector2 control = (start + end) * 0.5f + new Vector2(0f, 22f);

		const int segments = 10;
		Vector2[] pts = new Vector2[segments + 1];
		for (int i = 0; i <= segments; i++)
		{
			float t = i / (float)segments;
			float inv = 1f - t;
			pts[i] = (inv * inv * start) + (2f * inv * t * control) + (t * t * end);
		}

		_cordOuter.Points = pts;
		_cordInner.Points = pts;
		_cordOuter.Visible = true;
		_cordInner.Visible = true;
	}
}
