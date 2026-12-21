namespace PbSaveEditor;

public enum Kind { Toggle, Percent, Number, Choice, Text }

public sealed record Setting(string Key, string Page, string Label, string Help, Kind Kind,
    double Min = 0, double Max = 1, double Step = 1, string[]? Options = null, string Unit = "");

public static class Catalog
{
    public const string Display = "Display & Graphics";
    public const string Audio = "Sound & Music";
    public const string Combat = "Combat & Gameplay";
    public const string Hud = "On-Screen Display";
    public const string Controls = "Controls & Camera";
    public const string Dialogue = "Subtitles & Dialogue";
    public const string Language = "Language";
    public const string Other = "Other Settings";
    public const string Resources = "Currency & Resources";
    public const string Items = "Inventory";
    public const string Gear = "Weapons & Medicine";
    public const string Progress = "Progress & World";

    public static readonly string[] PageOrder = { Display, Audio, Combat, Hud, Controls, Dialogue, Language, Other };

    public static readonly Dictionary<string, string> PageHelp = new()
    {
        [Display] = "How the game looks on your screen.",
        [Audio] = "Volumes, mixing and music.",
        [Combat] = "Targeting and fight assists.",
        [Hud] = "What information the game shows while you play.",
        [Controls] = "Camera, sticks, vibration and button layout.",
        [Dialogue] = "Subtitles and how conversations advance.",
        [Language] = "Text and voice language. Only change these if you know the game includes that language.",
        [Other] = "Settings this editor has no friendly name for yet. They still work.",
    };

    static string[] Opt(params string[] v) => v;

