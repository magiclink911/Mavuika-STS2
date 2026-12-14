using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Mavuika.MavuikaCode.UI;

/// <summary>
/// 玛薇卡战斗动作序列帧资源库：
/// 从 res://Mavuika/images/charui/combat_anim/anim_manifest.json 读取全部 14 套动画元数据，
/// 按需或分帧预热解码 WebP 纹理并静态缓存，零卡顿且跨战斗复用。
/// </summary>
internal static class MavuikaAnimLibrary
{
    private const string AnimRoot = "res://Mavuika/images/charui/combat_anim";
    private const string ManifestPath = $"{AnimRoot}/anim_manifest.json";

    private static readonly string[] WarmupOrder =
    [
        "idle_normal",
        "idle_blessed",
        "attack_normal_punch",
        "attack_normal_kick",
        "attack_blessed_punch",
        "attack_blessed_kick",
        "cast_normal",
        "cast_blessed",
        "hit_normal",
        "hit_blessed",
        "heavy_attack_normal_uppercut",
        "heavy_attack_blessed_uppercut",
        "dead_normal",
        "revive_normal",
    ];

    internal sealed class ClipData
    {
        public required string Id { get; init; }
        public required float PivotX { get; init; }
        public required float PivotY { get; init; }
        public required float IdleReferenceHeight { get; init; }
        public required bool Loop { get; init; }
        public required bool HoldLastFrame { get; init; }
        public required string[] FramePaths { get; init; }
        public required float[] FrameDurationsMs { get; init; }
        public required Texture2D?[] Textures { get; init; }
        public required Godot.Image?[] DecodedImages { get; init; }
        public int FrameCount => FramePaths.Length;
    }

    private static readonly object ManifestLock = new();
    private static bool _initialized;
    private static Dictionary<string, ClipData>? _clips;
    private static readonly List<(string ClipId, int FrameIndex)> WarmQueue = [];
    private static readonly ConcurrentQueue<(string ClipId, int FrameIndex)> ReadyToUpload = new();
    private static int _bgWorkerStarted;

    /// <summary>仅解析动画索引（耗时 &lt; 2ms）并启动后台线程异步解码，绝不阻塞主线程。</summary>
    public static bool EnsureLoaded()
    {
        lock (ManifestLock)
        {
            if (!_initialized)
            {
                _initialized = true;
                LoadManifestLocked();
            }
        }

        if (_clips is not { Count: > 0 })
        {
            return false;
        }

        StartBackgroundPreload();
        // 仅同步兜底第 0 帧（< 4ms），保证首帧进战立即可见；其余 423 帧全部走后台线程异步解码
        GetFrame("idle_normal", 0, allowSyncDecode: true);
        return true;
    }

    /// <summary>可在选人界面提前调用：零阻塞解析索引并在后台静默解码全部 424 帧 WebP。</summary>
    public static void StartBackgroundPreload()
    {
        lock (ManifestLock)
        {
            if (!_initialized)
            {
                _initialized = true;
                LoadManifestLocked();
            }
        }

        if (_clips is not { Count: > 0 })
        {
            return;
        }

        if (Interlocked.CompareExchange(ref _bgWorkerStarted, 1, 0) != 0)
        {
            return;
        }

        var snapshot = WarmQueue.ToArray();
        Task.Run(() => DecodeWorkerLoop(snapshot));
    }

