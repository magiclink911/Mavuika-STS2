using MavuikaSim.Core.Model;

namespace MavuikaSim.Core.Cards.Mavuika;

public static class Catalog
{
    public static readonly IReadOnlyList<CardDef> All = Array.AsReadOnly<CardDef>(
    [
        new("Accelerate", "加速", CardType.Skill, Rarity.Uncommon, 2, 2, TargetType.Self, Keyword.Flamestrider),
        new("AllFlameArmament", "诸火武装", CardType.Skill, Rarity.Uncommon, 0, 0, TargetType.Self, Keyword.Exhaust, CostsX: true),
        new("AncientNameRelease", "古名解放", CardType.Skill, Rarity.Uncommon, 1, 1, TargetType.Self, Keyword.Flamestrider),
        new("AshenPrice", "灰烬的代价", CardType.Skill, Rarity.Uncommon, 2, 1, TargetType.Self, CanBeGeneratedInCombat: false),
        new("BladeWard", "横刀", CardType.Skill, Rarity.Common, 2, 2, TargetType.Self),
        new("BlazeAmbition", "焚天之志", CardType.Power, Rarity.Uncommon, 1, 1, TargetType.Self),
        new("BlazingReckoning", "炽热清算", CardType.Attack, Rarity.Rare, 2, 1, TargetType.SingleEnemy, Keyword.Exhaust),
        new("BlazingSun", "焚曜", CardType.Attack, Rarity.Common, 1, 1, TargetType.SingleEnemy),
        new("BurnOut", "燃尽", CardType.Attack, Rarity.Uncommon, 3, 3, TargetType.SingleEnemy),
        new("BurningHeart", "焚心", CardType.Power, Rarity.Rare, 1, 1, TargetType.Self),
        new("BurningSky", "燔天", CardType.Attack, Rarity.Uncommon, 2, 2, TargetType.RandomEnemy),
        new("BurningStrike", "燃烧猛击", CardType.Attack, Rarity.Common, 1, 1, TargetType.SingleEnemy),
        new("ChildrenOfEcho", "回声之子", CardType.Power, Rarity.Token, 2, 1, TargetType.Self),
        new("CompleteCombustion", "完全燃烧", CardType.Skill, Rarity.Uncommon, 0, 0, TargetType.Self),
        new("CrouchGuard", "蹲防", CardType.Skill, Rarity.Common, 1, 1, TargetType.Self),
        new("CrucibleOfLife", "死生之炉", CardType.Power, Rarity.Rare, 3, 2, TargetType.Self),
        new("DeathbedBlaze", "濒死燃烧", CardType.Attack, Rarity.Rare, 2, 2, TargetType.AllEnemies),
        new("DeathsThreshold", "死境", CardType.Skill, Rarity.Uncommon, 1, 1, TargetType.Self, Keyword.Exhaust, CanBeGeneratedInCombat: false),
        new("DefendMavuika", "防御", CardType.Skill, Rarity.Basic, 1, 1, TargetType.Self),
        new("Dragonheart", "龙族之心", CardType.Power, Rarity.Rare, 2, 2, TargetType.Self),
        new("Drift", "漂移", CardType.Skill, Rarity.Common, 0, 0, TargetType.Self, UpgradeAdds: Keyword.Retain),
        new("DuelStance", "决斗架势", CardType.Skill, Rarity.Uncommon, 1, 1, TargetType.Self),
        new("EmberGathering", "火种收集", CardType.Skill, Rarity.Common, 0, 0, TargetType.Self),
        new("EmberSurvival", "余烬求生", CardType.Skill, Rarity.Common, 0, 0, TargetType.Self),
        new("EmergencyBrake", "急刹", CardType.Skill, Rarity.Uncommon, 1, 1, TargetType.Self, Keyword.Flamestrider),
        new("EndlessTrack", "无尽赛道", CardType.Power, Rarity.Rare, 2, 2, TargetType.Self, Keyword.Flamestrider),
        new("EngineRoar", "引擎轰鸣", CardType.Skill, Rarity.Common, 1, 1, TargetType.Self, Keyword.Flamestrider),
        new("FateWeaverStrike", "织命重击", CardType.Attack, Rarity.Basic, 2, 2, TargetType.SingleEnemy),
        new("FeatherFlowerGuild", "花羽会", CardType.Power, Rarity.Token, 2, 2, TargetType.Self),
        new("FireWall", "火墙", CardType.Skill, Rarity.Common, 1, 1, TargetType.Self),
        new("Fishtail", "甩尾", CardType.Attack, Rarity.Uncommon, 1, 1, TargetType.AllEnemies, Keyword.Flamestrider),
        new("FlameBlossom", "炎花", CardType.Attack, Rarity.Common, 2, 2, TargetType.RandomEnemy),
        new("FlameDance", "焰舞", CardType.Skill, Rarity.Uncommon, 1, 1, TargetType.Self),
        new("FlamestriderCharge", "驰轮车冲刺", CardType.Attack, Rarity.Uncommon, 2, 2, TargetType.SingleEnemy, Keyword.Flamestrider),
        new("FlamestriderRush", "驰轮", CardType.Attack, Rarity.Common, 1, 1, TargetType.SingleEnemy, Keyword.Flamestrider),
        new("FuelDraw", "燃素汲取", CardType.Skill, Rarity.Uncommon, 1, 1, TargetType.Self),
        new("FullThrottle", "狂飙", CardType.Attack, Rarity.Rare, 3, 3, TargetType.AllEnemies, Keyword.Flamestrider),
        new("GatheringSpark", "积蓄火花", CardType.Skill, Rarity.Common, 1, 1, TargetType.Self),
        new("GodNameRelease", "神名解放", CardType.Attack, Rarity.Common, 1, 1, TargetType.AllEnemies),
        new("HangingWoods", "悬木人", CardType.Power, Rarity.Token, 2, 2, TargetType.Self),
        new("HeroesPilgrimage", "归火圣夜巡礼", CardType.Power, Rarity.Rare, 3, 3, TargetType.Self, UpgradeAdds: Keyword.Innate),
        new("HeroicFlame", "英杰之焰", CardType.Skill, Rarity.Rare, 0, 0, TargetType.Self, Keyword.Exhaust),
        new("Kiongozi", "「基扬戈兹」", CardType.Power, Rarity.Rare, 1, 0, TargetType.Self),
        new("LeyLineCommunion", "沟通地脉", CardType.Power, Rarity.Uncommon, 2, 1, TargetType.Self),
        new("Liberation", "解放", CardType.Attack, Rarity.Basic, 1, 0, TargetType.AllEnemies),
        new("LordOfSmoke", "烟谜主", CardType.Power, Rarity.Token, 2, 2, TargetType.Self),
        new("MoltenFlame", "熔火", CardType.Power, Rarity.Rare, 1, 1, TargetType.Self),
        new("MotorViolence", "暴力摩托", CardType.Skill, Rarity.Rare, 3, 3, TargetType.Self, Keyword.Flamestrider),
        new("NameOfHumanity", "人之名", CardType.Power, Rarity.Rare, 1, 0, TargetType.Self),
        new("NationOfWolu", "沃陆之邦", CardType.Power, Rarity.Token, 2, 2, TargetType.Self),
        new("NatlanOath", "纳塔之誓", CardType.Power, Rarity.Uncommon, 0, 0, TargetType.Self),
        new("NightLordPact", "夜神契约", CardType.Power, Rarity.Uncommon, 2, 1, TargetType.Self),
        new("NightLordsEdict", "夜主的授记", CardType.Power, Rarity.Ancient, 1, 1, TargetType.Self, Keyword.Innate),
        new("NightLordsGift", "夜神之赐", CardType.Skill, Rarity.Rare, 1, 1, TargetType.Self, Keyword.Exhaust),
        new("NightWarden", "夜巡者", CardType.Power, Rarity.Uncommon, 1, 1, TargetType.Self),
        new("NightbreakFlame", "破夜的焰光", CardType.Skill, Rarity.Rare, 1, 0, TargetType.AllEnemies, Keyword.Exhaust),
        new("NightsoulForging", "夜魂熔铸", CardType.Skill, Rarity.Uncommon, 0, 0, TargetType.Self),
        new("NightsoulWard", "夜魂防御", CardType.Skill, Rarity.Uncommon, 1, 1, TargetType.Self),
        new("NingningXiuxiu", "宁宁，修修", CardType.Power, Rarity.Rare, 2, 2, TargetType.Self, Keyword.Flamestrider),
        new("ObsidianMight", "黑曜之力", CardType.Skill, Rarity.Common, 0, 0, TargetType.Self),
        new("ObsidianPulse", "黑曜鼓动", CardType.Attack, Rarity.Uncommon, 1, 1, TargetType.SingleEnemy),
        new("ObsidianTome", "黑曜秘典", CardType.Power, Rarity.Uncommon, 1, 1, TargetType.Self),
        new("Overload", "过载", CardType.Skill, Rarity.Uncommon, 1, 0, TargetType.Self, Keyword.Flamestrider),
        new("Phlogiston", "燃素", CardType.Skill, Rarity.Token, 0, 0, TargetType.Self, Keyword.Exhaust),
        new("PhlogistonCondense", "燃素凝练", CardType.Skill, Rarity.Common, 1, 0, TargetType.Self, Keyword.Exhaust),
        new("PhlogistonSurge", "燃素洪流", CardType.Skill, Rarity.Rare, 3, 3, TargetType.Self, Keyword.Exhaust),
        new("PrairieFire", "燎原", CardType.Attack, Rarity.Rare, 2, 2, TargetType.AllEnemies),
        new("PyroArchonForm", "火神形态", CardType.Power, Rarity.Rare, 3, 2, TargetType.Self),
        new("RazorOvertake", "刀片超车", CardType.Attack, Rarity.Uncommon, 1, 1, TargetType.SingleEnemy, Keyword.Flamestrider),
        new("ReigniteWill", "重燃战意", CardType.Skill, Rarity.Rare, 3, 3, TargetType.Self, Keyword.Exhaust),
        new("ReigniteWillBurnout", "焚尽", CardType.Skill, Rarity.Token, 0, 0, TargetType.Self),
        new("ReigniteWillSoulflame", "炙魂祭", CardType.Attack, Rarity.Token, 0, 0, TargetType.SingleEnemy),
        new("RekindledFlame", "复燃", CardType.Attack, Rarity.Uncommon, 1, 1, TargetType.SingleEnemy),
        new("ResurrectionPoem", "还魂诗", CardType.Power, Rarity.Rare, 3, 3, TargetType.Self, UpgradeAdds: Keyword.Innate, CanBeGeneratedInCombat: false),
        new("SacredFlameArena", "圣火竞技", CardType.Power, Rarity.Uncommon, 0, 0, TargetType.Self, UpgradeAdds: Keyword.Innate),
        new("SacredFlameLegacy", "圣火相传", CardType.Skill, Rarity.Uncommon, 1, 1, TargetType.Self, Keyword.Exhaust),
        new("Scarred", "留下伤口", CardType.Skill, Rarity.Common, 1, 1, TargetType.Self),
        new("ScorchedEarth", "焦土", CardType.Power, Rarity.Rare, 1, 1, TargetType.Self),
        new("ScorchingSoul", "炙魂斩", CardType.Attack, Rarity.Rare, 1, 1, TargetType.SingleEnemy),
        new("SelfImmolation", "焚身", CardType.Power, Rarity.Uncommon, 0, 0, TargetType.Self),
        new("ShatterDespair", "击碎绝望", CardType.Skill, Rarity.Rare, 0, 0, TargetType.Self, UpgradeAdds: Keyword.Retain, CanBeGeneratedInCombat: false),
        new("SideSlash", "横劈", CardType.Attack, Rarity.Common, 1, 1, TargetType.SingleEnemy),
        new("SoulBurn", "焚魂", CardType.Attack, Rarity.Common, 1, 1, TargetType.SingleEnemy),
        new("SoulBurst", "灵魂迸发", CardType.Attack, Rarity.Rare, 1, 1, TargetType.SingleEnemy),
        new("SpeedUp", "要加速了！", CardType.Power, Rarity.Uncommon, 1, 1, TargetType.Self, Keyword.Flamestrider),
        new("StrifeFlame", "争斗之焰", CardType.Attack, Rarity.Uncommon, 1, 1, TargetType.SingleEnemy, Keyword.Exhaust),
        new("StrikeMavuika", "打击", CardType.Attack, Rarity.Basic, 1, 1, TargetType.SingleEnemy),
        new("StrongestName", "最强之名", CardType.Attack, Rarity.Rare, 1, 1, TargetType.SingleEnemy, Keyword.Exhaust, CanBeGeneratedInCombat: false),
        new("SunfallSlash", "坠日斩", CardType.Attack, Rarity.Rare, 3, 3, TargetType.AllEnemies),
        new("SunsFall", "落日", CardType.Attack, Rarity.Rare, 2, 2, TargetType.SingleEnemy),
        new("TailFlame", "尾焰", CardType.Attack, Rarity.Common, 2, 2, TargetType.SingleEnemy, Keyword.Flamestrider),
        new("TemperedBody", "百炼之躯", CardType.Power, Rarity.Uncommon, 1, 1, TargetType.Self),
        new("TheNamedMoment", "称名之刻", CardType.Attack, Rarity.Ancient, 1, 0, TargetType.AllEnemies),
        new("TribeOfSprings", "流泉之众", CardType.Power, Rarity.Token, 2, 2, TargetType.Self),
        new("TwinFlame", "双生之火", CardType.Attack, Rarity.Common, 1, 1, TargetType.SingleEnemy),
        new("UndyingEmbers", "余烬不熄", CardType.Power, Rarity.Uncommon, 1, 1, TargetType.Self),
        new("UnitedFront", "众志成城", CardType.Power, Rarity.Token, 0, 0, TargetType.Self, CanBeGeneratedInCombat: false),
        new("UnquenchedEmber", "不熄火种", CardType.Attack, Rarity.Uncommon, 1, 1, TargetType.SingleEnemy),
        new("UnstableBurning", "不稳定燃烧", CardType.Skill, Rarity.Rare, 0, 0, TargetType.Self),
        new("WhoDaresStop", "谁要阻拦！", CardType.Skill, Rarity.Rare, 4, 3, TargetType.Self, Keyword.Flamestrider | Keyword.Exhaust),
    ]);

