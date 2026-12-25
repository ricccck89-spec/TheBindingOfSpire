using System;
using System.Collections.Generic;
using System.IO;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Authentic Binding of Isaac pill/streak top-of-screen banner using the original
/// Repentance brush-stroke streak texture (effect_024_streak.png / ui_streak.anm2)
/// and original Upheaval Pro bitmap font (upheaval.fnt + upheaval_0.png).
/// </summary>
internal static class IsaacBannerOverlay
{
	private readonly struct GlyphInfo
	{
		public readonly int X;
		public readonly int Y;
		public readonly int Width;
		public readonly int Height;
		public readonly int XOffset;
		public readonly int YOffset;
		public readonly int XAdvance;

		public GlyphInfo(int x, int y, int w, int h, int xOff, int yOff, int xAdv)
		{
			X = x;
			Y = y;
			Width = w;
			Height = h;
			XOffset = xOff;
			YOffset = yOff;
			XAdvance = xAdv;
		}
	}

	private sealed class BitmapFontData
	{
		public int LineHeight;
		public int BaseLine;
		public readonly Dictionary<int, GlyphInfo> Glyphs = new Dictionary<int, GlyphInfo>();
	}

	private static BitmapFontData? _upheavalFont;
	private static bool _fontLoadAttempted;
	private static CanvasLayer? _activeLayer;
	private static Tween? _activeTween;
	private static int _generation;