    private static void LoadManifestLocked()
    {
        try
        {
            if (!Godot.FileAccess.FileExists(ManifestPath))
            {
                MainFile.Logger.Info($"[Mavuika] combat anim manifest not found at {ManifestPath}, falling back to static sprite.");
                return;
            }

            var json = Godot.FileAccess.GetFileAsString(ManifestPath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return;
            }

            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("animations", out var animsEl) || animsEl.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            var parsed = new Dictionary<string, ClipData>(StringComparer.Ordinal);
            foreach (var prop in animsEl.EnumerateObject())
            {
                var id = prop.Name;
                var obj = prop.Value;
                if (!obj.TryGetProperty("frames", out var framesEl) || framesEl.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                var count = framesEl.GetArrayLength();
                if (count <= 0)
                {
                    continue;
                }

                var paths = new string[count];
                var durs = new float[count];
                var idx = 0;
                foreach (var fr in framesEl.EnumerateArray())
                {
                    var fileName = fr.GetProperty("file").GetString() ?? "";
                    paths[idx] = $"{AnimRoot}/{id}/{fileName}";
                    durs[idx] = MathF.Max(12f, (float)fr.GetProperty("duration_ms").GetDouble());
                    idx++;
                }

                parsed[id] = new ClipData
                {
                    Id = id,
                    PivotX = (float)obj.GetProperty("pivot_x").GetDouble(),
                    PivotY = (float)obj.GetProperty("pivot_y").GetDouble(),
                    IdleReferenceHeight = obj.TryGetProperty("idle_reference_height", out var refH)
                        ? (float)refH.GetDouble()
                        : 476f,
                    Loop = obj.TryGetProperty("loop", out var loopEl) && loopEl.GetBoolean(),
                    HoldLastFrame = obj.TryGetProperty("hold_last_frame", out var holdEl) && holdEl.GetBoolean(),
                    FramePaths = paths,
                    FrameDurationsMs = durs,
                    Textures = new Texture2D?[count],
                    DecodedImages = new Godot.Image?[count],
                };
            }

            if (parsed.Count == 0)
            {
                return;
            }

            _clips = parsed;
            WarmQueue.Clear();
            foreach (var id in WarmupOrder)
            {
                if (!parsed.TryGetValue(id, out var clip))
                {
                    continue;
                }

                for (var i = 0; i < clip.FrameCount; i++)
                {
                    WarmQueue.Add((id, i));
                }
            }

            MainFile.Logger.Info($"[Mavuika] loaded combat anim manifest: {parsed.Count} clips, {WarmQueue.Count} frames (async preload queued).");
        }
        catch (Exception e)
        {
            MainFile.Logger.Info($"[Mavuika] failed to load combat anim manifest: {e}");
            _clips = null;
        }
    }

    private static Godot.Image? DecodeImageCpu(string path)
    {
        try
        {
            if (!Godot.FileAccess.FileExists(path))
            {
                return null;
            }

            var bytes = Godot.FileAccess.GetFileAsBytes(path);
            if (bytes is null || bytes.Length == 0)
            {
                return null;
            }

            var img = new Godot.Image();
            var err = path.EndsWith(".webp", StringComparison.OrdinalIgnoreCase)
                ? img.LoadWebpFromBuffer(bytes)
                : img.LoadPngFromBuffer(bytes);
            if (err != Error.Ok)
            {
                img.Dispose();
                return null;
            }

            // 在后台线程完成耗时的透明边修正与 Mipmap 生成，主线程仅做毫秒级 GPU 纹理上传
            img.FixAlphaEdges();
            img.GenerateMipmaps();
            return img;
        }
        catch
        {
            return null;
        }
    }

    private static void DecodeWorkerLoop((string ClipId, int FrameIndex)[] queue)
    {
        try
        {
            foreach (var (clipId, frameIdx) in queue)
            {
                var clip = GetClip(clipId);
                if (clip is null || clip.Textures[frameIdx] is not null || Volatile.Read(ref clip.DecodedImages[frameIdx]) is not null)
                {
                    continue;
                }

                var img = DecodeImageCpu(clip.FramePaths[frameIdx]);
                if (img is null)
                {
                    continue;
                }

                if (Interlocked.CompareExchange(ref clip.DecodedImages[frameIdx], img, null) is not null)
                {
                    img.Dispose();
                    continue;
                }

                ReadyToUpload.Enqueue((clipId, frameIdx));
            }
        }
        catch (Exception e)
        {
            MainFile.Logger.Info($"[Mavuika] async combat anim worker error: {e.Message}");
        }
    }

    public static ClipData? GetClip(string clipId) =>
        _clips is not null && _clips.TryGetValue(clipId, out var clip) ? clip : null;

    /// <summary>
    /// 获取单帧 GPU 纹理：优先命中缓存，其次消耗后台已解码好的 CPU Image 毫秒级上传；
    /// 当 allowSyncDecode 为 false（如循环待机）且后台尚未解码到该帧时返回 null，绝不卡死主线程。
    /// </summary>
    public static Texture2D? GetFrame(string clipId, int frameIndex, bool allowSyncDecode = true)
    {
        var clip = GetClip(clipId);
        if (clip is null || clip.FrameCount == 0)
        {
            return null;
        }

        var idx = Math.Clamp(frameIndex, 0, clip.FrameCount - 1);
        var cached = clip.Textures[idx];
        if (cached is not null)
        {
            return cached;
        }

        var readyImg = Interlocked.Exchange(ref clip.DecodedImages[idx], null);
        if (readyImg is not null)
        {
            var tex = ImageTexture.CreateFromImage(readyImg);
            readyImg.Dispose();
            clip.Textures[idx] = tex;
            return tex;
        }

        if (!allowSyncDecode)
        {
            return null;
        }

        var syncImg = DecodeImageCpu(clip.FramePaths[idx]);
        if (syncImg is null)
        {
            return null;
        }

        var syncTex = ImageTexture.CreateFromImage(syncImg);
        syncImg.Dispose();
        clip.Textures[idx] = syncTex;
        return syncTex;
    }

    /// <summary>主线程限时分帧上传后台已解码好的纹理（默认每帧预算 ≤ 1.8ms），全程保持 60fps 零卡顿。</summary>
    public static void UploadReadyStep(double maxBudgetMs = 1.8, int maxUploads = 4)
    {
        if (ReadyToUpload.IsEmpty)
        {
            return;
        }

        var sw = Stopwatch.StartNew();
        var uploaded = 0;
        while (uploaded < maxUploads && sw.Elapsed.TotalMilliseconds < maxBudgetMs && ReadyToUpload.TryDequeue(out var item))
        {
            var clip = GetClip(item.ClipId);
            if (clip is null)
            {
                continue;
            }

            var img = Interlocked.Exchange(ref clip.DecodedImages[item.FrameIndex], null);
            if (img is null)
            {
                continue;
            }

            if (clip.Textures[item.FrameIndex] is null)
            {
                clip.Textures[item.FrameIndex] = ImageTexture.CreateFromImage(img);
                uploaded++;
            }

            img.Dispose();
        }
    }
}

/// <summary>
/// 玛薇卡战斗立绘视觉节点与 14 套序列帧动画状态机工厂：
/// 支持常规/夜魂双态呼吸待机、50/50 拳/踢随机普攻、重击升龙拳、全技能施法、受击、倒地跪姿定格与《还魂诗》起身复活，
/// 同时保留脚底彩焰光阵、背后气浪与上升火星微粒；若序列帧目录缺失则优雅退回静态双发色立绘。
/// </summary>
public static class MavuikaCombatVisuals
{
    private const string CombatSpritePath = "res://Mavuika/images/charui/mavuika_combat.png";
    private const string BlessedCombatSpritePath = "res://Mavuika/images/charui/mavuika_combat_blessed.png";
    internal const float DisplayHeight = 350f;

