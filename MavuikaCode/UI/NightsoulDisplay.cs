using System;
using System.Globalization;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Mavuika.MavuikaCode.UI;

/// <summary>
/// 夜魂显示：原神同款扁平描线风弧形羽翼分段充能条 + 火焰色「当前/上限」数字（20 点即直观过半），贴在人物右侧。
/// </summary>
public partial class NightsoulDisplay : HBoxContainer
{
    private const double FillBottomPct = 0.1375;
    private const double FillTopPct = 0.8917;
    private const double PivotNightsoul = 20.0;
    private const double PivotVisualFraction = 0.58;

    private static readonly Color EmptyNumberColor = new("c47d4a");
    private static readonly Color ActiveNumberColor = new("ffcf5c");
    private static readonly Color FullNumberColor = new("8ff7e8");
    private static readonly Color NumberOutlineColor = new("3a1608");

    private Player? _player;
    private bool _onlyShowWhenActive;
    private TextureProgressBar? _bar;
    private Label? _amount;
    private NCreature? _anchor;
    private double _displayedProgress;
    private int _colorState = -1;
    private bool _isHovered;
    private int _lastTipCurrent = -1;
    private int _lastTipMax = -1;
    private decimal _lastTipRate = -1m;

    public NightsoulDisplay Setup(Player player, bool onlyShowWhenActive = false)
    {
        _player = player;
        _onlyShowWhenActive = onlyShowWhenActive;
        MouseFilter = MouseFilterEnum.Stop;
        MouseEntered += OnMouseEntered;
        MouseExited += OnMouseExited;
        TreeExiting += HideHoverTip;
        AddThemeConstantOverride("separation", 6);

        _bar = new TextureProgressBar
        {
            TextureUnder = GD.Load<Texture2D>("res://Mavuika/images/ui/nightsoul_bar_bg.png"),
            TextureProgress = GD.Load<Texture2D>("res://Mavuika/images/ui/nightsoul_bar_fill.png"),
            TextureOver = GD.Load<Texture2D>("res://Mavuika/images/ui/nightsoul_bar_frame.png"),
            FillMode = (int)TextureProgressBar.FillModeEnum.BottomToTop,
            NinePatchStretch = true,
            MinValue = 0.0,
            MaxValue = 100.0,
            Step = 0.01,
            Value = 0.0,
            CustomMinimumSize = new Vector2(84f, 112f),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(_bar);

        _amount = new Label
        {
            Text = $"0/{MainFile.NightsoulMax}",
            VerticalAlignment = VerticalAlignment.Center,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _amount.AddThemeFontSizeOverride("font_size", 34);
        _amount.AddThemeColorOverride("font_outline_color", NumberOutlineColor);
        _amount.AddThemeConstantOverride("outline_size", 8);
        ApplyNumberColor(0);
        AddChild(_amount);

        var current = Nightsoul.Get(player);
        var max = Nightsoul.GetMax(player);
        _displayedProgress = ComputeTargetProgress(current, max);
        _bar.Value = _displayedProgress;
        _amount.Text = $"{current}/{max}";
        ApplyNumberColor(ResolveColorState(current, max));
        if (_onlyShowWhenActive)
        {
            Visible = current > 0;
        }

        return this;
    }

    public override void _Process(double delta)
    {
        if (_player is null || _bar is null || _amount is null)
        {
            return;
        }

        var current = Nightsoul.Get(_player);
        if (_onlyShowWhenActive)
        {
            var shouldShow = current > 0;
            if (Visible != shouldShow)
            {
                Visible = shouldShow;
                if (!shouldShow)
                {
                    _isHovered = false;
                    HideHoverTip();
                }
            }

            if (!shouldShow)
            {
                _displayedProgress = 0.0;
                return;
            }
        }

        var max = Nightsoul.GetMax(_player);
        _amount.Text = $"{current}/{max}";

        var target = ComputeTargetProgress(current, max);
        if (Math.Abs(target - _displayedProgress) < 0.05)
        {
            _displayedProgress = target;
        }
        else
        {
            var weight = Math.Clamp(delta * 12.0, 0.0, 1.0);
            _displayedProgress = Mathf.Lerp(_displayedProgress, target, weight);
        }

        _bar.Value = _displayedProgress;
        ApplyNumberColor(ResolveColorState(current, max));

        if (_isHovered && (current != _lastTipCurrent || max != _lastTipMax || NightsoulDamageHandler.GetBonusPerNightsoul(_player) != _lastTipRate))
        {
            ShowOrRefreshHoverTip(current, max);
        }

        // 贴到角色右侧。
        if (_anchor is null || !IsInstanceValid(_anchor))
        {
            _anchor = NCombatRoom.Instance?.CreatureNodes
                .FirstOrDefault(c => c.Entity.Player is not null && c.Entity.Player == _player);
        }

        if (_anchor is not null && IsInstanceValid(_anchor))
        {
            var anchorPoint = _anchor.VfxSpawnPosition;
            GlobalPosition = anchorPoint + new Vector2(128f, -92f);
        }
    }

    private void OnMouseEntered()
    {
        _isHovered = true;
        if (_player is not null)
        {
            ShowOrRefreshHoverTip(Nightsoul.Get(_player), Nightsoul.GetMax(_player));
        }
    }

    private void OnMouseExited()
    {
        _isHovered = false;
        HideHoverTip();
    }

    private void ShowOrRefreshHoverTip(int current, int max)
    {
        var rate = NightsoulDamageHandler.GetBonusPerNightsoul(_player);
        var decay = NightsoulDamageHandler.GetDecayPerTurn(_player);
        _lastTipCurrent = current;
        _lastTipMax = max;
        _lastTipRate = rate;

        NHoverTipSet.Remove(this);

        var isBlessed = current > 0;
        var perPct = rate * 100m;
        var totalPct = current * perPct;
        var perPctStr = perPct.ToString("0.#", CultureInfo.InvariantCulture);
        var totalPctStr = totalPct.ToString("0.#", CultureInfo.InvariantCulture);
        var lang = LocManager.Instance?.Language;
        var isChinese = lang is "zhs" or "zht";
        var isRussian = lang is "rus";
        var countText = isBlessed ? $"[gold]{current}/{max}[/gold]" : $"{current}/{max}";
        var statusText = isChinese
            ? (isBlessed ? "[green]夜魂加持中[/green]" : "未处于加持")
            : isRussian
                ? (isBlessed ? "[green]Благословение Ночного духа[/green]" : "Неактивно")
                : (isBlessed ? "[green]Nightsoul's Blessing Active[/green]" : "Inactive");
        var bonusText = isBlessed ? $"[gold]+{totalPctStr}%[/gold]" : "+0%";

        var desc = isChinese
            ? $"当前夜魂：{countText}\n" +
              $"加持状态：{statusText}\n" +
              $"攻击增伤：{bonusText}\n\n" +
              $"每点夜魂提高[gold]{perPctStr}%[/gold]攻击伤害\n" +
              $"回合结束失去[orange]{decay}[/orange]点夜魂"
            : isRussian
                ? $"Ночной дух: {countText}\n" +
                  $"Статус: {statusText}\n" +
                  $"Бонус к урону Атак: {bonusText}\n\n" +
                  $"Каждое очко Ночного духа усиливает урон Атак на [gold]{perPctStr}%[/gold]\n" +
                  $"В конце хода теряется [orange]{decay}[/orange] очк. Ночного духа"
                : $"Current Nightsoul: {countText}\n" +
                  $"Blessing: {statusText}\n" +
                  $"Attack Bonus: {bonusText}\n\n" +
                  $"Each Nightsoul increases Attack damage by [gold]{perPctStr}%[/gold]\n" +
                  $"Lose [orange]{decay}[/orange] Nightsoul at end of turn";

        var tip = new HoverTip(
            new LocString("static_hover_tips", "MAVUIKA_NIGHTSOUL.title"),
            desc,
            GD.Load<Texture2D>("res://Mavuika/images/ui/nightsoul_small.png"));

        NHoverTipSet.CreateAndShow(this, tip, HoverTipAlignment.Right);
    }

    private void HideHoverTip()
    {
        _lastTipCurrent = -1;
        _lastTipMax = -1;
        _lastTipRate = -1m;
        NHoverTipSet.Remove(this);
    }

    /// <summary>
    /// 非线性视觉充能映射：让 20 点夜魂就亮到约 58%（视觉明显过半），并准确对齐纹理内槽上下边界。
    /// </summary>
    private static double ComputeTargetProgress(int current, int max)
    {
        if (current <= 0 || max <= 0)
        {
            return 0.0;
        }

        if (current >= max)
        {
            return 100.0;
        }

        var ratio = Math.Clamp((double)current / max, 0.0, 1.0);
        var pivotRatio = Math.Clamp(PivotNightsoul / Math.Max(max, PivotNightsoul + 1.0), 0.05, 0.95);
        var exponent = Math.Log(PivotVisualFraction) / Math.Log(pivotRatio);
        var visualFraction = Math.Pow(ratio, exponent);

        var mapped = FillBottomPct + (FillTopPct - FillBottomPct) * visualFraction;
        return Math.Clamp(mapped * 100.0, 0.0, 100.0);
    }

    private static int ResolveColorState(int current, int max)
    {
        if (current <= 0)
        {
            return 0;
        }

        return max > 0 && current >= max ? 2 : 1;
    }

    private void ApplyNumberColor(int state)
    {
        if (_amount is null || _colorState == state)
        {
            return;
        }

        _colorState = state;
        var color = state switch
        {
            2 => FullNumberColor,
            1 => ActiveNumberColor,
            _ => EmptyNumberColor,
        };
        _amount.AddThemeColorOverride("font_color", color);
    }
}
