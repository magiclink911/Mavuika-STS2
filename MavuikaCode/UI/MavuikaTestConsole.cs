using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using Mavuika.MavuikaCode.Cards;
using Mavuika.MavuikaCode.Character;
using Mavuika.MavuikaCode.Relics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Debug;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace Mavuika.MavuikaCode.UI;

[HarmonyPatch(typeof(NDevConsole), nameof(NDevConsole._Ready))]
internal static class MavuikaTestConsoleMountPatch
{
    [HarmonyPostfix]
    private static void Postfix()
    {
        MavuikaTestConsole.EnsureMounted();
    }
}

/// <summary>
/// 玛薇卡调试控制台（默认完全隐藏，仅按 F9 呼出 / 关闭，Esc 亦可关闭）：
/// 同步全部 105 张现役玛薇卡卡牌（含驰轮车/先古/联机/衍生筛选）、实时日志查看与一键打包、
/// 以及夜魂燃熄、自伤、流派、遗物、附魔与战斗动作序列帧实时调试功能。
/// </summary>
public partial class MavuikaTestConsole : CanvasLayer
{
    private const int TabCards = 0;
    private const int TabLogs = 1;
    private const int TabDebug = 2;

    private const int FilterMavuikaAll = 0;
    private const int FilterFlamestrider = 1;
    private const int FilterAncient = 2;
    private const int FilterMultiplayer = 3;
    private const int FilterTokens = 4;
    private const int FilterAttack = 5;
    private const int FilterSkill = 6;
    private const int FilterPower = 7;
    private const int FilterAllGame = 8;

    private const int LogFilterAll = 0;
    private const int LogFilterErrors = 1;
    private const int LogFilterMavuika = 2;

    private static readonly Color BgPanel = new("161114F2");
    private static readonly Color BgSubPanel = new("1F181CEB");
    private static readonly Color BgRow = new("251D22E0");
    private static readonly Color BorderGold = new("E5A93C");
    private static readonly Color BorderSubtle = new("5C4228");
    private static readonly Color AccentFlame = new("C84B24");
    private static readonly Color AccentFlameHover = new("E05E34");
    private static readonly Color BtnNormal = new("2A2126");
    private static readonly Color BtnHover = new("3A2D34");
    private static readonly Color TextMain = new("F7EFE7");
    private static readonly Color TextGold = new("F5CC70");
    private static readonly Color TextMuted = new("B8A89E");
    private static readonly Color TextOk = new("87E89E");
    private static readonly Color TextWarn = new("FFD07B");

    private static MavuikaTestConsole? _instance;

    private Control _root = null!;
    private ColorRect _backdrop = null!;
    private PanelContainer _window = null!;
    private Label _headerStateLabel = null!;
    private Label _statusLabel = null!;

    private readonly Button[] _tabButtons = new Button[3];
    private readonly Control[] _tabPanels = new Control[3];
    private int _activeTab = TabCards;

    // Tab 1: 卡牌入手
    private LineEdit _searchEdit = null!;
    private CheckBox _upgradeCheck = null!;
    private OptionButton _targetPileOption = null!;
    private readonly Button[] _cardFilterButtons = new Button[9];
    private VBoxContainer _cardListBox = null!;
    private Label _cardCountLabel = null!;
    private int _cardFilter = FilterMavuikaAll;

    // Tab 2: 日志工具
    private readonly Button[] _logFilterButtons = new Button[3];
    private TextEdit _logTextEdit = null!;
    private Label _logInfoLabel = null!;
    private int _logFilter = LogFilterAll;

    // Tab 3: 战斗调试
    private Label _debugInfoLabel = null!;

    public static void EnsureMounted()
    {
        if (_instance is not null && IsInstanceValid(_instance))
        {
            return;
        }

        var parent = NGame.Instance as Node;
        if (parent is null)
        {
            return;
        }

        var console = new MavuikaTestConsole
        {
            Name = "MavuikaTestConsole",
            Layer = 120,
            ProcessMode = ProcessModeEnum.Always,
        };
        _instance = console;
        parent.CallDeferred(Node.MethodName.AddChild, console);
    }

    public override void _Ready()
    {
        BuildUi();
        SetConsoleOpen(false);
        SetStatus("玛薇卡调试控制台已就绪（默认隐藏，按 F9 随时呼出 / Esc 关闭）。", isWarning: false);
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is not InputEventKey keyEvent || !keyEvent.Pressed || keyEvent.Echo)
        {
            return;
        }