    public static NCreatureVisuals? Create()
    {
        try
        {
            var hasSeqAnims = MavuikaAnimLibrary.EnsureLoaded();
            Texture2D? fallbackTex = ResourceLoader.Exists(CombatSpritePath)
                ? GD.Load<Texture2D>(CombatSpritePath)
                : null;

            if (!hasSeqAnims && fallbackTex is null)
            {
                MainFile.Logger.Info($"[Mavuika] neither combat anim manifest nor fallback sprite found.");
                return null;
            }

            var texSize = fallbackTex?.GetSize() ?? new Vector2(475f, 680f);
            var safeHeight = MathF.Max(texSize.Y, 1f);
            var fallbackScale = DisplayHeight / safeHeight;
            var displayWidth = texSize.X * fallbackScale;

            var visualsRoot = new NCreatureVisuals { Name = "MavuikaVisuals" };

            // 1. %FormVfx（置于 index 0，保持与原版及 BaseLib NCreatureVisualsFactory 一致）
            var formVfx = new Control
            {
                Position = Vector2.Zero,
                Size = Vector2.Zero,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            AddUnique(visualsRoot, formVfx, "FormVfx");

            // 2. %Bounds（点击、描边与意图锚点参考框，底边中点在 (0, 0)）
            var boundsW = MathF.Max(displayWidth * 0.9f, 220f);
            var boundsH = DisplayHeight * 1.02f;
            var bounds = new Control
            {
                Size = new Vector2(boundsW, boundsH),
                Position = new Vector2(-boundsW * 0.5f, -boundsH),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            AddUnique(visualsRoot, bounds, "Bounds");

            // 3. %Visuals -> AnimPivot -> BackAura + BreathPivot -> Sprite + 前景立体火星
            var visualsNode = new Node2D { Position = Vector2.Zero };
            AddUnique(visualsRoot, visualsNode, "Visuals");

            var animPivot = new Node2D { Name = "AnimPivot", Position = Vector2.Zero };
            visualsNode.AddChild(animPivot);
            animPivot.Owner = visualsRoot;

            var backAura = new MavuikaCombatBackAura
            {
                Name = "CombatBackAura",
                ZIndex = -1,
            };
            animPivot.AddChild(backAura);
            backAura.Owner = visualsRoot;

            var breathPivot = new Node2D { Name = "BreathPivot", Position = Vector2.Zero };
            animPivot.AddChild(breathPivot);
            breathPivot.Owner = visualsRoot;

            var sprite = new Sprite2D
            {
                Name = "Sprite",
                Texture = fallbackTex,
                TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
                Centered = true,
                Offset = new Vector2(0f, -texSize.Y * 0.5f),
                Position = Vector2.Zero,
                Scale = Vector2.One * fallbackScale,
            };
            breathPivot.AddChild(sprite);
            sprite.Owner = visualsRoot;

            Sprite2D? blessedSprite = null;
            if (!hasSeqAnims && ResourceLoader.Exists(BlessedCombatSpritePath))
            {
                var blessedTex = GD.Load<Texture2D>(BlessedCombatSpritePath);
                if (blessedTex is not null)
                {
                    var blessedSize = blessedTex.GetSize();
                    blessedSprite = new Sprite2D
                    {
                        Name = "BlessedSprite",
                        Texture = blessedTex,
                        Centered = true,
                        Offset = new Vector2(0f, -blessedSize.Y * 0.5f),
                        Position = Vector2.Zero,
                        Scale = Vector2.One * fallbackScale,
                        Visible = false,
                        Modulate = new Color(1f, 1f, 1f, 0f),
                    };
                    breathPivot.AddChild(blessedSprite);
                    blessedSprite.Owner = visualsRoot;
                }
            }

            // 4. 关键 Marker2D 锚点
            var centerPos = new Marker2D { Position = new Vector2(0f, -DisplayHeight * 0.52f) };
            AddUnique(visualsRoot, centerPos, "CenterPos");

            var intentPos = new Marker2D { Position = new Vector2(0f, -DisplayHeight - 55f) };
            AddUnique(visualsRoot, intentPos, "IntentPos");

            var orbPos = new Marker2D { Position = new Vector2(0f, -DisplayHeight * 0.72f) };
            AddUnique(visualsRoot, orbPos, "OrbPos");

            var talkPos = new Marker2D { Position = new Vector2(displayWidth * 0.30f, -DisplayHeight * 0.85f) };
            AddUnique(visualsRoot, talkPos, "TalkPos");

            // 5. AnimationPlayer（供 BaseLib CustomAnimationPatch 自动转发 Attack / HeavyAttack / Cast / Hit / Dead / Revive）
            var animPlayer = BuildAnimationPlayer(hasSeqAnims);
            visualsRoot.AddChild(animPlayer);
            animPlayer.Owner = visualsRoot;

            // 6. 序列帧状态机 + 彩焰微粒星火控制节点
            var fxNode = new MavuikaCombatEffectNode
            {
                Name = "CombatFx",
                ZIndex = 2,
            };
            fxNode.Bind(visualsRoot, breathPivot, sprite, blessedSprite, animPlayer, displayWidth, DisplayHeight, hasSeqAnims);
            animPivot.AddChild(fxNode);
            fxNode.Owner = visualsRoot;

            backAura.Bind(visualsRoot, animPlayer, displayWidth, DisplayHeight, () => fxNode.IsDeadLocked);

            return visualsRoot;
        }
        catch (Exception e)
        {
            MainFile.Logger.Info($"[Mavuika] failed to create MavuikaCombatVisuals: {e}");
            return null;
        }
    }

    private static void AddUnique(Node ownerRoot, Node child, string name)
    {
        child.Name = name;
        ownerRoot.AddChild(child);
        child.Owner = ownerRoot;
        child.UniqueNameInOwner = true;
    }

    private static AnimationPlayer BuildAnimationPlayer(bool useSequenceAnims)
    {
        var player = new AnimationPlayer
        {
            Name = "AnimationPlayer",
            RootNode = new NodePath(".."),
        };

        var library = new AnimationLibrary();
        if (useSequenceAnims)
        {
            // 序列帧模式（v2 高帧实机节奏）：由 MavuikaCombatEffectNode 监听 AnimationStarted 驱动真实非均匀逐帧播放
            library.AddAnimation("Attack", CreateAnim(0.58f));
            library.AddAnimation("HeavyAttack", CreateAnim(0.66f));
            library.AddAnimation("Cast", CreateAnim(0.78f));
            library.AddAnimation("Hit", CreateAnim(0.48f));
            library.AddAnimation("Hurt", CreateAnim(0.48f));
            library.AddAnimation("Dead", CreateAnim(0.76f));
            library.AddAnimation("Die", CreateAnim(0.76f));
            library.AddAnimation("Revive", CreateAnim(0.95f));
            player.AddAnimationLibrary("", library);
            return player;
        }

        // 兜底静态模式：保留旧版轻量程序动画
        const string pathPos = "Visuals/AnimPivot:position";
        const string pathRot = "Visuals/AnimPivot:rotation";
        const string pathMod = "Visuals/AnimPivot:modulate";

        var attack = CreateAnim(0.36f);
        AddTrack(attack, pathPos,
            (0.00f, new Vector2(0f, 0f)),
            (0.06f, new Vector2(-12f, 2f)),
            (0.14f, new Vector2(54f, -6f)),
            (0.24f, new Vector2(20f, -2f)),
            (0.36f, new Vector2(0f, 0f)));
        AddTrack(attack, pathRot,
            (0.00f, 0f),
            (0.06f, -0.04f),
            (0.14f, 0.08f),
            (0.36f, 0f));
        AddTrack(attack, pathMod,
            (0.00f, Colors.White),
            (0.13f, new Color(1.24f, 1.08f, 0.90f, 1f)),
            (0.36f, Colors.White));
        library.AddAnimation("Attack", attack);
        library.AddAnimation("HeavyAttack", (Animation)attack.Duplicate());

        var cast = CreateAnim(0.42f);
        AddTrack(cast, pathPos,
            (0.00f, new Vector2(0f, 0f)),
            (0.15f, new Vector2(4f, -15f)),
            (0.30f, new Vector2(2f, -6f)),
            (0.42f, new Vector2(0f, 0f)));
        AddTrack(cast, pathRot,
            (0.00f, 0f),
            (0.15f, -0.03f),
            (0.42f, 0f));
        AddTrack(cast, pathMod,
            (0.00f, Colors.White),
            (0.16f, new Color(1.12f, 1.32f, 1.26f, 1f)),
            (0.42f, Colors.White));
        library.AddAnimation("Cast", cast);

        var hit = CreateAnim(0.30f);
        AddTrack(hit, pathPos,
            (0.00f, new Vector2(0f, 0f)),
            (0.05f, new Vector2(-22f, 0f)),
            (0.11f, new Vector2(8f, 0f)),
            (0.17f, new Vector2(-9f, 0f)),
            (0.30f, new Vector2(0f, 0f)));
        AddTrack(hit, pathRot,
            (0.00f, 0f),
            (0.06f, -0.05f),
            (0.14f, 0.03f),
            (0.30f, 0f));
        AddTrack(hit, pathMod,
            (0.00f, Colors.White),
            (0.06f, new Color(1.48f, 0.62f, 0.62f, 1f)),
            (0.30f, Colors.White));
        library.AddAnimation("Hit", hit);
        library.AddAnimation("Hurt", (Animation)hit.Duplicate());

        var dead = CreateAnim(0.85f);
        AddTrack(dead, pathPos,
            (0.00f, new Vector2(0f, 0f)),
            (0.25f, new Vector2(-12f, 10f)),
            (0.85f, new Vector2(-20f, 36f)));
        AddTrack(dead, pathRot,
            (0.00f, 0f),
            (0.30f, -0.08f),
            (0.85f, -0.15f));
        AddTrack(dead, pathMod,
            (0.00f, Colors.White),
            (0.35f, new Color(0.82f, 0.68f, 0.65f, 0.72f)),
            (0.85f, new Color(0.45f, 0.40f, 0.40f, 0.12f)));
        library.AddAnimation("Dead", dead);
        library.AddAnimation("Die", (Animation)dead.Duplicate());

        var revive = CreateAnim(0.40f);
        AddTrack(revive, pathPos,
            (0.00f, new Vector2(-14f, 20f)),
            (0.40f, new Vector2(0f, 0f)));
        AddTrack(revive, pathRot,
            (0.00f, -0.10f),
            (0.40f, 0f));
        AddTrack(revive, pathMod,
            (0.00f, new Color(0.55f, 0.50f, 0.50f, 0.35f)),
            (0.40f, Colors.White));
        library.AddAnimation("Revive", revive);

        player.AddAnimationLibrary("", library);
        return player;
    }

    private static Animation CreateAnim(float length) => new()
    {
        Length = length,
        LoopMode = Animation.LoopModeEnum.None,
    };

    private static void AddTrack<[MustBeVariant] T>(Animation anim, string propertyPath, params (float Time, T Value)[] keys)
        where T : notnull
    {
        var trackIdx = anim.AddTrack(Animation.TrackType.Value);
        anim.TrackSetPath(trackIdx, propertyPath);
        anim.ValueTrackSetUpdateMode(trackIdx, Animation.UpdateMode.Continuous);
        foreach (var (time, value) in keys)
        {
            anim.TrackInsertKey(trackIdx, time, Variant.From(value));
        }
    }

    internal static Player? ResolveOwnerPlayer(Node? visualsRoot, ref Player? cached)
    {
        if (cached is not null)
        {
            return cached;
        }

        var cur = visualsRoot;
        while (cur is not null)
        {
            if (cur is NCreature creature && creature.Entity?.Player is { } player)
            {
                cached = player;
                return player;
            }
            cur = cur.GetParent();
        }

        return null;
    }
}

/// <summary>
/// 自动分派玛薇卡的 HeavyAttack（大招/高费重击升龙拳）与全技能/能力 Cast（施法动作）。
/// </summary>
[HarmonyPatch]
internal static class MavuikaCombatAnimTriggersPatch
{
    private static bool IsHeavyAttackCard(CardModel card)
    {
        if (card is Cards.SunfallSlash
            or Cards.SunsFall
            or Cards.BlazingReckoning
            or Cards.FullThrottle
            or Cards.DeathbedBlaze
            or Cards.BurningSky
            or Cards.PrairieFire
            or Cards.BurnOut
            or Cards.TheNamedMoment
            or Cards.ScorchingSoul
            or Cards.StrongestName
            or Cards.FateWeaverStrike
            or Cards.SoulBurst
            or Cards.FlamestriderCharge
            or Cards.TailFlame)
        {
            return true;
        }

        return card.Type == CardType.Attack && card.EnergyCost.Canonical >= 2;
    }

    [HarmonyPatch(typeof(AttackCommand), nameof(AttackCommand.FromCard))]
    [HarmonyPostfix]
    private static void PromoteHeavyAttackAnim(CardModel card, AttackCommand __result)
    {
        if (card.Owner?.Character is not Character.Mavuika || !IsHeavyAttackCard(card))
        {
            return;
        }

        __result.WithAttackerAnim("HeavyAttack", card.Owner.Character.AttackAnimDelay);
    }

    /// <summary>
    /// 原版 CreatureCmd.TriggerAnim 仅对 "Attack"/"Cast"/"PowerUp" 播放角色 SFX，
    /// 此处补上 "HeavyAttack" 的攻击音效触发，避免 15+ 张重击升龙牌（及斩杀终结技）静音。
    /// </summary>
    [HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.TriggerAnim))]
    [HarmonyPrefix]
    private static void PlayHeavyAttackSfx(Creature creature, string triggerName)
    {
        if (creature.IsPlayer
            && !creature.IsDead
            && creature.Player?.Character is Character.Mavuika mavuika
            && triggerName.Equals("HeavyAttack", StringComparison.OrdinalIgnoreCase))
        {
            SfxCmd.Play(mavuika.AttackSfx);
        }
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.OnPlayWrapper))]
    [HarmonyPrefix]
    private static void TriggerSkillPowerCastAnim(CardModel __instance, bool isAutoPlay)
    {
        if (__instance.Owner?.Character is not Character.Mavuika mavuika)
        {
            return;
        }

        if (__instance.Type is not (CardType.Skill or CardType.Power))
        {
            return;
        }

        // 过载连续自动打出多张燃素时跳过重复打断，其余手打技能/能力均播施法动作与施法音效
        if (isAutoPlay && __instance is Cards.Phlogiston)
        {
            return;
        }

        SfxCmd.Play(mavuika.CastSfx);
        NCombatRoom.Instance?.GetCreatureNode(__instance.Owner.Creature)?.SetAnimationTrigger("Cast");
    }
}

