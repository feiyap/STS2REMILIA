using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib;
using STS2RitsuLib.Settings;
using STS2RitsuLib.Utils.Persistence;

namespace Remilia.RemiliaCode.Settings;

/// <summary>蕾米莉亚立绘美术风格。默认使用动态立绘（Spine）。</summary>
public enum RemiliaArtStyle
{
    Dynamic = 0,
    Static = 1,
}

/// <summary>蕾米莉亚模组全局选项。</summary>
public sealed class RemiliaModSettings
{
    /// <summary>局内立绘风格（战斗、商店、篝火）。</summary>
    public RemiliaArtStyle InGameArtStyle { get; set; } = RemiliaArtStyle.Dynamic;

    /// <summary>选人界面立绘风格（选人背景大图与选人小图）。</summary>
    public RemiliaArtStyle CharacterSelectArtStyle { get; set; } = RemiliaArtStyle.Dynamic;
}

/// <summary>蕾米莉亚模组选项的存档与 RitsuLib 设置页注册。</summary>
public static class RemiliaModSettingsStore
{
    public const string Key = "settings";
    public const string FileName = "settings.json";

    public static void Register()
    {
        using (RitsuLibFramework.BeginModDataRegistration(MainFile.ModId))
        {
            RitsuLibFramework.GetDataStore(MainFile.ModId).Register<RemiliaModSettings>(
                Key,
                FileName,
                SaveScope.Global,
                () => new(),
                autoCreateIfMissing: true);
        }

        RitsuLibFramework.RegisterModSettings(MainFile.ModId, page => page
            .WithTitle(Localized("立绘外观", "Art Style", "立ち絵スタイル", "일러스트 스타일"))
            .WithModDisplayName(Localized("蕾米莉亚", "Remilia", "レミリア", "레밀리아"))
            .AddSection("art_style", section => section
                .WithTitle(Localized("立绘版本切换", "Portrait & Spine Style", "立ち絵バージョン切替", "일러스트 버전 전환"))
                .AddEnumChoice(
                    "in_game_art_style",
                    Localized("局内立绘（战斗 / 商店 / 篝火）", "In-Game Art (Combat / Shop / Rest)", "ゲーム内表示（戦闘・ショップ・休憩）", "인게임 일러스트 (전투 / 상점 / 휴식)"),
                    new ModSettingsValueBinding<RemiliaModSettings, RemiliaArtStyle>(
                        MainFile.ModId,
                        Key,
                        SaveScope.Global,
                        settings => settings.InGameArtStyle,
                        (settings, value) => settings.InGameArtStyle = value),
                    FormatStyleLabel,
                    Localized(
                        "切换战斗、商店与篝火中的角色表现。切换后将在下次进入房间或新开一局时生效。",
                        "Switches character visuals in combat, shop, and rest sites. Takes effect on next room or run.",
                        "戦闘・ショップ・休憩所でのキャラ表示を切り替えます。次の部屋または新規ランから反映されます。",
                        "전투, 상점, 휴식처의 캐릭터 비주얼을 전환합니다. 다음 방 또는 새 런부터 적용됩니다."),
                    ModSettingsChoicePresentation.Dropdown)
                .AddEnumChoice(
                    "character_select_art_style",
                    Localized("选人界面（背景大图 / 选人小图）", "Character Select (Background / Portrait)", "キャラ選択画面（背景・アイコン）", "캐릭터 선택 화면 (배경 / 아이콘)"),
                    new ModSettingsValueBinding<RemiliaModSettings, RemiliaArtStyle>(
                        MainFile.ModId,
                        Key,
                        SaveScope.Global,
                        settings => settings.CharacterSelectArtStyle,
                        (settings, value) => settings.CharacterSelectArtStyle = value),
                    FormatStyleLabel,
                    Localized(
                        "切换选人界面的背景大图与底部角色小图。切换后返回主菜单重新进入选人界面即可生效。",
                        "Switches the character select background and portrait icon. Re-enter character select to apply.",
                        "キャラ選択画面の背景とアイコンを切り替えます。選択画面に入り直すと反映されます。",
                        "캐릭터 선택 화면의 배경과 아이콘을 전환합니다. 선택 화면에 다시 진입하면 적용됩니다."),
                    ModSettingsChoicePresentation.Dropdown)));
    }

    public static bool UseStaticInGameArt => GetSettings().InGameArtStyle == RemiliaArtStyle.Static;

    public static bool UseStaticCharacterSelectArt => GetSettings().CharacterSelectArtStyle == RemiliaArtStyle.Static;

    private static RemiliaModSettings GetSettings()
    {
        try
        {
            return RitsuLibFramework.GetDataStore(MainFile.ModId).Get<RemiliaModSettings>(Key);
        }
        catch (Exception)
        {
            return new RemiliaModSettings();
        }
    }

    private static ModSettingsText FormatStyleLabel(RemiliaArtStyle value) =>
        value == RemiliaArtStyle.Static
            ? Localized("经典静态立绘", "Classic Static Art", "クラシック静止画", "클래식 정적 일러스트")
            : Localized("动态立绘 (Spine)", "Animated Spine", "アニメーション (Spine)", "동적 일러스트 (Spine)");

    private static ModSettingsText Localized(string zhs, string eng, string jpn, string kor) =>
        ModSettingsText.Dynamic(() =>
        {
            var lang = LocManager.Instance?.Language;
            return lang switch
            {
                "zhs" or "zht" => zhs,
                "jpn" => jpn,
                "kor" => kor,
                _ => eng,
            };
        });
}