        if (keyEvent.Keycode == Key.F9)
        {
            SetConsoleOpen(!_window.Visible);
            GetViewport().SetInputAsHandled();
        }
        else if (keyEvent.Keycode == Key.Escape && _window.Visible)
        {
            SetConsoleOpen(false);
            GetViewport().SetInputAsHandled();
        }
    }

    private void BuildUi()
    {
        _root = new Control
        {
            Name = "ConsoleRoot",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Theme = BuildConsoleTheme(),
        };
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);

        BuildMainWindow();
        SwitchTab(TabCards);
    }

    private static Theme BuildConsoleTheme()
    {
        var theme = new Theme();
        var regular = FontManager.GetSubstituteFont("zhs", FontType.Regular);
        var bold = FontManager.GetSubstituteFont("zhs", FontType.Bold);
        if (regular is not null)
        {
            theme.DefaultFont = regular;
            theme.SetFont("font", "Label", regular);
            theme.SetFont("font", "Button", regular);
            theme.SetFont("font", "CheckBox", regular);
            theme.SetFont("font", "LineEdit", regular);
            theme.SetFont("font", "OptionButton", regular);
            theme.SetFont("font", "TextEdit", regular);
        }

        if (bold is not null)
        {
            theme.SetFont("font", "HeaderLabel", bold);
        }

        theme.DefaultFontSize = 15;
        theme.SetColor("font_color", "Label", TextMain);
        theme.SetColor("font_color", "Button", TextMain);
        theme.SetColor("font_hover_color", "Button", TextGold);
        theme.SetColor("font_pressed_color", "Button", TextGold);
        theme.SetColor("font_color", "CheckBox", TextMain);
        theme.SetColor("font_color", "LineEdit", TextMain);
        theme.SetColor("font_placeholder_color", "LineEdit", TextMuted);
        theme.SetColor("font_color", "TextEdit", TextMain);
        theme.SetColor("font_readonly_color", "TextEdit", TextMain);

        return theme;
    }

    private static StyleBoxFlat MakeBox(Color bg, Color border, int borderWidth = 1, int radius = 6, int padH = 10, int padV = 6)
    {
        return new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = border,
            BorderWidthLeft = borderWidth,
            BorderWidthRight = borderWidth,
            BorderWidthTop = borderWidth,
            BorderWidthBottom = borderWidth,
            CornerRadiusTopLeft = radius,
            CornerRadiusTopRight = radius,
            CornerRadiusBottomLeft = radius,
            CornerRadiusBottomRight = radius,
            ContentMarginLeft = padH,
            ContentMarginRight = padH,
            ContentMarginTop = padV,
            ContentMarginBottom = padV,
        };
    }

    private static void StyleButton(Button btn, bool primary = false, bool active = false)
    {
        var bg = primary ? AccentFlame : (active ? new Color("472A1C") : BtnNormal);
        var hover = primary ? AccentFlameHover : (active ? new Color("5A3624") : BtnHover);
        var border = primary || active ? BorderGold : BorderSubtle;
        btn.AddThemeStyleboxOverride("normal", MakeBox(bg, border, 1, 6, 10, 5));
        btn.AddThemeStyleboxOverride("hover", MakeBox(hover, BorderGold, 1, 6, 10, 5));
        btn.AddThemeStyleboxOverride("pressed", MakeBox(hover, BorderGold, 2, 6, 10, 5));
        btn.AddThemeStyleboxOverride("focus", MakeBox(bg, BorderGold, 1, 6, 10, 5));
    }

    private void BuildMainWindow()
    {
        _backdrop = new ColorRect
        {
            Color = new Color(0f, 0f, 0f, 0.48f),
            MouseFilter = Control.MouseFilterEnum.Stop,
            Visible = false,
        };
        _backdrop.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _backdrop.GuiInput += ev =>
        {
            if (ev is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                SetConsoleOpen(false);
            }
        };
        _root.AddChild(_backdrop);

        _window = new PanelContainer
        {
            Visible = false,
            CustomMinimumSize = new Vector2(1020f, 670f),
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        _window.SetAnchorsPreset(Control.LayoutPreset.Center);
        _window.OffsetLeft = -510f;
        _window.OffsetRight = 510f;
        _window.OffsetTop = -335f;
        _window.OffsetBottom = 335f;
        _window.AddThemeStyleboxOverride("panel", MakeBox(BgPanel, BorderGold, 2, 10, 16, 14));
        _root.AddChild(_window);

        var outer = new VBoxContainer();
        outer.AddThemeConstantOverride("separation", 10);
        _window.AddChild(outer);

        // Header
        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 10);
        outer.AddChild(header);

        var titleLabel = new Label
        {
            Text = "玛薇卡调试控制台 [F9]",
        };
        titleLabel.AddThemeFontSizeOverride("font_size", 20);
        titleLabel.AddThemeColorOverride("font_color", TextGold);
        header.AddChild(titleLabel);

        _headerStateLabel = new Label
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            HorizontalAlignment = HorizontalAlignment.Left,
            ClipText = true,
        };
        _headerStateLabel.AddThemeFontSizeOverride("font_size", 14);
        _headerStateLabel.AddThemeColorOverride("font_color", TextMuted);
        header.AddChild(_headerStateLabel);

        var closeBtn = new Button
        {
            Text = "关闭 (F9 / Esc)",
            FocusMode = Control.FocusModeEnum.None,
        };
        StyleButton(closeBtn);
        closeBtn.Pressed += () => SetConsoleOpen(false);
        header.AddChild(closeBtn);

        // Tab Bar
        var tabBar = new HBoxContainer();
        tabBar.AddThemeConstantOverride("separation", 8);
        outer.AddChild(tabBar);

        string[] tabNames = ["卡牌入手", "日志工具", "战斗调试"];
        for (var i = 0; i < tabNames.Length; i++)
        {
            var idx = i;
            var btn = new Button
            {
                Text = tabNames[i],
                FocusMode = Control.FocusModeEnum.None,
                CustomMinimumSize = new Vector2(124f, 34f),
            };
            btn.Pressed += () => SwitchTab(idx);
            tabBar.AddChild(btn);
            _tabButtons[i] = btn;
        }

        // Content stack
        var bodyPanel = new PanelContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        bodyPanel.AddThemeStyleboxOverride("panel", MakeBox(BgSubPanel, BorderSubtle, 1, 8, 12, 12));
        outer.AddChild(bodyPanel);

        var stack = new Control
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        bodyPanel.AddChild(stack);

        _tabPanels[TabCards] = BuildCardsTab();
        _tabPanels[TabLogs] = BuildLogsTab();
        _tabPanels[TabDebug] = BuildDebugTab();
        foreach (var panel in _tabPanels)
        {
            panel.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            stack.AddChild(panel);
        }

        // Bottom Status Bar
        _statusLabel = new Label
        {
            Text = "",
            AutowrapMode = TextServer.AutowrapMode.Off,
            ClipText = true,
        };
        _statusLabel.AddThemeFontSizeOverride("font_size", 14);
        _statusLabel.AddThemeColorOverride("font_color", TextOk);
        outer.AddChild(_statusLabel);
    }

    private Control BuildCardsTab()
    {
        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 8);

        var topRow = new HBoxContainer();
        topRow.AddThemeConstantOverride("separation", 8);
        root.AddChild(topRow);

        _searchEdit = new LineEdit
        {
            PlaceholderText = "搜索中文牌名 / 英文名 / 词条（如：英杰、无尽赛道、急刹、甩尾、驰轮车、联机）",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            ClearButtonEnabled = true,
        };
        _searchEdit.AddThemeStyleboxOverride("normal", MakeBox(BgRow, BorderSubtle, 1, 6, 10, 6));
        _searchEdit.TextChanged += _ => RefreshCardList();
        topRow.AddChild(_searchEdit);

        _upgradeCheck = new CheckBox
        {
            Text = "升级版 (+)",
            FocusMode = Control.FocusModeEnum.None,
        };
        topRow.AddChild(_upgradeCheck);

        _targetPileOption = new OptionButton
        {
            CustomMinimumSize = new Vector2(186f, 32f),
            FocusMode = Control.FocusModeEnum.None,
        };
        _targetPileOption.AddItem("加入手牌 (战斗)", 0);
        _targetPileOption.AddItem("加入牌组 (永久)", 1);
        _targetPileOption.AddItem("放到抽牌堆顶 (战斗)", 2);
        _targetPileOption.AddItem("洗入抽牌堆 (战斗)", 3);
        _targetPileOption.AddItem("加入弃牌堆 (战斗)", 4);
        StyleButton(_targetPileOption);
        topRow.AddChild(_targetPileOption);

        var filterRow = new HBoxContainer();
        filterRow.AddThemeConstantOverride("separation", 5);
        root.AddChild(filterRow);

        string[] filterNames = ["玛薇卡全卡", "驰轮车", "先古", "联机", "衍生物", "攻击", "技能", "能力", "全游戏"];
        for (var i = 0; i < filterNames.Length; i++)
        {
            var idx = i;
            var btn = new Button
            {
                Text = filterNames[i],
                FocusMode = Control.FocusModeEnum.None,
            };
            btn.AddThemeFontSizeOverride("font_size", 13);
            btn.Pressed += () =>
            {
                _cardFilter = idx;
                UpdateCardFilterStyles();
                RefreshCardList();
            };
            filterRow.AddChild(btn);
            _cardFilterButtons[i] = btn;
        }

        _cardCountLabel = new Label
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _cardCountLabel.AddThemeFontSizeOverride("font_size", 13);
        _cardCountLabel.AddThemeColorOverride("font_color", TextMuted);
        filterRow.AddChild(_cardCountLabel);

        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        root.AddChild(scroll);

        _cardListBox = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        _cardListBox.AddThemeConstantOverride("separation", 4);
        scroll.AddChild(_cardListBox);

        UpdateCardFilterStyles();
        return root;
    }

    private Control BuildLogsTab()
    {
        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 8);

        var actionRow = new HBoxContainer();
        actionRow.AddThemeConstantOverride("separation", 8);
        root.AddChild(actionRow);

        var zipDesktopBtn = new Button
        {
            Text = "一键打包日志到桌面",
            FocusMode = Control.FocusModeEnum.None,
        };
        StyleButton(zipDesktopBtn, primary: true);
        zipDesktopBtn.Pressed += PackageLogsToDesktop;
        actionRow.AddChild(zipDesktopBtn);

        var openFolderBtn = new Button
        {
            Text = "复制日志路径",
            FocusMode = Control.FocusModeEnum.None,
        };
        StyleButton(openFolderBtn);
        openFolderBtn.Pressed += CopyLogsFolderPath;
        actionRow.AddChild(openFolderBtn);

        var copyErrBtn = new Button
        {
            Text = "复制最新报错",
            FocusMode = Control.FocusModeEnum.None,
        };
        StyleButton(copyErrBtn);
        copyErrBtn.Pressed += CopyLatestErrors;
        actionRow.AddChild(copyErrBtn);

        var openDesktopBtn = new Button
        {
            Text = "复制桌面路径",
            FocusMode = Control.FocusModeEnum.None,
        };
        StyleButton(openDesktopBtn);
        openDesktopBtn.Pressed += () =>
        {
            var desktop = System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory);
            DisplayServer.ClipboardSet(desktop);
            SetStatus($"已复制桌面路径到剪贴板：{desktop}");
        };
        actionRow.AddChild(openDesktopBtn);

        var filterRow = new HBoxContainer();
        filterRow.AddThemeConstantOverride("separation", 6);
        root.AddChild(filterRow);

        string[] logFilterNames = ["全部", "仅报错与异常", "仅 Mavuika"];
        for (var i = 0; i < logFilterNames.Length; i++)
        {
            var idx = i;
            var btn = new Button
            {
                Text = logFilterNames[i],
                FocusMode = Control.FocusModeEnum.None,
            };
            btn.Pressed += () =>
            {
                _logFilter = idx;
                UpdateLogFilterStyles();
                RefreshLogPreview();
            };
            filterRow.AddChild(btn);
            _logFilterButtons[i] = btn;
        }

        var refreshBtn = new Button
        {
            Text = "刷新日志",
            FocusMode = Control.FocusModeEnum.None,
        };
        StyleButton(refreshBtn);
        refreshBtn.Pressed += RefreshLogPreview;
        filterRow.AddChild(refreshBtn);

        _logInfoLabel = new Label
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _logInfoLabel.AddThemeFontSizeOverride("font_size", 13);
        _logInfoLabel.AddThemeColorOverride("font_color", TextMuted);
        filterRow.AddChild(_logInfoLabel);

        _logTextEdit = new TextEdit
        {
            Editable = false,
            WrapMode = TextEdit.LineWrappingMode.Boundary,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        _logTextEdit.AddThemeStyleboxOverride("normal", MakeBox(new Color("0F0C0EEB"), BorderSubtle, 1, 6, 8, 8));
        _logTextEdit.AddThemeStyleboxOverride("read_only", MakeBox(new Color("0F0C0EEB"), BorderSubtle, 1, 6, 8, 8));
        _logTextEdit.AddThemeFontSizeOverride("font_size", 13);
        root.AddChild(_logTextEdit);

        UpdateLogFilterStyles();
        return root;
    }

    private Control BuildDebugTab()
    {
        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };

        var root = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        root.AddThemeConstantOverride("separation", 10);
        scroll.AddChild(root);

        var infoPanel = new PanelContainer();
        infoPanel.AddThemeStyleboxOverride("panel", MakeBox(BgRow, BorderSubtle, 1, 6, 10, 8));
        root.AddChild(infoPanel);

        _debugInfoLabel = new Label
        {
            Text = "当前状态：未进入对局",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        _debugInfoLabel.AddThemeFontSizeOverride("font_size", 14);
        _debugInfoLabel.AddThemeColorOverride("font_color", TextGold);
        infoPanel.AddChild(_debugInfoLabel);

        AddDebugSection(root, "夜魂与燃熄调试（战斗中）",
        [
            ("夜魂 +5", () => DebugGainNightsoul(5)),
            ("夜魂 +20", () => DebugGainNightsoul(20)),
            ("夜魂拉满", DebugFillNightsoul),
            ("夜魂清零（熄火）", DebugClearNightsoul),
            ("一键燃火→熄火", DebugCycleIgniteExtinguish),
        ]);

        AddDebugSection(root, "能量、抽牌与炙魂自伤（战斗中）",
        [
            ("能量 +3", () => DebugGainEnergy(3)),
            ("抽 3 张牌", () => DebugDrawCards(3)),
            ("自伤 -4 血", () => DebugSelfDamage(4)),
            ("自伤 -10 血", () => DebugSelfDamage(10)),
            ("压至半血（测死境）", DebugDropToHalfHp),
            ("回满血", DebugHealFull),
            ("+50 格挡", () => DebugGainBlock(50)),
        ]);

        AddDebugSection(root, "玛薇卡流派快捷测试（战斗中）",
        [
            ("+1 燃素入手", () => DebugAddPhlogistonToHand(upgraded: false)),
            ("+1 燃素+入手", () => DebugAddPhlogistonToHand(upgraded: true)),
            ("+3 燃素入牌库", () => DebugAddPhlogistonToDraw(3, upgraded: false)),
            ("+5 力量", () => DebugGainStrength(5)),
            ("最强之名永久力量 +1", () => DebugAddStrongestNameStrength(1)),
            ("清空手牌", DebugDiscardHand),
        ]);

        AddDebugSection(root, "快捷获取玛薇卡遗物（局内）",
        [
            ("神之心·火", () => DebugObtainRelic<HeartOfFire>("神之心·火")),
            ("燃烧的神之心·火", () => DebugObtainRelic<BurningHeartOfFire>("燃烧的神之心·火")),
            ("焚耀千阳", () => DebugObtainRelic<ThousandBlazingSuns>("焚耀千阳")),
        ]);

        AddDebugSection(root, "手牌快捷附魔（战斗中）",
        [
            ("手牌附魔「腐化」(×1.5)", () => DebugEnchantHand<Corrupted>("腐化", 1m)),
            ("手牌附魔「灵巧」(+2格挡)", () => DebugEnchantHand<Nimble>("灵巧", 2m)),
            ("清除手牌附魔", DebugClearHandEnchantments),
        ]);

        AddDebugSection(root, "角色战斗动作预览（战斗中 · 自动收起窗口）",
        [
            ("普攻 (拳/脚)", () => DebugTriggerAnim("Attack", "普攻")),
            ("重击 (升龙)", () => DebugTriggerAnim("HeavyAttack", "重击")),
            ("施法", () => DebugTriggerAnim("Cast", "施法")),
            ("受击", () => DebugTriggerAnim("Hit", "受击")),
            ("倒地", () => DebugTriggerAnim("Dead", "倒地")),
            ("还魂诗起身", () => DebugTriggerAnim("Revive", "还魂诗起身")),
        ]);

        return scroll;
    }

    private static void AddDebugSection(VBoxContainer parent, string title, (string Label, Action Handler)[] actions)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 5);
        parent.AddChild(box);

        var lbl = new Label { Text = title };
        lbl.AddThemeFontSizeOverride("font_size", 14);
        lbl.AddThemeColorOverride("font_color", TextGold);
        box.AddChild(lbl);

        var row = new HFlowContainer();
        row.AddThemeConstantOverride("h_separation", 8);
        row.AddThemeConstantOverride("v_separation", 6);
        box.AddChild(row);

        foreach (var (text, handler) in actions)
        {
            var btn = new Button
            {
                Text = text,
                FocusMode = Control.FocusModeEnum.None,
            };
            btn.AddThemeFontSizeOverride("font_size", 13);
            StyleButton(btn);
            btn.Pressed += handler;
            row.AddChild(btn);
        }
    }

    private void SetConsoleOpen(bool open)
    {
        _backdrop.Visible = open;
        _window.Visible = open;
        if (!open)
        {
            return;
        }

        RefreshHeaderState();
        if (_activeTab == TabCards)
        {
            RefreshCardList();
            _searchEdit.GrabFocus();
        }
        else if (_activeTab == TabLogs)
        {
            RefreshLogPreview();
        }
        else
        {
            RefreshDebugInfo();
        }
    }

    private void SwitchTab(int tabIndex)
    {
        _activeTab = tabIndex;
        for (var i = 0; i < _tabButtons.Length; i++)
        {
            StyleButton(_tabButtons[i], primary: false, active: i == tabIndex);
            _tabPanels[i].Visible = i == tabIndex;
        }

        if (!_window.Visible)
        {
            return;
        }

        RefreshHeaderState();
        if (tabIndex == TabCards)
        {
            RefreshCardList();
        }
        else if (tabIndex == TabLogs)
        {
            RefreshLogPreview();
        }
        else
        {
            RefreshDebugInfo();
        }
    }

    private void UpdateCardFilterStyles()
    {
        for (var i = 0; i < _cardFilterButtons.Length; i++)
        {
            StyleButton(_cardFilterButtons[i], primary: false, active: i == _cardFilter);
        }
    }

    private void UpdateLogFilterStyles()
    {
        for (var i = 0; i < _logFilterButtons.Length; i++)
        {
            StyleButton(_logFilterButtons[i], primary: false, active: i == _logFilter);
        }
    }

    private void SetStatus(string message, bool isWarning = false)
    {
        _statusLabel.Text = $"[{DateTime.Now:HH:mm:ss}] {message}";
        _statusLabel.AddThemeColorOverride("font_color", isWarning ? TextWarn : TextOk);
    }

    private static Player? GetLocalPlayer()
    {
        if (!RunManager.Instance.IsInProgress)
        {
            return null;
        }

        var runState = RunManager.Instance.DebugOnlyGetState();
        if (runState is null)
        {
            return null;
        }

        try
        {
            return LocalContext.GetMe(runState) ?? runState.Players.FirstOrDefault();
        }
        catch
        {
            return runState.Players.FirstOrDefault();
        }
    }

    private void RefreshHeaderState()
    {
        var player = GetLocalPlayer();
        if (player is null)
        {
            _headerStateLabel.Text = "当前状态：主界面 / 未在对局中";
            return;
        }

        var floor = player.RunState?.TotalFloor ?? 0;
        var inCombat = CombatManager.Instance.IsInProgress;
        var nightsoul = inCombat ? $" | 夜魂 {Nightsoul.Get(player)}/{Nightsoul.GetMax(player)}" : "";
        _headerStateLabel.Text = $"角色：{player.Character.GetType().Name} | 第 {floor} 层 | {(inCombat ? "战斗中" : "非战斗")}{nightsoul}";
    }

    private void RefreshCardList()
    {
        foreach (Node child in _cardListBox.GetChildren())
        {
            child.QueueFree();
        }

        var query = _searchEdit.Text.Trim();
        var cards = ModelDb.AllCards
            .Where(MatchesCardFilter)
            .Where(c => MatchesCardQuery(c, query))
            .OrderBy(c => c is MavuikaCard ? 0 : 1)
            .ThenBy(c => (int)c.Rarity)
            .ThenBy(c => c.Title, StringComparer.CurrentCulture)
            .ToList();

        const int maxShown = 160;
        var shown = cards.Take(maxShown).ToList();
        _cardCountLabel.Text = cards.Count > maxShown
            ? $"显示前 {maxShown} / 共 {cards.Count} 张"
            : $"共 {cards.Count} 张";

        foreach (var card in shown)
        {
            _cardListBox.AddChild(BuildCardRow(card));
        }
    }

    private bool MatchesCardFilter(CardModel card)
    {
        var isMavuika = card is MavuikaCard
                        || card.Pool is MavuikaCardPool
                        || card.Id.Entry.StartsWith("MAVUIKA-", StringComparison.OrdinalIgnoreCase);

        return _cardFilter switch
        {
            FilterMavuikaAll => isMavuika,
            FilterFlamestrider => isMavuika && card.Keywords.Contains(MavuikaKeywords.Flamestrider),
            FilterAncient => isMavuika && card.Rarity == CardRarity.Ancient,
            FilterMultiplayer => isMavuika && card.MultiplayerConstraint == CardMultiplayerConstraint.MultiplayerOnly,
            FilterTokens => isMavuika && card.Rarity == CardRarity.Token,
            FilterAttack => isMavuika && card.Type == CardType.Attack,
            FilterSkill => isMavuika && card.Type == CardType.Skill,
            FilterPower => isMavuika && card.Type == CardType.Power,
            _ => true,
        };
    }

    private static string BuildCardTags(CardModel card)
    {
        var tags = new List<string>(4);
        if (card.Keywords.Contains(MavuikaKeywords.Flamestrider)) tags.Add("驰轮车");
        if (card.Keywords.Contains(CardKeyword.Exhaust)) tags.Add("消耗");
        if (card.Keywords.Contains(CardKeyword.Innate)) tags.Add("固有");
        if (card.Keywords.Contains(CardKeyword.Retain)) tags.Add("保留");
        if (card.Keywords.Contains(CardKeyword.Ethereal)) tags.Add("虚无");
        if (card.MultiplayerConstraint == CardMultiplayerConstraint.MultiplayerOnly) tags.Add("联机");
        return tags.Count > 0 ? $"[{string.Join("·", tags)}]" : "";
    }

    private static bool MatchesCardQuery(CardModel card, string query)
    {
        if (string.IsNullOrEmpty(query))
        {
            return true;
        }

        return card.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
               || card.GetType().Name.Contains(query, StringComparison.OrdinalIgnoreCase)
               || card.Id.Entry.Contains(query, StringComparison.OrdinalIgnoreCase)
               || BuildCardTags(card).Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private Control BuildCardRow(CardModel card)
    {
        var rowPanel = new PanelContainer();
        rowPanel.AddThemeStyleboxOverride("panel", MakeBox(BgRow, BorderSubtle, 1, 5, 10, 5));

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        rowPanel.AddChild(row);

        var titleColor = card.Rarity switch
        {
            CardRarity.Rare => new Color("FFD166"),
            CardRarity.Uncommon => new Color("74C0FC"),
            CardRarity.Ancient => new Color("FF9F43"),
            CardRarity.Token => new Color("C0B8B2"),
            CardRarity.Curse or CardRarity.Status => new Color("D68FD6"),
            _ => TextMain,
        };

        var titleLbl = new Label
        {
            Text = card.Title,
            CustomMinimumSize = new Vector2(168f, 0f),
            VerticalAlignment = VerticalAlignment.Center,
        };
        titleLbl.AddThemeColorOverride("font_color", titleColor);
        row.AddChild(titleLbl);

        var costText = card.EnergyCost.CostsX ? "X 费" : $"{card.EnergyCost.Canonical} 费";
        var typeText = card.Type switch
        {
            CardType.Attack => "攻击",
            CardType.Skill => "技能",
            CardType.Power => "能力",
            CardType.Status => "状态",
            CardType.Curse => "诅咒",
            _ => card.Type.ToString(),
        };
        var rarityText = card.Rarity switch
        {
            CardRarity.Basic => "基础",
            CardRarity.Common => "普通",
            CardRarity.Uncommon => "罕见",
            CardRarity.Rare => "稀有",
            CardRarity.Ancient => "先古",
            CardRarity.Token => "衍生",
            CardRarity.Curse => "诅咒",
            CardRarity.Status => "状态",
            _ => card.Rarity.ToString(),
        };

        var tags = BuildCardTags(card);
        var metaLbl = new Label
        {
            Text = string.IsNullOrEmpty(tags)
                ? $"{costText} · {rarityText} · {typeText}"
                : $"{costText} · {rarityText} · {typeText} {tags}",
            CustomMinimumSize = new Vector2(260f, 0f),
            VerticalAlignment = VerticalAlignment.Center,
            ClipText = true,
        };
        metaLbl.AddThemeColorOverride("font_color", TextMuted);
        metaLbl.AddThemeFontSizeOverride("font_size", 13);
        row.AddChild(metaLbl);

        var idLbl = new Label
        {
            Text = card.Id.Entry,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
            ClipText = true,
        };
        idLbl.AddThemeColorOverride("font_color", new Color("8C7E76"));
        idLbl.AddThemeFontSizeOverride("font_size", 12);
        row.AddChild(idLbl);

        var giveBtn = new Button
        {
            Text = "入手",
            CustomMinimumSize = new Vector2(78f, 28f),
            FocusMode = Control.FocusModeEnum.None,
        };
        StyleButton(giveBtn, primary: true);
        giveBtn.Pressed += () => GiveCard(card);
        row.AddChild(giveBtn);

        return rowPanel;
    }

    private void GiveCard(CardModel canonicalCard)
    {
        var player = GetLocalPlayer();
        if (player is null)
        {
            SetStatus("请先进入一局游戏再入手卡牌哦。", isWarning: true);
            return;
        }

        var targetIdx = _targetPileOption.Selected;
        var upgrade = _upgradeCheck.ButtonPressed;

        try
        {
            if (targetIdx == 1)
            {
                var runState = RunManager.Instance.DebugOnlyGetState();
                if (runState is null)
                {
                    SetStatus("当前无法获取局内存档状态。", isWarning: true);
                    return;
                }

                var card = runState.CreateCard(canonicalCard, player);
                if (upgrade && card.IsUpgradable)
                {
                    CardCmd.Upgrade(card);
                }

                TaskHelper.RunSafely(CardPileCmd.Add(card, PileType.Deck));
                SetStatus($"已将「{card.Title}」加入永久牌组。");
                return;
            }

            if (!CombatManager.Instance.IsInProgress)
            {
                SetStatus("目前不在战斗中，可以切换到「加入牌组 (永久)」后再入手。", isWarning: true);
                return;
            }

            var combatState = CombatManager.Instance.DebugOnlyGetState();
            if (combatState is null)
            {
                SetStatus("无法获取当前战斗状态。", isWarning: true);
                return;
            }

            if (targetIdx == 0)
            {
                var hand = PileType.Hand.GetPile(player);
                if (hand.Cards.Count >= CardPile.MaxCardsInHand)
                {
                    SetStatus($"手牌已满（{hand.Cards.Count}/{CardPile.MaxCardsInHand}），可改放到抽牌堆顶或洗入抽牌堆。", isWarning: true);
                    return;
                }

                var card = combatState.CreateCard(canonicalCard, player);
                if (upgrade && card.IsUpgradable)
                {
                    CardCmd.Upgrade(card);
                }

                TaskHelper.RunSafely(CardPileCmd.Add(card, PileType.Hand));
                SetStatus($"已将「{card.Title}」加入手牌。");
            }
            else if (targetIdx == 2)
            {
                var card = combatState.CreateCard(canonicalCard, player);
                if (upgrade && card.IsUpgradable)
                {
                    CardCmd.Upgrade(card);
                }

                TaskHelper.RunSafely(CardPileCmd.Add(card, PileType.Draw, CardPilePosition.Top));
                SetStatus($"已将「{card.Title}」放到抽牌堆顶部。");
            }
            else if (targetIdx == 3)
            {
                var card = combatState.CreateCard(canonicalCard, player);
                if (upgrade && card.IsUpgradable)
                {
                    CardCmd.Upgrade(card);
                }

                TaskHelper.RunSafely(CardPileCmd.Add(card, PileType.Draw, CardPilePosition.Random));
                SetStatus($"已将「{card.Title}」洗入抽牌堆。");
            }
            else
            {
                var card = combatState.CreateCard(canonicalCard, player);
                if (upgrade && card.IsUpgradable)
                {
                    CardCmd.Upgrade(card);
                }

                TaskHelper.RunSafely(CardPileCmd.Add(card, PileType.Discard));
                SetStatus($"已将「{card.Title}」加入弃牌堆。");
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Info($"[MavuikaTestConsole] GiveCard failed: {ex}");
            SetStatus($"入手失败：{ex.Message}", isWarning: true);
        }
    }

    private static string GetLogsDirectory()
    {
        return Path.Combine(OS.GetUserDataDir(), "logs");
    }

    private static string ReadAllTextShared(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var sr = new StreamReader(fs, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return sr.ReadToEnd();
    }

    private static List<string> ExtractErrorLines(string logText)
    {
        var lines = logText.Split(["\r\n", "\n"], StringSplitOptions.None);
        var result = new List<string>();
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if ((line.Contains("[ERROR]", StringComparison.OrdinalIgnoreCase)
                 || line.Contains("Exception", StringComparison.OrdinalIgnoreCase))
                && !line.Contains("leaked", StringComparison.OrdinalIgnoreCase)
                && !line.Contains("never freed", StringComparison.OrdinalIgnoreCase)
                && !line.Contains("still in use", StringComparison.OrdinalIgnoreCase))
            {
                result.Add($"L{i + 1}: {line}");
            }
        }
        return result;
    }

    private void RefreshLogPreview()
    {
        var logsDir = GetLogsDirectory();
        var godotLog = Path.Combine(logsDir, "godot.log");
        if (!File.Exists(godotLog))
        {
            _logInfoLabel.Text = $"未找到：{godotLog}";
            _logTextEdit.Text = "当前尚未生成 godot.log。";
            return;
        }

        try
        {
            var text = ReadAllTextShared(godotLog);
            var lines = text.Split(["\r\n", "\n"], StringSplitOptions.None);
            IEnumerable<string> filtered = _logFilter switch
            {
                LogFilterErrors => lines.Where(l =>
                    (l.Contains("[ERROR]", StringComparison.OrdinalIgnoreCase)
                     || l.Contains("Exception", StringComparison.OrdinalIgnoreCase)
                     || l.Contains("WARNING:", StringComparison.OrdinalIgnoreCase))
                    && !l.Contains("leaked", StringComparison.OrdinalIgnoreCase)
                    && !l.Contains("never freed", StringComparison.OrdinalIgnoreCase)
                    && !l.Contains("still in use", StringComparison.OrdinalIgnoreCase)),
                LogFilterMavuika => lines.Where(l =>
                    l.Contains("Mavuika", StringComparison.OrdinalIgnoreCase)
                    || l.Contains("玛薇卡", StringComparison.OrdinalIgnoreCase)),
                _ => lines,
            };

            var matched = filtered.ToList();
            const int tailCount = 350;
            var tail = matched.Skip(Math.Max(0, matched.Count - tailCount)).ToList();
            _logInfoLabel.Text = $"godot.log · 匹配 {matched.Count} 行（显示末尾 {tail.Count} 行）";
            _logTextEdit.Text = string.Join("\n", tail);
            _logTextEdit.ScrollVertical = _logTextEdit.GetLineCount();
        }
        catch (Exception ex)
        {
            _logTextEdit.Text = $"读取日志失败：{ex.Message}";
            SetStatus($"读取日志失败：{ex.Message}", isWarning: true);
        }
    }

    private string BuildRuntimeSnapshot()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== Mavuika Debug Snapshot ===");
        sb.AppendLine($"Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"OS: {OS.GetName()} {OS.GetVersion()}");
        sb.AppendLine($"UserDataDir: {OS.GetUserDataDir()}");

        var player = GetLocalPlayer();
        if (player is null)
        {
            sb.AppendLine("Run: Not in progress");
            return sb.ToString();
        }

        var run = player.RunState;
        sb.AppendLine($"Character: {player.Character.GetType().Name}");
        sb.AppendLine($"Act: {run?.CurrentActIndex ?? -1} | TotalFloor: {run?.TotalFloor ?? 0}");
        sb.AppendLine($"HP: {player.Creature.CurrentHp}/{player.Creature.MaxHp} | Gold: {player.Gold}");
        sb.AppendLine($"RunCombatSelfDamageCount: {BlazingReckoning.TotalSelfDamageCountInRun(player)} | StrongestNamePermanentStrength: +{StrongestNameHandler.GetPermanentStrength(player)}");
        sb.AppendLine($"Relics ({player.Relics.Count}): {string.Join(", ", player.Relics.Select(r => r.Id.Entry))}");
        sb.AppendLine($"Deck ({player.Deck.Cards.Count}): {string.Join(", ", player.Deck.Cards.Select(c => $"{c.Title}{(c.Enchantment is not null ? $"[{c.Enchantment.Id.Entry}]" : "")}"))}");

        if (CombatManager.Instance.IsInProgress)
        {
            var combat = CombatManager.Instance.DebugOnlyGetState();
            sb.AppendLine($"Combat Round: {combat?.RoundNumber ?? 0} | Nightsoul: {Nightsoul.Get(player)}/{Nightsoul.GetMax(player)} (GainedInCombat={CombatTracker.TotalNightsoulGained(player, combat)})");
            sb.AppendLine($"IgnitesInCombat: {CombatTracker.EnteredBlessedInCombat(player, combat)} | TurnIgnite={CombatTracker.HasEnteredBlessedThisTurn(player, combat)} TurnExtinguish={CombatTracker.HasExitedBlessedThisTurn(player, combat)}");
            sb.AppendLine($"TurnPhlogiston: {CombatTracker.PhlogistonPlayedThisTurn(player, combat)}/{Phlogiston.GetTurnLimit(player)} | TurnFlamestrider: {CombatTracker.FlamestriderPlayedThisTurn(player, combat)}");
            sb.AppendLine($"Energy: {player.PlayerCombatState?.Energy ?? 0} | Hand: {string.Join(", ", PileType.Hand.GetPile(player).Cards.Select(c => c.Title))}");
            sb.AppendLine($"Powers: {string.Join(", ", player.Creature.Powers.Select(p => $"{p.Id.Entry}({p.Amount})"))}");
            if (combat is not null)
            {
                sb.AppendLine($"Enemies: {string.Join(", ", combat.Enemies.Select(e => $"{e.Name}({e.CurrentHp}/{e.MaxHp})"))}");
            }
        }
        else
        {
            sb.AppendLine("Combat: Not in progress");
        }

        return sb.ToString();
    }

    private void CopyLogsFolderPath()
    {
        var dir = GetLogsDirectory();
        Directory.CreateDirectory(dir);
        DisplayServer.ClipboardSet(dir);
        SetStatus($"已复制日志目录路径到剪贴板：{dir}");
    }

    private void CopyLatestErrors()
    {
        var godotLog = Path.Combine(GetLogsDirectory(), "godot.log");
        if (!File.Exists(godotLog))
        {
            SetStatus("未找到 godot.log，无法复制。", isWarning: true);
            return;
        }

        try
        {
            var text = ReadAllTextShared(godotLog);
            var errs = ExtractErrorLines(text);
            var sb = new StringBuilder();
            sb.AppendLine(BuildRuntimeSnapshot());
            sb.AppendLine("=== Recent Errors / Exceptions ===");
            if (errs.Count == 0)
            {
                sb.AppendLine("(No [ERROR] or Exception found in current godot.log)");
            }
            else
            {
                foreach (var line in errs.TakeLast(40))
                {
                    sb.AppendLine(line);
                }
            }

            DisplayServer.ClipboardSet(sb.ToString());
            SetStatus($"已复制对局快照与 {Math.Min(errs.Count, 40)} 条报错记录到剪贴板。");
        }
        catch (Exception ex)
        {
            SetStatus($"复制失败：{ex.Message}", isWarning: true);
        }
    }

    private void PackageLogsToDesktop()
    {
        var logsDir = GetLogsDirectory();
        if (!Directory.Exists(logsDir))
        {
            SetStatus($"日志目录不存在：{logsDir}", isWarning: true);
            return;
        }

        try
        {
            var desktop = System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory);
            var zipName = $"Mavuika_Log_{DateTime.Now:yyyyMMdd_HHmmss}.zip";
            var zipPath = Path.Combine(desktop, zipName);

            using (var fs = new FileStream(zipPath, FileMode.Create, System.IO.FileAccess.Write))
            using (var archive = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                var snapshotEntry = archive.CreateEntry("mavuika_snapshot.txt");
                using (var sw = new StreamWriter(snapshotEntry.Open(), Encoding.UTF8))
                {
                    sw.Write(BuildRuntimeSnapshot());
                    var mainLog = Path.Combine(logsDir, "godot.log");
                    if (File.Exists(mainLog))
                    {
                        sw.WriteLine();
                        sw.WriteLine("=== Extracted Errors ===");
                        foreach (var err in ExtractErrorLines(ReadAllTextShared(mainLog)).TakeLast(60))
                        {
                            sw.WriteLine(err);
                        }
                    }
                }

                var logFiles = Directory.GetFiles(logsDir, "*.log")
                    .OrderByDescending(f => Path.GetFileName(f).Equals("godot.log", StringComparison.OrdinalIgnoreCase) ? DateTime.MaxValue : File.GetLastWriteTimeUtc(f))
                    .Take(4);

                foreach (var file in logFiles)
                {
                    var content = ReadAllTextShared(file);
                    var entry = archive.CreateEntry($"logs/{Path.GetFileName(file)}");
                    using var sw = new StreamWriter(entry.Open(), Encoding.UTF8);
                    sw.Write(content);
                }
            }

            SetStatus($"已打包到桌面：{zipName}（可直接发给作者）");
        }
        catch (Exception ex)
        {
            MainFile.Logger.Info($"[MavuikaTestConsole] PackageLogsToDesktop failed: {ex}");
            SetStatus($"打包日志失败：{ex.Message}", isWarning: true);
        }
    }

    private void RefreshDebugInfo()
    {
        var player = GetLocalPlayer();
        if (player is null)
        {
            _debugInfoLabel.Text = "当前状态：未在对局中（部分功能需在局内或战斗中使用）";
            return;
        }

        var inCombat = CombatManager.Instance.IsInProgress;
        var selfDmgCount = BlazingReckoning.TotalSelfDamageCountInRun(player);
        var permStr = StrongestNameHandler.GetPermanentStrength(player);
        var ns = inCombat ? $"{Nightsoul.Get(player)}/{Nightsoul.GetMax(player)}" : "-";
        var energy = inCombat ? $"{player.PlayerCombatState?.Energy ?? 0}" : "-";

        var line1 = $"生命 {player.Creature.CurrentHp}/{player.Creature.MaxHp} | 本局自伤次数(炽热清算) {selfDmgCount} | 最强之名永久力量 +{permStr} | 夜魂 {ns} | 能量 {energy}";
        if (!inCombat)
        {
            _debugInfoLabel.Text = line1;
            return;
        }

        var combat = CombatManager.Instance.DebugOnlyGetState();
        var ignites = CombatTracker.EnteredBlessedInCombat(player, combat);
        var turnIgnite = CombatTracker.HasEnteredBlessedThisTurn(player, combat) ? "是" : "否";
        var turnExt = CombatTracker.HasExitedBlessedThisTurn(player, combat) ? "是" : "否";
        var phlo = CombatTracker.PhlogistonPlayedThisTurn(player, combat);
        var phloLimit = Phlogiston.GetTurnLimit(player);
        var bikes = CombatTracker.FlamestriderPlayedThisTurn(player, combat);
        _debugInfoLabel.Text = $"{line1}\n本战燃火 {ignites} 次 | 本回合 燃火:{turnIgnite} 熄火:{turnExt} | 燃素 {phlo}/{phloLimit} | 驰轮车已打 {bikes} 张";
    }

    private bool TryGetCombatPlayer(out Player player)
    {
        player = GetLocalPlayer()!;
        if (player is null || !CombatManager.Instance.IsInProgress)
        {
            SetStatus("该调试项需要在战斗中使用哦。", isWarning: true);
            return false;
        }

        return true;
    }

    private void DebugGainNightsoul(int amount)
    {
        if (!TryGetCombatPlayer(out var player))
        {
            return;
        }

        TaskHelper.RunSafely(Nightsoul.Gain(player, amount));
        SetStatus($"已增加 {amount} 点夜魂。");
        RefreshDebugInfo();
        RefreshHeaderState();
    }

    private void DebugFillNightsoul()
    {
        if (!TryGetCombatPlayer(out var player))
        {
            return;
        }

        var missing = Math.Max(0, Nightsoul.GetMax(player) - Nightsoul.Get(player));
        if (missing > 0)
        {
            TaskHelper.RunSafely(Nightsoul.Gain(player, missing));
        }

        SetStatus($"夜魂已拉满至上限（{Nightsoul.GetMax(player)}）。");
        RefreshDebugInfo();
        RefreshHeaderState();
    }

    private void DebugClearNightsoul()
    {
        if (!TryGetCombatPlayer(out var player))
        {
            return;
        }

        var cur = Nightsoul.Get(player);
        if (cur > 0)
        {
            TaskHelper.RunSafely(Nightsoul.Decay(player, cur));
        }

        SetStatus("夜魂已清零（已触发熄火）。");
        RefreshDebugInfo();
        RefreshHeaderState();
    }

    private void DebugCycleIgniteExtinguish()
    {
        if (!TryGetCombatPlayer(out var player))
        {
            return;
        }

        async Task RunCycle()
        {
            if (Nightsoul.Get(player) > 0)
            {
                await Nightsoul.Decay(player, Nightsoul.Get(player));
            }

            await Nightsoul.Gain(player, 5);
            await Nightsoul.Decay(player, Nightsoul.Get(player));
            CallDeferred(MethodName.RefreshAfterAsyncDebug);
        }

        TaskHelper.RunSafely(RunCycle());
        SetStatus("已触发一轮完整「燃火 → 熄火」循环。");
    }

    private void RefreshAfterAsyncDebug()
    {
        RefreshDebugInfo();
        RefreshHeaderState();
    }

    private void DebugGainEnergy(int amount)
    {
        if (!TryGetCombatPlayer(out var player))
        {
            return;
        }

        TaskHelper.RunSafely(PlayerCmd.GainEnergy(amount, player));
        SetStatus($"已获得 {amount} 点能量。");
        RefreshDebugInfo();
    }

    private void DebugDrawCards(int count)
    {
        if (!TryGetCombatPlayer(out var player))
        {
            return;
        }

        TaskHelper.RunSafely(CardPileCmd.Draw(new ThrowingPlayerChoiceContext(), count, player));
        SetStatus($"已抽 {count} 张牌。");
    }

    private void DebugSelfDamage(int amount)
    {
        if (!TryGetCombatPlayer(out var player))
        {
            return;
        }

        async Task RunSelfDmg()
        {
            await CreatureCmd.Damage(
                new ThrowingPlayerChoiceContext(),
                player.Creature,
                amount,
                ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
                player.Creature);
            CallDeferred(MethodName.RefreshAfterAsyncDebug);
        }

        TaskHelper.RunSafely(RunSelfDmg());
        SetStatus($"已自伤失去 {amount} 点生命（已计入炽热清算、焦土、焚心与夜神契约）。");
    }

    private void DebugDropToHalfHp()
    {
        if (!TryGetCombatPlayer(out var player))
        {
            return;
        }

        var targetHp = Math.Max(1, player.Creature.MaxHp / 2);
        var diff = player.Creature.CurrentHp - targetHp;
        if (diff <= 0)
        {
            SetStatus($"当前生命（{player.Creature.CurrentHp}/{player.Creature.MaxHp}）已处于半血及以下。", isWarning: true);
            return;
        }

        DebugSelfDamage(diff);
        SetStatus($"已自伤 {diff} 点生命，血线压至半血（{targetHp}/{player.Creature.MaxHp}）。");
    }

    private void DebugHealFull()
    {
        if (!TryGetCombatPlayer(out var player))
        {
            return;
        }

        var missing = Math.Max(0, player.Creature.MaxHp - player.Creature.CurrentHp);
        if (missing > 0)
        {
            TaskHelper.RunSafely(CreatureCmd.Heal(player.Creature, missing));
        }

        SetStatus("生命值已回满。");
        RefreshDebugInfo();
    }

    private void DebugGainBlock(decimal amount)
    {
        if (!TryGetCombatPlayer(out var player))
        {
            return;
        }

        TaskHelper.RunSafely(CreatureCmd.GainBlock(player.Creature, amount, ValueProp.Unpowered, null));
        SetStatus($"已获得 {amount} 点格挡。");
    }

    private void DebugAddPhlogistonToHand(bool upgraded)
    {
        if (!TryGetCombatPlayer(out var player))
        {
            return;
        }

        TaskHelper.RunSafely(PhlogistonFactory.PushToHand(new ThrowingPlayerChoiceContext(), player, 1, upgraded));
        SetStatus(upgraded ? "已将 1 张升级后的「燃素+」加入手牌。" : "已将 1 张「燃素」加入手牌。");
    }

    private void DebugAddPhlogistonToDraw(int count, bool upgraded)
    {
        if (!TryGetCombatPlayer(out var player))
        {
            return;
        }

        TaskHelper.RunSafely(PhlogistonFactory.Push(new ThrowingPlayerChoiceContext(), player, count, upgraded, topOfDeck: false));
        SetStatus($"已将 {count} 张「燃素」洗入抽牌堆。");
    }

    private void DebugGainStrength(decimal amount)
    {
        if (!TryGetCombatPlayer(out var player))
        {
            return;
        }

        TaskHelper.RunSafely(PowerCmd.Apply<StrengthPower>(
            new ThrowingPlayerChoiceContext(), player.Creature, amount, player.Creature, null));
        SetStatus($"已获得 {amount} 点力量。");
    }

    private void DebugAddStrongestNameStrength(int delta)
    {
        var player = GetLocalPlayer();
        if (player is null)
        {
            SetStatus("请先进入一局游戏再调整永久力量。", isWarning: true);
            return;
        }

        StrongestNameHandler.AddPermanentStrength(player, delta);
        if (CombatManager.Instance.IsInProgress)
        {
            TaskHelper.RunSafely(PowerCmd.Apply<StrengthPower>(
                new ThrowingPlayerChoiceContext(), player.Creature, delta, player.Creature, null));
            NightsoulDamageHandler.RefreshHandPreviews(player);
        }

        SetStatus($"最强之名永久力量 +{delta}（当前累计 +{StrongestNameHandler.GetPermanentStrength(player)}）。");
        RefreshDebugInfo();
    }

    private void DebugDiscardHand()
    {
        if (!TryGetCombatPlayer(out var player))
        {
            return;
        }

        var cards = PileType.Hand.GetPile(player).Cards.ToList();
        if (cards.Count == 0)
        {
            SetStatus("当前手牌已经是空的啦。", isWarning: true);
            return;
        }

        TaskHelper.RunSafely(CardPileCmd.Add(cards, PileType.Discard));
        SetStatus($"已将手牌中 {cards.Count} 张牌移入弃牌堆。");
    }

    private void DebugTriggerAnim(string trigger, string label)
    {
        if (!TryGetCombatPlayer(out var player))
        {
            return;
        }

        var node = NCombatRoom.Instance?.GetCreatureNode(player.Creature);
        if (node is null)
        {
            SetStatus("未找到玛薇卡战斗节点，无法预览动作。", isWarning: true);
            return;
        }

        SetConsoleOpen(false);
        node.SetAnimationTrigger(trigger);
        SetStatus($"已触发角色动作预览：{label}（{trigger}）。");
    }

    private void DebugObtainRelic<T>(string displayName) where T : RelicModel
    {
        var player = GetLocalPlayer();
        if (player is null)
        {
            SetStatus("请先进入一局游戏再获取遗物。", isWarning: true);
            return;
        }

        if (player.Relics.OfType<T>().Any())
        {
            SetStatus($"当前已经拥有「{displayName}」啦。", isWarning: true);
            return;
        }

        TaskHelper.RunSafely(RelicCmd.Obtain<T>(player));
        SetStatus($"已获得遗物「{displayName}」。");
        RefreshDebugInfo();
    }

    private void DebugEnchantHand<T>(string displayName, decimal amount) where T : EnchantmentModel
    {
        if (!TryGetCombatPlayer(out var player))
        {
            return;
        }

        var canonical = ModelDb.Enchantment<T>();
        var count = 0;
        foreach (var card in PileType.Hand.GetPile(player).Cards.ToList())
        {
            if (!canonical.CanEnchant(card))
            {
                continue;
            }

            CardCmd.ClearEnchantment(card);
            CardCmd.Enchant<T>(card, amount);
            count++;
        }

        NightsoulDamageHandler.RefreshHandPreviews(player);
        SetStatus(count > 0
            ? $"已为手牌中 {count} 张符合条件的牌附魔「{displayName}」。"
            : $"当前手牌中没有可以附魔「{displayName}」的卡牌。", isWarning: count == 0);
    }

    private void DebugClearHandEnchantments()
    {
        if (!TryGetCombatPlayer(out var player))
        {
            return;
        }

        var count = 0;
        foreach (var card in PileType.Hand.GetPile(player).Cards.ToList())
        {
            if (card.Enchantment is null)
            {
                continue;
            }

            CardCmd.ClearEnchantment(card);
            count++;
        }

        NightsoulDamageHandler.RefreshHandPreviews(player);
        SetStatus($"已清除手牌中 {count} 张牌的附魔。");
    }
}