/// <summary>
/// 人物背后与脚底的立体夜魂光环：脚下双色椭圆光环、旋转薄荷青流光弧、5 股摇曳彩焰气浪与进/退加持冲击环。
/// </summary>
public partial class MavuikaCombatBackAura : Node2D
{
    private static readonly Color CoralFlame = new("ff6824");
    private static readonly Color GoldFlame = new("ffd854");
    private static readonly Color CyanFlame = new("6cf7e3");

    private Node? _visualsRoot;
    private AnimationPlayer? _animPlayer;
    private Func<bool>? _isDeadProvider;
    private Player? _cachedPlayer;
    private float _width = 220f;
    private float _height = 350f;
    private float _time;
    private float _auraAlpha;
    private float _intensity;
    private float _enterShock;
    private float _exitFade;
    private int _prevNightsoul = -1;

    public void Bind(Node visualsRoot, AnimationPlayer animPlayer, float width, float height, Func<bool>? isDeadProvider = null)
    {
        _visualsRoot = visualsRoot;
        _animPlayer = animPlayer;
        _isDeadProvider = isDeadProvider;
        _width = MathF.Max(width, 180f);
        _height = height;
    }

    public override void _Process(double delta)
    {
        var dt = (float)delta;
        _time += dt;

        var isDead = (_isDeadProvider?.Invoke() ?? false)
            || (_animPlayer is not null
                && GodotObject.IsInstanceValid(_animPlayer)
                && _animPlayer.IsPlaying()
                && (_animPlayer.CurrentAnimation == "Dead" || _animPlayer.CurrentAnimation == "Die"));

        var player = MavuikaCombatVisuals.ResolveOwnerPlayer(_visualsRoot, ref _cachedPlayer);
        var current = player is null || isDead ? 0 : Nightsoul.Get(player);
        var max = player is null ? MainFile.NightsoulMax : Nightsoul.GetMax(player);

        if (_prevNightsoul <= 0 && current > 0)
        {
            _enterShock = 1.0f;
            _exitFade = 0f;
        }
        else if (_prevNightsoul > 0 && current <= 0)
        {
            _exitFade = 1.0f;
            _enterShock = 0f;
        }
        _prevNightsoul = current;

        _enterShock = Mathf.Max(0f, _enterShock - dt / 0.65f);
        _exitFade = Mathf.Max(0f, _exitFade - dt / 0.60f);

        var targetAlpha = current > 0 ? 1f : 0f;
        _auraAlpha = Mathf.Lerp(_auraAlpha, targetAlpha, Mathf.Clamp(dt * 8f, 0f, 1f));
        var targetInt = current > 0 ? Mathf.Lerp(0.48f, 1.0f, Mathf.Sqrt(Mathf.Clamp(current / MathF.Max(max, 20f), 0f, 1f))) : 0f;
        _intensity = Mathf.Lerp(_intensity, targetInt, Mathf.Clamp(dt * 6f, 0f, 1f));

        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_auraAlpha <= 0.01f && _enterShock <= 0.01f && _exitFade <= 0.01f)
        {
            return;
        }

