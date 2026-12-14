using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;

namespace Mavuika.MavuikaCode.UI;

/// <summary>
/// 玛薇卡选人界面与多人读档等候界面背景挂载补丁：
/// 保留 PlaceholderCharacterModel 原生资源路径以防 PreloadManager 预加载报错，
/// 在选人界面（NCharacterSelectScreen）与多人续档等候界面（NMultiplayerLoadGameScreen）
/// 实际实例化角色背景后，将玛薇卡的铁甲占位背景无缝替换为纯 C# 动态海风大立绘。
/// </summary>
[HarmonyPatch]
internal static class MavuikaCharacterSelectBgPatch
{
    private static readonly FieldInfo? MultiplayerLoadLobbyField =
        AccessTools.Field(typeof(NMultiplayerLoadGameScreen), "_runLobby");

    [HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.SelectCharacter))]
    [HarmonyPostfix]
    private static void OnSelectCharacter(NCharacterSelectScreen __instance, CharacterModel characterModel)
    {
        TryReplaceBackground(__instance, characterModel);
    }

    [HarmonyPatch(typeof(NCharacterSelectScreen), "OnLocalCharacterChangedForRandom")]
    [HarmonyPostfix]
    private static void OnRandomCharacterChanged(NCharacterSelectScreen __instance, CharacterModel characterModel)
    {
        TryReplaceBackground(__instance, characterModel);
    }

    [HarmonyPatch(typeof(NMultiplayerLoadGameScreen), "AfterMultiplayerStarted")]
    [HarmonyPostfix]
    private static void OnMultiplayerLoadStarted(NMultiplayerLoadGameScreen __instance)
    {
        TryReplaceMultiplayerLoadBackground(__instance);
    }

    private static void TryReplaceBackground(NCharacterSelectScreen screen, CharacterModel characterModel)
    {
        if (characterModel is not Character.Mavuika)
        {
            return;
        }

        try
        {
            var bgContainer = screen.GetNodeOrNull<Control>("AnimatedBg");
            if (bgContainer is null || bgContainer.GetChildCount() == 0)
            {
                return;
            }

            ReplaceBackgroundContainer(bgContainer, characterModel);
        }
        catch (Exception e)
        {
            MainFile.Logger.Info($"[Mavuika] failed to attach custom character select background: {e}");
        }
    }

    private static void TryReplaceMultiplayerLoadBackground(NMultiplayerLoadGameScreen screen)
    {
        try
        {
            CharacterModel? localCharacter = null;
            if (MultiplayerLoadLobbyField?.GetValue(screen) is LoadRunLobby lobby)
            {
                var localPlayer = lobby.Run.Players.FirstOrDefault(p => p.NetId == lobby.NetService.NetId);
                if (localPlayer?.CharacterId is { } charId)
                {
                    localCharacter = ModelDb.GetById<CharacterModel>(charId);
                }
            }

            var bgContainer = screen.GetNodeOrNull<Control>("AnimatedBg");
            if (bgContainer is null)
            {
                return;
            }

            var mavuika = ModelDb.Character<Character.Mavuika>();
            var isMavuika = localCharacter is Character.Mavuika
                || (localCharacter is null && bgContainer.GetNodeOrNull<Node>($"{mavuika.Id.Entry}_bg") is not null);
            if (!isMavuika)
            {
                return;
            }

            ReplaceBackgroundContainer(bgContainer, localCharacter ?? mavuika);
        }
        catch (Exception e)
        {
            MainFile.Logger.Info($"[Mavuika] failed to attach multiplayer load background: {e}");
        }
    }

    private static void ReplaceBackgroundContainer(Control bgContainer, CharacterModel characterModel)
    {
        foreach (var child in bgContainer.GetChildren())
        {
            bgContainer.RemoveChild(child);
            child.QueueFree();
        }

        var customBg = new MavuikaCharacterSelectBg
        {
            Name = $"{characterModel.Id.Entry}_bg",
        };
        bgContainer.AddChild(customBg);
    }
}

/// <summary>
/// 玛薇卡选人界面的全屏动态背景（三层零黑屏叠加）：
/// Layer 0：1080p 首帧静态兜底图（与视频第 1 帧逐像素一致，切换无闪黑、异常无缝回退）；
/// Layer 1：Godot 4 原生 Ogg Theora (.ogv) 动态视频层（海风长发＋无损太阳瞳 5 秒无缝循环）；
/// Layer 2：前景暗霞护字过渡＋顺风飘散彩焰火星。
/// </summary>
public partial class MavuikaCharacterSelectBg : Control
{
    private const string BgPath = "res://Mavuika/images/charui/char_select_bg_mavuika.png";
    private const string LiveBgPath = "res://Mavuika/images/charui/char_select_bg_mavuika_live.ogv";
    private const float VideoAspect = 1920f / 1080f;