    public static readonly IReadOnlyList<CardDef> Status = Array.AsReadOnly<CardDef>(
    [
        StatusCard("Burn", "灼伤"),
        StatusCard("Wound", "伤口"),
        StatusCard("Dazed", "晕眩", Keyword.Ethereal),
        StatusCard("Wither", "枯萎"),
        new("FranticEscape", "慌忙逃生", CardType.Status, Rarity.Status, 1, 1, TargetType.Self,
            CanBeGeneratedInCombat: false, Character: "Neutral")
    ]);

    static CardDef StatusCard(string id, string name, Keyword extra = 0) =>
        new(id, name, CardType.Status, Rarity.Status, -1, -1, TargetType.None,
            Keyword.Unplayable | extra, Character: "Neutral");

    static readonly Dictionary<string, CardDef> Index = All.Concat(Status).Append(StatusCard("Infection", "Infection"))
        .Append(new("Luminesce", "Luminesce", CardType.Skill, Rarity.Token, 0, 0, TargetType.Self, Keyword.Exhaust | Keyword.Retain, Character: "Neutral"))
        .Append(new("Guilty", "Guilty", CardType.Curse, Rarity.Curse, -1, -1, TargetType.None, Keyword.Unplayable, Character: "Neutral"))
        .Append(new("Clumsy", "Clumsy", CardType.Curse, Rarity.Curse, -1, -1, TargetType.None, Keyword.Unplayable | Keyword.Ethereal, Character: "Neutral"))
        .Append(new("Metamorphosis", "Metamorphosis", CardType.Skill, Rarity.Event, 2, 2, TargetType.Self, Keyword.Exhaust, Character: "Neutral"))
        .Append(new("Enlightenment", "Enlightenment", CardType.Skill, Rarity.Event, 0, 0, TargetType.Self, Keyword.Exhaust, Character: "Neutral"))
        .Append(new("Greed", "Greed", CardType.Curse, Rarity.Curse, -1, -1, TargetType.None, Keyword.Unplayable, Character: "Neutral")).ToDictionary(c => c.Id);
    public static CardDef Get(string id) => Index.TryGetValue(id, out var def) ? def : Ironclad.IroncladCatalog.Get(id);
    static IReadOnlyList<CardDef> Pool(IEnumerable<CardDef> cards) => Array.AsReadOnly(cards.ToArray());
    public static readonly IReadOnlyList<CardDef> RewardPool = Pool(All.Where(c =>
        !c.MultiplayerOnly && c.Rarity is Rarity.Common or Rarity.Uncommon or Rarity.Rare));
    public static readonly IReadOnlyList<CardDef> GeneralCombatGenPool = Pool(RewardPool.Where(c => c.CanBeGeneratedInCombat));
    public static readonly IReadOnlyList<CardDef> SacredFlameLegacyPool = Pool(GeneralCombatGenPool.Where(c =>
        c.Id is not ("SacredFlameLegacy" or "UnstableBurning")));
    public static readonly IReadOnlyList<CardDef> UnitedFrontPowerPool = Pool(GeneralCombatGenPool.Where(c =>
        c.Type == CardType.Power && c.Id != "HeroesPilgrimage"));
    public static readonly IReadOnlyList<CardDef> FlamestriderCards = Pool(All.Where(c => c.IsVehicle));
}