        var rx = _width * 0.56f;
        var ry = 26f;

        if (_auraAlpha > 0.01f)
        {
            var pulse = 1f + 0.04f * Mathf.Sin(_time * 4.2f);
            var str = _auraAlpha * _intensity;

            // 1) 背后 5 股摇曳半透明立体彩焰气浪
            for (var i = 0; i < 5; i++)
            {
                var xRatio = (i - 2) * 0.42f;
                var baseX = xRatio * _width * 0.36f;
                var w = _width * (0.14f - MathF.Abs(xRatio) * 0.03f);
                var h = _height * (0.62f + 0.24f * str - MathF.Abs(xRatio) * 0.14f)
                    * (0.92f + 0.08f * Mathf.Sin(_time * 5.2f + i * 1.4f));
                var sway = Mathf.Sin(_time * 4.4f + i * 1.7f) * 18f;
                var col = i == 1 || i == 3 ? CyanFlame : (i == 2 ? GoldFlame : CoralFlame);
                var a = str * (i == 2 ? 0.22f : 0.16f);

                Vector2[] plume =
                [
                    new Vector2(baseX - w, -4f),
                    new Vector2(baseX - w * 0.45f + sway * 0.5f, -h * 0.55f),
                    new Vector2(baseX + sway, -h),
                    new Vector2(baseX + w * 0.45f + sway * 0.5f, -h * 0.55f),
                    new Vector2(baseX + w, -4f),
                ];
                DrawColoredPolygon(plume, new Color(col.R, col.G, col.B, a));
            }

            // 2) 脚底双色椭圆光阵
            DrawEllipseRing(Vector2.Zero, rx * pulse * 1.12f, ry * pulse * 1.12f,
                new Color(CoralFlame.R, CoralFlame.G, CoralFlame.B, 0.32f * str), 5f);
            DrawEllipseFill(Vector2.Zero, rx * pulse * 0.95f, ry * pulse * 0.95f,
                new Color(GoldFlame.R, GoldFlame.G, GoldFlame.B, 0.16f * str));
            DrawEllipseRing(Vector2.Zero, rx * pulse * 0.86f, ry * pulse * 0.86f,
                new Color(GoldFlame.R, GoldFlame.G, GoldFlame.B, 0.55f * str), 2.5f);

            // 3) 脚底绕圈旋转的两段薄荷青流光弧线
            DrawEllipseArc(Vector2.Zero, rx * pulse * 1.02f, ry * pulse * 1.02f,
                _time * 2.1f, _time * 2.1f + 1.45f,
                new Color(CyanFlame.R, CyanFlame.G, CyanFlame.B, 0.78f * str), 3.2f);
            DrawEllipseArc(Vector2.Zero, rx * pulse * 1.02f, ry * pulse * 1.02f,
                _time * 2.1f + Mathf.Pi, _time * 2.1f + Mathf.Pi + 1.45f,
                new Color(CyanFlame.R, CyanFlame.G, CyanFlame.B, 0.78f * str), 3.2f);
        }