    private TextureRect? _artwork;
    private VideoStreamPlayer? _video;
    private MavuikaSelectOverlayNode? _overlay;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = false;

        // Layer 0: 静态首帧兜底壁纸（与视频第 1 帧逐像素一致，零黑屏过渡）
        var tex = GD.Load<Texture2D>(BgPath);
        if (tex is not null)
        {
            _artwork = new TextureRect
            {
                Name = "MavuikaSelectArtwork",
                Texture = tex,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            _artwork.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
            AddChild(_artwork);
        }
        else
        {
            MainFile.Logger.Info($"[Mavuika] select bg texture missing: {BgPath}");
        }

        // Layer 1: 原生动态 Ogg Theora 视频层
        TryAttachLiveVideo();

        // Layer 2: 前景氛围层（左侧暗霞渐变护字 + 顺风火星）
        _overlay = new MavuikaSelectOverlayNode
        {
            Name = "MavuikaSelectOverlay",
        };
        _overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
        AddChild(_overlay);

        // 选人界面提前启动 424 帧战斗序列帧后台静默解码，踏进首场战斗时直接零卡顿
        MavuikaAnimLibrary.StartBackgroundPreload();

        SyncToViewport();
    }

    private void TryAttachLiveVideo()
    {
        try
        {
            if (!ResourceLoader.Exists(LiveBgPath) && !Godot.FileAccess.FileExists(LiveBgPath))
            {
                MainFile.Logger.Info($"[Mavuika] live select bg video not found, falling back to static art: {LiveBgPath}");
                return;
            }

            VideoStream? stream = ResourceLoader.Exists(LiveBgPath)
                ? GD.Load<VideoStream>(LiveBgPath)
                : null;
            stream ??= new VideoStreamTheora { File = LiveBgPath };

            _video = new VideoStreamPlayer
            {
                Name = "MavuikaSelectLiveVideo",
                Stream = stream,
                Expand = true,
                Loop = true,
                Autoplay = true,
                VolumeDb = -80f,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            _video.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft);
            AddChild(_video);
            _video.Play();
        }
        catch (Exception e)
        {
            MainFile.Logger.Info($"[Mavuika] failed to start live select video, using static fallback: {e}");
            if (_video is not null && GodotObject.IsInstanceValid(_video))
            {
                _video.QueueFree();
                _video = null;
            }
        }
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree())
        {
            if (_video is not null && GodotObject.IsInstanceValid(_video) && _video.IsPlaying() && !_video.Paused)
            {
                _video.Paused = true;
            }

            return;
        }

        if (_video is not null && GodotObject.IsInstanceValid(_video) && _video.Paused)
        {
            _video.Paused = false;
        }

        MavuikaAnimLibrary.UploadReadyStep(maxBudgetMs: 1.8, maxUploads: 4);
        SyncToViewport();
    }

    public override void _ExitTree()
    {
        if (_video is not null && GodotObject.IsInstanceValid(_video))
        {
            _video.Stop();
            _video.Stream = null;
        }
    }

    private void SyncToViewport()
    {
        var vp = GetViewportRect().Size;
        if (vp.X <= 1f || vp.Y <= 1f)
        {
            vp = new Vector2(1920f, 1080f);
        }

        // 原版 AnimatedBg 自带 1.1x 放大，先在自身节点抵消父节点缩放，再按 1:1 真实视口定位完整露出腿部与全貌。
        var parentScale = (GetParent() as Control)?.Scale ?? Vector2.One;
        var invX = 1f / MathF.Max(0.1f, MathF.Abs(parentScale.X));
        var invY = 1f / MathF.Max(0.1f, MathF.Abs(parentScale.Y));
        Scale = new Vector2(invX, invY);
        Size = vp;
        GlobalPosition = Vector2.Zero;

        // 按 16:9 原片比例手算 KeepAspectCovered 覆盖矩形，让静态首帧与动态视频严格重合、防超宽屏变形或裁头。
        var vpAspect = vp.X / MathF.Max(1f, vp.Y);
        var coverSize = vpAspect >= VideoAspect
            ? new Vector2(vp.X, vp.X / VideoAspect)
            : new Vector2(vp.Y * VideoAspect, vp.Y);
        var coverPos = (vp - coverSize) * 0.5f;

        if (_artwork is not null && GodotObject.IsInstanceValid(_artwork))
        {
            _artwork.Position = coverPos;
            _artwork.Size = coverSize;
            _artwork.Scale = Vector2.One;
        }

        if (_video is not null && GodotObject.IsInstanceValid(_video))
        {
            _video.Position = coverPos;
            _video.Size = coverSize;
            _video.Scale = Vector2.One;
        }

        if (_overlay is not null && GodotObject.IsInstanceValid(_overlay))
        {
            _overlay.Position = Vector2.Zero;
            _overlay.Size = vp;
        }
    }
}

