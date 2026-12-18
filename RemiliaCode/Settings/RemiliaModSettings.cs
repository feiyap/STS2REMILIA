using Godot;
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

    /// <summary>是否启用蕾米莉亚角色语音（选人界面与战斗内）。</summary>
    public bool VoiceEnabled { get; set; } = true;

    /// <summary>角色语音音量百分比（0~100）。</summary>
    public int VoiceVolumePercent { get; set; } = 85;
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
                    ModSettingsChoicePresentation.Dropdown))
            .AddSection("voice", section => section
                .WithTitle(Localized("角色语音", "Character Voices", "キャラクターボイス", "캐릭터 보이스"))
                .AddToggle(
                    "voice_enabled",
                    Localized("启用角色语音", "Enable Character Voices", "キャラクターボイスを有効化", "캐릭터 보이스 활성화"),
                    new ModSettingsValueBinding<RemiliaModSettings, bool>(
                        MainFile.ModId,
                        Key,
                        SaveScope.Global,
                        settings => settings.VoiceEnabled,
                        (settings, value) =>
                        {
                            settings.VoiceEnabled = value;
                            SyncVoiceSettings(value, settings.VoiceVolumePercent);
                        }),
                    Localized(
                        "开启或关闭蕾米莉亚在选人界面与战斗中的角色语音。",
                        "Toggles Remilia's voice lines in character select and combat.",
                        "キャラ選択画面および戦闘中のレミリアのボイスを切り替えます。",
                        "캐릭터 선택 화면과 전투 중 레밀리아의 음성을 켜거나 끕니다."))
                .AddIntSlider(
                    "voice_volume",
                    Localized("角色语音音量", "Voice Volume", "ボイス音量", "보이스 볼륨"),
                    new ModSettingsValueBinding<RemiliaModSettings, int>(
                        MainFile.ModId,
                        Key,
                        SaveScope.Global,
                        settings => Math.Clamp(settings.VoiceVolumePercent, 0, 100),
                        (settings, value) =>
                        {
                            var clamped = Math.Clamp(value, 0, 100);
                            settings.VoiceVolumePercent = clamped;
                            SyncVoiceSettings(settings.VoiceEnabled, clamped);
                        }),
                    minValue: 0,
                    maxValue: 100,
                    step: 5,
                    valueFormatter: v => $"{v}%",
                    description: Localized(
                        "调整蕾米莉亚角色语音播放音量（联动游戏音效总线）。",
                        "Adjusts Remilia's voice volume (routed through the game SFX bus).",
                        "レミリアのボイス音量を調整します。",
                        "레밀리아 보이스의 음량을 조절합니다."))));

        SyncVoiceSettings();
    }

    public static bool UseStaticInGameArt => GetSettings().InGameArtStyle == RemiliaArtStyle.Static;

    public static bool UseStaticCharacterSelectArt => GetSettings().CharacterSelectArtStyle == RemiliaArtStyle.Static;

    public static bool VoiceEnabled => GetSettings().VoiceEnabled;

    public static int VoiceVolumePercent => Math.Clamp(GetSettings().VoiceVolumePercent, 0, 100);

    public static float VoiceVolumeDb
    {
        get
        {
            var pct = VoiceVolumePercent;
            return pct <= 0 ? -80f : Mathf.LinearToDb(pct / 100f);
        }
    }

    public static void SyncVoiceSettings()
    {
        var s = GetSettings();
        SyncVoiceSettings(s.VoiceEnabled, Math.Clamp(s.VoiceVolumePercent, 0, 100));
    }

    private static void SyncVoiceSettings(bool enabled, int volumePercent)
    {
        try
        {
            var db = volumePercent <= 0 ? -80f : Mathf.LinearToDb(volumePercent / 100f);
            ProjectSettings.SetSetting("remilia/voice_enabled", enabled);
            ProjectSettings.SetSetting("remilia/voice_volume_db", db);
        }
        catch
        {
            // 非 Godot 运行环境下忽略。
        }
    }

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