        // 4) 进入加持：脚底向外扩散双色爆发光环
        if (_enterShock > 0.01f)
        {
            var prog = 1f - _enterShock;
            var s = 1f + prog * 1.35f;
            DrawEllipseRing(Vector2.Zero, rx * s, ry * s,
                new Color(CyanFlame.R, CyanFlame.G, CyanFlame.B, _enterShock * 0.85f), 5.5f * _enterShock + 1.5f);
            DrawEllipseRing(Vector2.Zero, rx * s * 0.82f, ry * s * 0.82f,
                new Color(GoldFlame.R, GoldFlame.G, GoldFlame.B, _enterShock * 0.80f), 4f * _enterShock + 1f);
        }

        // 5) 退出加持：脚底向内收缩熄灭暗环
        if (_exitFade > 0.01f)
        {
            var s = 0.35f + _exitFade * 0.85f;
            DrawEllipseRing(Vector2.Zero, rx * s, ry * s,
                new Color(CoralFlame.R, CoralFlame.G * 0.6f, CoralFlame.B * 0.5f, _exitFade * 0.72f), 4.0f);
        }
    }

    private void DrawEllipseFill(Vector2 center, float rx, float ry, Color col)
    {
        const int seg = 32;
        var pts = new Vector2[seg];
        for (var i = 0; i < seg; i++)
        {
            var a = i * Mathf.Tau / seg;
            pts[i] = center + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
        }
        DrawColoredPolygon(pts, col);
    }

    private void DrawEllipseRing(Vector2 center, float rx, float ry, Color col, float width)
    {
        const int seg = 36;
        var pts = new Vector2[seg + 1];
        for (var i = 0; i <= seg; i++)
        {
            var a = i * Mathf.Tau / seg;
            pts[i] = center + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
        }
        DrawPolyline(pts, col, width, true);
    }

    private void DrawEllipseArc(Vector2 center, float rx, float ry, float a0, float a1, Color col, float width)
    {
        const int seg = 16;
        var pts = new Vector2[seg + 1];
        for (var i = 0; i <= seg; i++)
        {
            var a = Mathf.Lerp(a0, a1, i / (float)seg);
            pts[i] = center + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
        }
        DrawPolyline(pts, col, width, true);
    }
}

/// <summary>
/// 驱动玛薇卡 14 套非均匀帧战斗动作状态机（兼静态兜底），并在身周绘制无拖尾的小巧彩焰微粒星火。
/// </summary>
public partial class MavuikaCombatEffectNode : Node2D
{
    private sealed class Ember
    {
        public Vector2 Pos;
        public Vector2 Vel;
        public float Age;
        public float Life;
        public float Size;
        public int Kind; // 0=橙, 1=金, 2=青, 3=余烬
    }

    private static readonly Color OrangeEmber = new("ff822e");
    private static readonly Color GoldEmber = new("ffe26c");
    private static readonly Color CyanEmber = new("6cf7e3");
    private static readonly Color CoreWhite = new("fff8dc");
    private static readonly Color DimEmber = new("b8381d");

    private Node? _visualsRoot;
    private Node2D? _breathPivot;
    private Sprite2D? _normalSprite;
    private Sprite2D? _blessedSprite;
    private AnimationPlayer? _animPlayer;
    private bool _useSequenceAnims;
    private float _spreadWidth = 220f;
    private float _spriteHeight = 350f;
    private float _time;
    private float _spawnAccum;
    private float _blessedAlpha;
    private float _hairIgniteFlash;
    private bool _initializedHairState;
    private int _prevNightsoul = -1;
    private Player? _cachedPlayer;

    // 序列帧播放器状态
    private MavuikaAnimLibrary.ClipData? _currentClip;
    private int _frameIndex;
    private float _frameElapsedMs;
    private bool _isPlayingIdle = true;
    private bool _isDeadLocked;

    private readonly List<Ember> _embers = new(48);
    private readonly RandomNumberGenerator _rng = new();

    public bool IsDeadLocked => _isDeadLocked;

    public void Bind(
        Node visualsRoot,
        Node2D breathPivot,
        Sprite2D normalSprite,
        Sprite2D? blessedSprite,
        AnimationPlayer animPlayer,
        float width,
        float height,
        bool useSequenceAnims)
    {
        _visualsRoot = visualsRoot;
        _breathPivot = breathPivot;
        _normalSprite = normalSprite;
        _blessedSprite = blessedSprite;
        _animPlayer = animPlayer;
        _useSequenceAnims = useSequenceAnims;
        _spreadWidth = MathF.Max(width, 180f);
        _spriteHeight = height;
        _rng.Randomize();

        if (_useSequenceAnims)
        {
            _animPlayer.AnimationStarted += OnAnimationTriggered;
            StartClip("idle_normal", isIdle: true, startFrame: 0);
        }
    }

    public override void _ExitTree()
    {
        if (_useSequenceAnims && _animPlayer is not null && GodotObject.IsInstanceValid(_animPlayer))
        {
            _animPlayer.AnimationStarted -= OnAnimationTriggered;
        }
    }

    private void OnAnimationTriggered(StringName animName)
    {
        if (!_useSequenceAnims)
        {
            return;
        }

        var name = animName.ToString();
        var isBlessed = IsCurrentlyBlessed();

        if (name.Equals("Dead", StringComparison.OrdinalIgnoreCase)
            || name.Equals("Die", StringComparison.OrdinalIgnoreCase))
        {
            _isDeadLocked = true;
            StartClip("dead_normal", isIdle: false, startFrame: 0);
            return;
        }

        if (name.Equals("Revive", StringComparison.OrdinalIgnoreCase))
        {
            _isDeadLocked = false;
            StartClip("revive_normal", isIdle: false, startFrame: 0);
            return;
        }

        if (_isDeadLocked)
        {
            return;
        }

        if (name.Equals("HeavyAttack", StringComparison.OrdinalIgnoreCase))
        {
            StartClip(isBlessed ? "heavy_attack_blessed_uppercut" : "heavy_attack_normal_uppercut", isIdle: false, startFrame: 0);
            return;
        }

        if (name.Equals("Attack", StringComparison.OrdinalIgnoreCase))
        {
            var useKick = _rng.Randf() < 0.5f;
            var clipId = isBlessed
                ? (useKick ? "attack_blessed_kick" : "attack_blessed_punch")
                : (useKick ? "attack_normal_kick" : "attack_normal_punch");
            StartClip(clipId, isIdle: false, startFrame: 0);
            return;
        }

        if (name.Equals("Cast", StringComparison.OrdinalIgnoreCase))
        {
            StartClip(isBlessed ? "cast_blessed" : "cast_normal", isIdle: false, startFrame: 0);
            return;
        }

        if (name.Equals("Hit", StringComparison.OrdinalIgnoreCase)
            || name.Equals("Hurt", StringComparison.OrdinalIgnoreCase))
        {
            StartClip(isBlessed ? "hit_blessed" : "hit_normal", isIdle: false, startFrame: 0);
        }
    }