    public static readonly Setting[] All =
    {
        new("GraphicsModesInPS5", Display, "Graphics Mode", "Performance runs smoother, Quality looks sharper.", Kind.Choice, Options: Opt("Performance_Mode=Performance (smoother)", "Balanced_Mode=Balanced", "QualityMode=Quality (sharper)")),
        new("MotionBlurAmount", Display, "Motion Blur", "Blur on fast movement. 0% turns it off.", Kind.Percent),
        new("FilmGrainIntensity", Display, "Film Grain", "Grainy film look. 0% turns it off.", Kind.Percent),
        new("ToneMapperSharpen", Display, "Sharpening", "Extra image sharpness.", Kind.Number, 0, 10, 0.1),
        new("BrightnessMin", Display, "Brightness: Darkest Point", "Brightness calibration, dark end.", Kind.Percent),
        new("BrightnessMid", Display, "Brightness: Middle", "Brightness calibration, middle.", Kind.Percent),
        new("BrightnessMax", Display, "Brightness: Brightest Point", "Brightness calibration, bright end.", Kind.Percent),
        new("HDRMaxUserOverride", Display, "Use My Own HDR Peak Brightness", "Turn on to use the HDR peak brightness value below.", Kind.Toggle),
        new("HDRDisplayMaxLuminance", Display, "HDR Peak Brightness", "How bright your TV can get, in nits.", Kind.Number, 0, 10000, 1, Unit: "nits"),
        new("HDRMidUserOverride", Display, "Use My Own HDR Mid-Tone", "Turn on to use the HDR mid-tone value below.", Kind.Toggle),
        new("HDRDisplayMidLuminance", Display, "HDR Mid-Tone Brightness", "Brightness of middle tones in HDR, in nits.", Kind.Number, 0, 1000, 1, Unit: "nits"),
        new("HDRUIUserOverride", Display, "Use My Own HDR Menu Brightness", "Turn on to use the HDR menu brightness below.", Kind.Toggle),
        new("HDRUILuminance", Display, "HDR Menu Brightness", "How bright menus and HUD look in HDR, in nits.", Kind.Number, 0, 1000, 1, Unit: "nits"),
        new("TextSizeScale", Display, "Text Size", "Size of menu text.", Kind.Choice, Options: Opt("Normal=Normal", "Large=Large", "SuperLarge=Extra Large")),
        new("StreamMode", Display, "Streamer Mode", "Changes the game to be safer for streaming.", Kind.Toggle),

        new("OverallVolume", Audio, "Master Volume", "Controls everything at once.", Kind.Percent),
        new("MusicVolume", Audio, "Music Volume", "", Kind.Percent),
        new("EffectVolume", Audio, "Sound Effects Volume", "Footsteps, weapons and world sounds.", Kind.Percent),
        new("DialogueVolume", Audio, "Voice Volume", "Character speech.", Kind.Percent),
        new("AmbientVolume", Audio, "Ambient Volume", "Background sounds like wind and crowds.", Kind.Percent),
        new("PadSpeakerVolume", Audio, "Controller Speaker Volume", "Sound from the speaker inside the controller.", Kind.Percent),
        new("MixingPreset", Audio, "Speaker Setup", "Pick what you listen on for the best sound balance.", Kind.Choice, Options: Opt("Speaker=Speakers", "Headphone=Headphones", "HomeTheater=Home Theater", "Television=TV Speakers")),
        new("DisabledMusic", Audio, "Turn Music Off", "Switches background music off completely.", Kind.Toggle),
        new("CombatAudioStylizationEnabled", Audio, "Stylized Combat Audio", "Adds dramatic audio effects during fights.", Kind.Toggle),
        new("ClashVolume", Audio, "Weapon Clash Volume", "Sound of blades hitting each other.", Kind.Percent),
        new("ClashBrightness", Audio, "Weapon Clash Sharpness", "How bright and sharp clash sounds are.", Kind.Percent),
        new("HitVolume", Audio, "Hit Volume", "Sound of hitting enemies.", Kind.Percent),
        new("HitHead", Audio, "Head Hit Volume", "Extra sound for hits that land on the head.", Kind.Percent),
        new("HitBrightness", Audio, "Hit Sharpness", "How bright and sharp hit sounds are.", Kind.Percent),
        new("HitVolumeDefaultMigrated", Audio, "Hit Volume: Default Applied", "Game bookkeeping. Leave this alone unless you want the game to reset hit volume.", Kind.Toggle),
        new("HitHeadDefaultMigrated", Audio, "Head Hit: Default Applied", "Game bookkeeping. Leave this alone unless you want the game to reset head hit volume.", Kind.Toggle),

        new("CombatAssistWithoutLock", Combat, "Combat Assist Without Lock-On", "Helps aim attacks even when you are not locked on.", Kind.Toggle),
        new("AutoSwitchOnTargetDeath", Combat, "Auto-Switch Target When Enemy Dies", "Jumps to the next enemy automatically.", Kind.Toggle),
        new("FocusWeakMode", Combat, "Focus On Weak Enemies", "Prefers weakened enemies when picking a target.", Kind.Toggle),
        new("MouseSwitchSensitivity", Combat, "Target Switch Sensitivity", "How easily the target changes when you nudge the stick or mouse.", Kind.Number, 0, 10, 0.1),

        new("HUDCharacterStateMode", Hud, "Character Status Bars", "When your health and energy bars are visible.", Kind.Choice, Options: Opt("AlwaysShow=Always show", "AutoHide=Hide when idle", "AlwaysHide=Always hide")),
        new("MonsterHealthBarMode", Hud, "Enemy Health Bars", "When enemy health bars are visible.", Kind.Choice, Options: Opt("AlwaysShow=Always show", "HideFullHealth=Hide at full health", "OnlyLockedTarget=Locked target only")),
        new("LowHealthWarningLevel", Hud, "Low Health Warning", "How strong the warning is when you are almost dead.", Kind.Choice, Options: Opt("Off=Off", "Low=Low", "Medium=Medium", "High=High")),
        new("LockMarkerVisible", Hud, "Show Lock-On Marker", "The marker over your locked target.", Kind.Toggle),
        new("SceneInteractPromptVisible", Hud, "Show Interact Prompts", "Button hints when you can interact with something.", Kind.Toggle),

        new("LookSensitivityHorizontal", Controls, "Camera Speed: Left / Right", "", Kind.Number, 0, 100, 1),
        new("LookSensitivityVertical", Controls, "Camera Speed: Up / Down", "", Kind.Number, 0, 100, 1),
        new("InvertHorizontalAxis", Controls, "Invert Camera Left / Right", "", Kind.Toggle),
        new("InvertVerticalAxis", Controls, "Invert Camera Up / Down", "", Kind.Toggle),
        new("CameraShakeScale", Controls, "Camera Shake", "How much the camera shakes during hits and events.", Kind.Percent),
        new("GamepadMoveStickDeadZone", Controls, "Left Stick Dead Zone", "Ignores tiny movements of the move stick. Raise this if your character drifts.", Kind.Percent),
        new("GamepadLookStickDeadZone", Controls, "Right Stick Dead Zone", "Ignores tiny movements of the camera stick. Raise this if the camera drifts.", Kind.Percent),
        new("ForceFeedbackScale", Controls, "Vibration Strength", "Controller rumble. 0% turns it off.", Kind.Percent, Max: 2),
        new("TriggerEffectStrength", Controls, "Adaptive Trigger Strength", "Resistance of the DualSense triggers.", Kind.Choice, Options: Opt("Off=Off", "Weak=Weak", "Medium=Medium", "Strong=Strong")),
        new("MotionIntensity", Controls, "Haptic Motion Intensity", "Strength of motion and haptic effects.", Kind.Choice, Options: Opt("Off=Off", "Weak=Weak", "Normal=Normal")),
        new("MotionMovementVibrationEnabled", Controls, "Footstep Vibration", "Controller vibrates as you move.", Kind.Toggle),
        new("GamepadPreset", Controls, "Button Layout", "Which controller button layout is used.", Kind.Choice, Options: Opt("Type1=Layout 1", "Type2=Layout 2", "Type3=Layout 3")),
        new("KeyBindingScheme", Controls, "Key Binding Set", "Which saved set of key bindings is active.", Kind.Choice, Options: Opt("DefaultPreset=Default", "Custom1=Custom 1", "Custom2=Custom 2")),

        new("EnableSubtitles", Dialogue, "Show Subtitles", "", Kind.Toggle),
        new("SubtitleTextSize", Dialogue, "Subtitle Size", "", Kind.Choice, Options: Opt("Normal=Normal", "Large=Large", "SuperLarge=Extra Large")),
        new("SubtitleBackgroundEnabled", Dialogue, "Subtitle Background", "Dark box behind subtitles so they are easier to read.", Kind.Toggle),
        new("AutoAdvanceDialogue", Dialogue, "Auto-Advance Dialogue", "Conversations move on by themselves.", Kind.Toggle),

        new("CultureName", Language, "Text Language", "Language of menus and subtitles.", Kind.Text, Options: Opt("en-us", "zh-Hans", "zh-Hant", "ja-JP", "ko-KR")),
        new("AudioCultureName", Language, "Voice Language", "Language of spoken dialogue.", Kind.Text, Options: Opt("English(US)")),
    };

    static readonly Dictionary<string, Setting> ByKey = All.ToDictionary(s => s.Key);

    public static Setting? Find(string key) => ByKey.GetValueOrDefault(key);
}