	public static void Show(string? text, float holdSeconds = 2.2f)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || string.IsNullOrWhiteSpace(text))
		{
			return;
		}

		try
		{
			Node? host = (Node?)NRun.Instance?.GlobalUi ?? NGame.Instance;
			if (host == null || !GodotObject.IsInstanceValid(host))
			{
				return;
			}

			int myGen = ++_generation;
			DismissCurrentImmediate();

			Vector2 vp = host.GetViewport()?.GetVisibleRect().Size ?? new Vector2(1920f, 1080f);
			if (vp.X < 320f || vp.Y < 200f)
			{
				vp = new Vector2(1920f, 1080f);
			}

			CanvasLayer layer = new CanvasLayer
			{
				Name = "IsaacPillBannerOverlay",
				Layer = 115
			};
			host.AddChild(layer);
			_activeLayer = layer;

			Vector2 centerPos = new Vector2(vp.X * 0.5f, Mathf.Clamp(vp.Y * 0.175f, 150f, 215f));
			Node2D bannerRoot = new Node2D
			{
				Name = "StreakRoot",
				Position = centerPos + new Vector2(-850f, 0f),
				Scale = new Vector2(3.0f, 0.24f),
				Modulate = new Color(1f, 1f, 1f, 0.96f)
			};
			layer.AddChild(bannerRoot);

			Texture2D? streakTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_UI_STREAK);
			Texture2D? fontTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.FONT_UPHEAVAL_ATLAS);
			BitmapFontData? font = EnsureUpheavalFontLoaded();

			string cleanText = text.Trim();
			float textWidthPx = 680f;

			if (font != null && fontTex != null)
			{
				float baseScale = Mathf.Clamp(vp.Y / 1080f * 4.4f, 3.6f, 5.2f);
				float rawAdvance = MeasureBitmapTextWidth(font, cleanText);
				float maxTextWidth = vp.X * 0.78f;
				float textScale = (rawAdvance * baseScale > maxTextWidth && rawAdvance > 1f)
					? maxTextWidth / rawAdvance
					: baseScale;

				textWidthPx = rawAdvance * textScale;
				BuildBitmapTextSprites(bannerRoot, font, fontTex, cleanText, textScale, rawAdvance);
			}
			else
			{
				Label fallbackLabel = new Label
				{
					Text = cleanText,
					Position = new Vector2(-560f, -48f),
					Size = new Vector2(1120f, 96f),
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center,
					MouseFilter = Control.MouseFilterEnum.Ignore,
					ZIndex = 2
				};
				fallbackLabel.AddThemeColorOverride("font_color", Colors.White);
				fallbackLabel.AddThemeColorOverride("font_outline_color", Colors.Black);
				fallbackLabel.AddThemeConstantOverride("outline_size", 8);
				fallbackLabel.AddThemeFontSizeOverride("font_size", 72);
				bannerRoot.AddChild(fallbackLabel);
			}

			if (streakTex != null)
			{
				float streakScaleX = Mathf.Max(3.0f, (textWidthPx + 360f) / 340f);
				float streakScaleY = Mathf.Clamp(vp.Y / 1080f * 3.1f, 2.6f, 3.8f);
				Sprite2D streakBg = new Sprite2D
				{
					Name = "OriginalStreakBg",
					Texture = streakTex,
					RegionEnabled = true,
					RegionRect = new Rect2(0, 0, 400, 64),
					Centered = true,
					Position = Vector2.Zero,
					Scale = new Vector2(streakScaleX, streakScaleY),
					ZIndex = 0,
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest
				};
				bannerRoot.AddChild(streakBg);
				bannerRoot.MoveChild(streakBg, 0);
			}

			// ui_streak.anm2 TextIn -> TextStay -> TextOut (sequential Tween steps with .Parallel() siblings only)
			Tween tween = layer.CreateTween();
			_activeTween = tween;

			// Step 1: Slide in
			tween.TweenProperty(bannerRoot, "position", centerPos + new Vector2(60f, 0f), 0.08).SetEase(Tween.EaseType.Out);
			tween.Parallel().TweenProperty(bannerRoot, "scale", new Vector2(1.55f, 0.72f), 0.08);

			// Step 2: Overshoot bounce
			tween.TweenProperty(bannerRoot, "position", centerPos + new Vector2(-36f, 0f), 0.06);
			tween.Parallel().TweenProperty(bannerRoot, "scale", new Vector2(1.18f, 0.88f), 0.06);

			// Step 3: Settle bounce
			tween.TweenProperty(bannerRoot, "position", centerPos + new Vector2(8f, 0f), 0.06);
			tween.Parallel().TweenProperty(bannerRoot, "scale", new Vector2(0.96f, 1.05f), 0.06);

			// Step 4: Lock at center
			tween.TweenProperty(bannerRoot, "position", centerPos, 0.05);
			tween.Parallel().TweenProperty(bannerRoot, "scale", Vector2.One, 0.05);

			// Step 5: Stay cleanly on screen for >= 2 full seconds
			tween.TweenInterval(Math.Max(2.0, holdSeconds));

			// Step 6: Pre-exit pull
			tween.TweenProperty(bannerRoot, "position", centerPos + new Vector2(-20f, 0f), 0.08);
			tween.Parallel().TweenProperty(bannerRoot, "scale", new Vector2(0.95f, 1.08f), 0.08);

			// Step 7: Slide out right & fade
			tween.TweenProperty(bannerRoot, "position", centerPos + new Vector2(960f, 0f), 0.20).SetEase(Tween.EaseType.In);
			tween.Parallel().TweenProperty(bannerRoot, "scale", new Vector2(2.8f, 0.22f), 0.20);
			tween.Parallel().TweenProperty(bannerRoot, "modulate:a", 0f, 0.18);

			tween.Finished += () =>
			{
				if (GodotObject.IsInstanceValid(layer))
				{
					layer.QueueFree();
				}
				if (_generation == myGen)
				{
					_activeLayer = null;
					_activeTween = null;
				}
			};
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] IsaacBannerOverlay.Show failed: {ex.Message}");
		}
	}

	private static float MeasureBitmapTextWidth(BitmapFontData font, string text)
	{
		float width = 0f;
		foreach (char ch in text)
		{
			if (TryResolveGlyph(font, ch, out GlyphInfo g))
			{
				width += g.XAdvance;
			}
			else
			{
				width += 8f;
			}
		}
		return width;
	}

	private static void BuildBitmapTextSprites(
		Node2D parent,
		BitmapFontData font,
		Texture2D atlas,
		string text,
		float scale,
		float rawWidth)
	{
		float startX = -rawWidth * 0.5f * scale;
		float startY = -font.BaseLine * 0.60f * scale;
		float cursorX = 0f;

		foreach (char ch in text)
		{
			if (!TryResolveGlyph(font, ch, out GlyphInfo g))
			{
				cursorX += 8f;
				continue;
			}

			if (g.Width > 0 && g.Height > 0)
			{
				Rect2 region = new Rect2(g.X, g.Y, g.Width, g.Height);
				Vector2 pos = new Vector2(startX + (cursorX + g.XOffset) * scale, startY + g.YOffset * scale);

				Sprite2D shadow = new Sprite2D
				{
					Texture = atlas,
					RegionEnabled = true,
					RegionRect = region,
					Centered = false,
					Position = pos + new Vector2(3.5f, 3.5f),
					Scale = Vector2.One * scale,
					Modulate = new Color(0f, 0f, 0f, 0.85f),
					ZIndex = 1,
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest
				};
				parent.AddChild(shadow);

				Sprite2D glyph = new Sprite2D
				{
					Texture = atlas,
					RegionEnabled = true,
					RegionRect = region,
					Centered = false,
					Position = pos,
					Scale = Vector2.One * scale,
					Modulate = Colors.White,
					ZIndex = 2,
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest
				};
				parent.AddChild(glyph);
			}

			cursorX += g.XAdvance;
		}
	}

	private static bool TryResolveGlyph(BitmapFontData font, char ch, out GlyphInfo glyph)
	{
		if (font.Glyphs.TryGetValue(ch, out glyph))
		{
			return true;
		}
		char upper = char.ToUpperInvariant(ch);
		if (upper != ch && font.Glyphs.TryGetValue(upper, out glyph))
		{
			return true;
		}
		return false;
	}

	private static BitmapFontData? EnsureUpheavalFontLoaded()
	{
		if (_fontLoadAttempted)
		{
			return _upheavalFont;
		}
		_fontLoadAttempted = true;

		try
		{
			byte[]? bytes = EmbeddedAssetHelper.LoadEmbeddedBytes(AudioClipIds.FONT_UPHEAVAL_FNT);
			if (bytes == null || bytes.Length < 16 || bytes[0] != (byte)'B' || bytes[1] != (byte)'M' || bytes[2] != (byte)'F' || bytes[3] != 3)
			{
				Log.Warn("[IsaacPlugin] Upheaval font header invalid or missing.");
				return null;
			}

			BitmapFontData data = new BitmapFontData();
			using MemoryStream ms = new MemoryStream(bytes);
			using BinaryReader br = new BinaryReader(ms);
			ms.Position = 4;

			while (ms.Position + 5 <= ms.Length)
			{
				byte blockType = br.ReadByte();
				int blockSize = br.ReadInt32();
				long nextPos = ms.Position + blockSize;
				if (nextPos > ms.Length)
				{
					break;
				}

				if (blockType == 2 && blockSize >= 10)
				{
					data.LineHeight = br.ReadUInt16();
					data.BaseLine = br.ReadUInt16();
				}
				else if (blockType == 4)
				{
					int count = blockSize / 20;
					for (int i = 0; i < count; i++)
					{
						uint id = br.ReadUInt32();
						ushort x = br.ReadUInt16();
						ushort y = br.ReadUInt16();
						ushort w = br.ReadUInt16();
						ushort h = br.ReadUInt16();
						short xOff = br.ReadInt16();
						short yOff = br.ReadInt16();
						short xAdv = br.ReadInt16();
						br.ReadByte(); // page
						br.ReadByte(); // chnl
						data.Glyphs[(int)id] = new GlyphInfo(x, y, w, h, xOff, yOff, xAdv);
					}
				}

				ms.Position = nextPos;
			}

			_upheavalFont = data;
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] Failed to parse Upheaval BMFont: {ex.Message}");
		}

		return _upheavalFont;
	}

	private static void DismissCurrentImmediate()
	{
		try
		{
			if (_activeTween != null && GodotObject.IsInstanceValid(_activeTween))
			{
				_activeTween.Kill();
			}
		}
		catch
		{
		}
		_activeTween = null;

		if (_activeLayer != null && GodotObject.IsInstanceValid(_activeLayer))
		{
			_activeLayer.QueueFree();
		}
		_activeLayer = null;
	}
}