    private bool IsCurrentlyBlessed()
    {
        if (_isDeadLocked)
        {
            return false;
        }

        var player = MavuikaCombatVisuals.ResolveOwnerPlayer(_visualsRoot, ref _cachedPlayer);
        return player is not null && Nightsoul.Get(player) > 0;
    }

    private void StartClip(string clipId, bool isIdle, int startFrame)
    {
        var clip = MavuikaAnimLibrary.GetClip(clipId);
        if (clip is null)
        {
            return;
        }

        _currentClip = clip;
        _isPlayingIdle = isIdle;
        _frameIndex = Math.Clamp(startFrame, 0, clip.FrameCount - 1);
        _frameElapsedMs = 0f;
        ApplyCurrentFrameToSprite();
    }

    private void ApplyCurrentFrameToSprite()
    {
        if (_currentClip is null || _normalSprite is null || !GodotObject.IsInstanceValid(_normalSprite))
        {
            return;
        }

        var allowSync = !_isPlayingIdle || _normalSprite.Texture is null;
        var tex = MavuikaAnimLibrary.GetFrame(_currentClip.Id, _frameIndex, allowSyncDecode: allowSync);
        if (tex is null)
        {
            return;
        }

        var scale = MavuikaCombatVisuals.DisplayHeight / MathF.Max(_currentClip.IdleReferenceHeight, 1f);
        _normalSprite.Visible = true;
        _normalSprite.Centered = false;
        _normalSprite.TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps;
        _normalSprite.Texture = tex;
        _normalSprite.Offset = new Vector2(-_currentClip.PivotX, -_currentClip.PivotY);
        _normalSprite.Position = Vector2.Zero;
        _normalSprite.Scale = Vector2.One * scale;
    }

    public override void _Process(double delta)
    {
        var dt = (float)delta;
        _time += dt;

        var isDeadAnim = _isDeadLocked
            || (_animPlayer is not null
                && GodotObject.IsInstanceValid(_animPlayer)
                && _animPlayer.IsPlaying()
                && (_animPlayer.CurrentAnimation == "Dead" || _animPlayer.CurrentAnimation == "Die"));

        var player = MavuikaCombatVisuals.ResolveOwnerPlayer(_visualsRoot, ref _cachedPlayer);
        var nightsoul = player is null || isDeadAnim ? 0 : Nightsoul.Get(player);

        if (!_initializedHairState)
        {
            _initializedHairState = true;
            if (nightsoul > 0 && !isDeadAnim)
            {
                _hairIgniteFlash = 0.7f;
            }
        }
        else if (_prevNightsoul <= 0 && nightsoul > 0 && !isDeadAnim)
        {
            _hairIgniteFlash = 1.0f;
        }

        _hairIgniteFlash = Mathf.Max(0f, _hairIgniteFlash - dt / 0.28f);
        var isBlessed = !isDeadAnim && nightsoul > 0;

        if (_useSequenceAnims)
        {
            // 主线程每帧最多花 1.8ms 上传后台已解码好的纹理，彻底根治首战掉帧卡顿
            MavuikaAnimLibrary.UploadReadyStep(maxBudgetMs: 1.8, maxUploads: 3);

            if (_breathPivot is not null && GodotObject.IsInstanceValid(_breathPivot))
            {
                _breathPivot.Scale = Vector2.One;
            }

            UpdateSequencePlayer(dt, isBlessed);

            if (_normalSprite is not null && GodotObject.IsInstanceValid(_normalSprite))
            {
                var flash = isBlessed ? _hairIgniteFlash : 0f;
                _normalSprite.Modulate = new Color(
                    1f + 0.26f * flash,
                    1f + 0.20f * flash,
                    1f + 0.12f * flash,
                    1f);
            }
        }
        else
        {
            UpdateStaticFallback(dt, isDeadAnim, isBlessed);
        }

        if (_prevNightsoul <= 0 && nightsoul > 0 && !isDeadAnim)
        {
            // 进入夜魂加持瞬间爆发 22 颗立体亮火星
            for (var i = 0; i < 22 && _embers.Count < 48; i++)
            {
                SpawnEmber(burst: true);
            }
        }
        else if (_prevNightsoul > 0 && nightsoul <= 0)
        {
            // 退出夜魂加持：残留火星转为暗橙缓缓下坠余烬
            foreach (var e in _embers)
            {
                e.Kind = 3;
                e.Vel = new Vector2(e.Vel.X * 0.4f, _rng.RandfRange(12f, 40f));
            }
        }
        _prevNightsoul = nightsoul;

        if (!isDeadAnim && nightsoul > 0)
        {
            var rate = Mathf.Lerp(10f, 24f, MathF.Min(nightsoul / 60f, 1f));
            _spawnAccum += dt * rate;
            while (_spawnAccum >= 1f && _embers.Count < 44)
            {
                _spawnAccum -= 1f;
                SpawnEmber(burst: false);
            }
        }

        for (var i = _embers.Count - 1; i >= 0; i--)
        {
            var e = _embers[i];
            e.Age += dt;
            if (e.Age >= e.Life)
            {
                _embers.RemoveAt(i);
                continue;
            }

            e.Pos += e.Vel * dt;
            e.Pos.X += Mathf.Sin(_time * 5.6f + i * 1.3f) * 20f * dt;
        }

        QueueRedraw();
    }