/// <summary>
/// 选人界面前景氛围层：左侧轻柔暗霞过渡衬托说明文字，并顺着海风向左上方飘散橙金与薄荷青彩焰火星。
/// </summary>
public partial class MavuikaSelectOverlayNode : Control
{
    private sealed class WindSpark
    {
        public Vector2 Pos;
        public Vector2 Vel;
        public float Age;
        public float Life;
        public float Size;
        public bool IsCyan;
    }

    private static readonly Color OrangeSpark = new("ff8b38");
    private static readonly Color GoldSpark = new("ffe26c");
    private static readonly Color CyanSpark = new("6cf7e3");

    private readonly List<WindSpark> _sparks = new(28);
    private readonly RandomNumberGenerator _rng = new();
    private float _time;
    private float _spawnAccum;
    private GradientTexture2D? _leftShadeTex;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _rng.Randomize();

        var grad = new Gradient();
        grad.SetColor(0, new Color(0.05f, 0.04f, 0.07f, 0.52f));
        grad.SetColor(1, new Color(0.05f, 0.04f, 0.07f, 0f));
        _leftShadeTex = new GradientTexture2D
        {
            Gradient = grad,
            Width = 128,
            Height = 4,
            FillFrom = Vector2.Zero,
            FillTo = new Vector2(1f, 0f),
        };

        for (var i = 0; i < 16; i++)
        {
            _sparks.Add(CreateSpark(initialRandomProgress: true));
        }
    }

    public override void _Process(double delta)
    {
        var dt = (float)delta;
        _time += dt;

        _spawnAccum += dt * 6.5f;
        while (_spawnAccum >= 1f && _sparks.Count < 24)
        {
            _spawnAccum -= 1f;
            _sparks.Add(CreateSpark(initialRandomProgress: false));
        }

        for (var i = _sparks.Count - 1; i >= 0; i--)
        {
            var s = _sparks[i];
            s.Age += dt;
            if (s.Age >= s.Life)
            {
                _sparks.RemoveAt(i);
                continue;
            }

            s.Pos += s.Vel * dt;
            s.Pos.Y += Mathf.Sin(_time * 2.8f + i * 0.9f) * 18f * dt;
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        var size = Size;
        if (size.X <= 1f || size.Y <= 1f)
        {
            return;
        }

        if (_leftShadeTex is not null)
        {
            DrawTextureRect(_leftShadeTex, new Rect2(0f, 0f, size.X * 0.38f, size.Y), false);
        }

        foreach (var s in _sparks)
        {
            var t = Mathf.Clamp(s.Age / s.Life, 0f, 1f);
            var fade = t < 0.18f ? t / 0.18f : 1f - (t - 0.18f) / 0.82f;
            var alpha = Mathf.Clamp(fade, 0f, 1f) * 0.82f;
            if (alpha <= 0.02f)
            {
                continue;
            }

            var baseCol = s.IsCyan ? CyanSpark : (s.Size > 6.2f ? GoldSpark : OrangeSpark);
            var r = s.Size * (1f - 0.35f * t);

            Vector2[] diamond =
            [
                s.Pos + new Vector2(0f, -r * 1.4f),
                s.Pos + new Vector2(r * 0.7f, 0f),
                s.Pos + new Vector2(0f, r * 1.4f),
                s.Pos + new Vector2(-r * 0.7f, 0f),
            ];
            DrawColoredPolygon(diamond, new Color(baseCol.R, baseCol.G, baseCol.B, alpha));
        }
    }

    private WindSpark CreateSpark(bool initialRandomProgress)
    {
        var w = Size.X > 10f ? Size.X : 1920f;
        var h = Size.Y > 10f ? Size.Y : 1080f;
        var life = _rng.RandfRange(2.4f, 4.2f);
        var spawnX = _rng.RandfRange(w * 0.35f, w * 0.96f);
        var spawnY = _rng.RandfRange(h * 0.25f, h * 0.95f);
        var vel = new Vector2(-_rng.RandfRange(85f, 165f), -_rng.RandfRange(35f, 85f));
        var age = initialRandomProgress ? _rng.RandfRange(0f, life * 0.8f) : 0f;

        return new WindSpark
        {
            Pos = new Vector2(spawnX, spawnY) + vel * age,
            Vel = vel,
            Age = age,
            Life = life,
            Size = _rng.RandfRange(3.8f, 7.6f),
            IsCyan = _rng.Randf() < 0.30f,
        };
    }
}