    private void UpdateSequencePlayer(float dt, bool isBlessed)
    {
        if (_currentClip is null)
        {
            StartClip(isBlessed ? "idle_blessed" : "idle_normal", isIdle: true, startFrame: 0);
            return;
        }

        // 待机时若夜魂状态切换，按当前呼吸相位无缝切换常规/燃火待机
        if (_isPlayingIdle && !_isDeadLocked)
        {
            var desiredIdle = isBlessed ? "idle_blessed" : "idle_normal";
            if (_currentClip.Id != desiredIdle)
            {
                var phase = _currentClip.FrameCount > 0 ? _frameIndex / (float)_currentClip.FrameCount : 0f;
                var nextClip = MavuikaAnimLibrary.GetClip(desiredIdle);
                var mappedFrame = nextClip is not null
                    ? Math.Clamp((int)MathF.Floor(phase * nextClip.FrameCount), 0, nextClip.FrameCount - 1)
                    : 0;
                StartClip(desiredIdle, isIdle: true, startFrame: mappedFrame);
                return;
            }
        }

        // 倒地定格到尾帧后锁定不再推进
        if (_currentClip.HoldLastFrame && _frameIndex >= _currentClip.FrameCount - 1)
        {
            return;
        }

        _frameElapsedMs += dt * 1000f;
        var changed = false;

        while (_currentClip is not null && _frameElapsedMs >= _currentClip.FrameDurationsMs[_frameIndex])
        {
            _frameElapsedMs -= _currentClip.FrameDurationsMs[_frameIndex];
            var nextIndex = _frameIndex + 1;

            if (nextIndex < _currentClip.FrameCount)
            {
                _frameIndex = nextIndex;
                changed = true;
            }
            else if (_currentClip.Loop)
            {
                _frameIndex = 0;
                changed = true;
            }
            else if (_currentClip.HoldLastFrame)
            {
                _frameIndex = _currentClip.FrameCount - 1;
                _frameElapsedMs = 0f;
                changed = true;
                break;
            }
            else
            {
                // 单次动作（Attack / HeavyAttack / Cast / Hit / Revive）播完回归对应形态待机
                StartClip(isBlessed ? "idle_blessed" : "idle_normal", isIdle: true, startFrame: 0);
                return;
            }
        }

        if (changed)
        {
            ApplyCurrentFrameToSprite();
        }
    }

    private void UpdateStaticFallback(float dt, bool isDeadAnim, bool isBlessed)
    {
        if (_breathPivot is not null && GodotObject.IsInstanceValid(_breathPivot))
        {
            if (isDeadAnim)
            {
                _breathPivot.Scale = Vector2.One;
            }
            else
            {
                var breath = Mathf.Sin(_time * 1.85f);
                _breathPivot.Scale = new Vector2(1f - 0.0035f * breath, 1f + 0.0065f * breath);
            }
        }

        var targetHairAlpha = isBlessed ? 1f : 0f;
        var hairRate = isBlessed ? 8.5f : 5.5f;
        _blessedAlpha = Mathf.Lerp(_blessedAlpha, targetHairAlpha, Mathf.Clamp(dt * hairRate, 0f, 1f));
        if (_blessedAlpha > 0.99f) _blessedAlpha = 1f;
        else if (_blessedAlpha < 0.01f) _blessedAlpha = 0f;

        if (_blessedSprite is not null && GodotObject.IsInstanceValid(_blessedSprite))
        {
            _blessedSprite.Visible = _blessedAlpha > 0.01f;
            _blessedSprite.Modulate = new Color(
                1f + 0.32f * _hairIgniteFlash,
                1f + 0.25f * _hairIgniteFlash,
                1f + 0.14f * _hairIgniteFlash,
                _blessedAlpha);
        }

        if (_normalSprite is not null && GodotObject.IsInstanceValid(_normalSprite))
        {
            var normalAlpha = _blessedAlpha >= 0.99f ? 0f : 1f;
            _normalSprite.Visible = normalAlpha > 0f;
            _normalSprite.Modulate = new Color(1f, 1f, 1f, normalAlpha);
        }
    }

    public override void _Draw()
    {
        foreach (var e in _embers)
        {
            var t = Mathf.Clamp(e.Age / e.Life, 0f, 1f);
            var fade = t < 0.16f ? t / 0.16f : 1f - (t - 0.16f) / 0.84f;
            var alpha = Mathf.Clamp(fade, 0f, 1f);
            if (alpha <= 0.02f)
            {
                continue;
            }

            var baseCol = e.Kind switch
            {
                1 => GoldEmber,
                2 => CyanEmber,
                3 => DimEmber,
                _ => OrangeEmber,
            };
            var s = e.Size * (1f - 0.30f * t);

            DrawCircle(e.Pos, s * 1.15f, new Color(baseCol.R, baseCol.G, baseCol.B, alpha * 0.24f));

            Vector2[] outer =
            [
                e.Pos + new Vector2(0f, -s * 1.05f),
                e.Pos + new Vector2(s * 0.85f, 0f),
                e.Pos + new Vector2(0f, s * 1.05f),
                e.Pos + new Vector2(-s * 0.85f, 0f),
            ];
            DrawColoredPolygon(outer, new Color(baseCol.R, baseCol.G, baseCol.B, alpha * 0.92f));

            if (e.Kind != 3)
            {
                DrawCircle(e.Pos, s * 0.36f, new Color(CoreWhite.R, CoreWhite.G, CoreWhite.B, alpha * 0.95f));
            }
        }
    }

    private void SpawnEmber(bool burst)
    {
        var halfW = _spreadWidth * (burst ? 0.56f : 0.48f);
        var spawnY = burst
            ? _rng.RandfRange(-_spriteHeight * 0.55f, 0f)
            : _rng.RandfRange(-_spriteHeight * 0.30f, -4f);
        var pos = new Vector2(_rng.RandfRange(-halfW, halfW), spawnY);
        var speedY = burst ? -_rng.RandfRange(85f, 155f) : -_rng.RandfRange(48f, 95f);

        _embers.Add(new Ember
        {
            Pos = pos,
            Vel = new Vector2(_rng.RandfRange(-28f, 34f), speedY),
            Age = 0f,
            Life = burst ? _rng.RandfRange(0.75f, 1.30f) : _rng.RandfRange(0.95f, 1.65f),
            Size = burst ? _rng.RandfRange(2.3f, 3.8f) : _rng.RandfRange(1.8f, 3.2f),
            Kind = _rng.Randf() < 0.36f ? 2 : (_rng.Randf() < 0.52f ? 1 : 0),
        });
    }
}
