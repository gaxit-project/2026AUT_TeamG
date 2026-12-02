using System.Collections.Generic;

namespace TeamG.Core
{
    /// <summary>
    /// 画面に出す文字の一覧（日本語 / 英語）。
    /// 文字を足すときは、ここに { "キー", ("日本語", "English") } を1行足す。
    /// 説明文はキーの後ろに ".desc" を付ける決まりにしている。
    /// </summary>
    public static class LocalizationTable
    {
        static readonly Dictionary<string, (string ja, string en)> table = new Dictionary<string, (string ja, string en)>
        {
            // ── タイトル ──
            { "title.start",    ("スタート", "START") },
            { "title.settings", ("設定", "SETTINGS") },
            { "title.quit",     ("おわる", "QUIT") },

            // ── 設定画面の枠 ──
            { "settings.title", ("設定", "SETTINGS") },
            { "tab.sound",      ("サウンド", "SOUND") },
            { "tab.controls",   ("操作", "CONTROLS") },
            { "tab.display",    ("画面", "DISPLAY") },
            { "tab.access",     ("あそびやすさ", "ACCESSIBILITY") },

            // ── 下の操作ガイド ──
            { "prompt.change",  ("変更", "Adjust") },
            { "prompt.back",    ("もどる", "Back") },
            { "prompt.tab",     ("タブ切り替え", "Switch Tab") },
            { "prompt.reset",   ("初期設定に戻す", "Restore Defaults") },
            { "reset.confirm",  ("もう一度押すと、すべての設定を初期値に戻します", "Press again to restore all settings to default") },
            { "reset.done",     ("初期設定に戻しました", "Settings restored to default") },

            // ── 共通 ──
            { "common.on",      ("オン", "ON") },
            { "common.off",     ("オフ", "OFF") },

            // ── サウンド ──
            { "sound.master",        ("全体の音量", "Master Volume") },
            { "sound.master.desc",   ("ゲーム全体の音の大きさを変えます。", "Adjusts the overall volume of the game.") },
            { "sound.bgm",           ("BGM の音量", "Music Volume") },
            { "sound.bgm.desc",      ("音楽の大きさを変えます。", "Adjusts the volume of the music.") },
            { "sound.se",            ("効果音の音量", "Sound Effects Volume") },
            { "sound.se.desc",       ("ボールが当たった音などの大きさを変えます。変えると試しに鳴ります。", "Adjusts the volume of sound effects. A sample plays when you change it.") },

            // ── 操作 ──
            { "controls.padSens",        ("パッドの視点感度", "Controller Camera Sensitivity") },
            { "controls.padSens.desc",   ("右スティックで視点を動かすときの速さです。", "How fast the camera turns with the right stick.") },
            { "controls.mouseSens",      ("マウスの視点感度", "Mouse Camera Sensitivity") },
            { "controls.mouseSens.desc", ("マウスで視点を動かすときの速さです。", "How fast the camera turns with the mouse.") },
            { "controls.invertY",        ("視点の上下反転", "Invert Camera Y-Axis") },
            { "controls.invertY.desc",   ("オンにすると、上に倒したときに下を向きます。", "When ON, pushing up looks down.") },
            { "controls.vibration",      ("振動", "Vibration") },
            { "controls.vibration.desc", ("ロデオの揺れに合わせて、コントローラーを振動させます。", "Makes the controller vibrate with the rodeo's movement.") },
            { "controls.vibStrength",    ("振動の強さ", "Vibration Strength") },
            { "controls.vibStrength.desc", ("コントローラーの振動の強さを変えます。", "Adjusts how strong the vibration is.") },

            // ── 画面 ──
            { "display.language",        ("言語 / Language", "Language / 言語") },
            { "display.language.desc",   ("画面に表示する言葉を切り替えます。", "Changes the language shown on screen.") },
            { "lang.ja",                 ("日本語", "日本語") },
            { "lang.en",                 ("English", "English") },
            { "display.screenMode",      ("画面モード", "Display Mode") },
            { "display.screenMode.desc", ("ウィンドウの表示のしかたです。ビルドしたゲームで反映されます。", "How the game window is shown. Applies in the built game.") },
            { "mode.borderless",         ("ボーダーレス", "Borderless") },
            { "mode.windowed",           ("ウィンドウ", "Windowed") },
            { "mode.fullscreen",         ("フルスクリーン", "Fullscreen") },
            { "display.resolution",      ("解像度", "Resolution") },
            { "display.resolution.desc", ("画面の細かさです。「自動」はモニターに合わせます。ビルドしたゲームで反映されます。", "Screen resolution. Auto matches your monitor. Applies in the built game.") },
            { "res.auto",                ("自動", "Auto") },
            { "display.quality",         ("画質", "Graphics Quality") },
            { "display.quality.desc",    ("見た目のきれいさです。動きが重いときは下げてください。", "Visual quality. Lower it if the game runs slowly.") },
            { "quality.default",         ("標準", "Default") },
            { "display.vsync",           ("垂直同期", "V-Sync") },
            { "display.vsync.desc",      ("画面のちらつきやズレを防ぎます。オンのときはフレームレート上限より優先されます。", "Prevents screen tearing. When ON, it takes priority over the frame rate limit.") },
            { "display.fps",             ("フレームレート上限", "Frame Rate Limit") },
            { "display.fps.desc",        ("1秒間に画面を描き直す回数の上限です。", "The maximum number of frames drawn per second.") },
            { "fps.unlimited",           ("上限なし", "Unlimited") },

            // ── あそびやすさ ──
            { "access.shake",            ("画面の揺れ", "Camera Shake") },
            { "access.shake.desc",       ("ロデオの揺れが視点に伝わる量です。酔いやすい人は下げてください。", "How much the rodeo's motion moves the camera. Lower it if you feel motion sick.") },
            { "access.reticleSize",      ("照準の大きさ", "Reticle Size") },
            { "access.reticleSize.desc", ("画面中央の照準の大きさを変えます。", "Changes the size of the aiming reticle.") },
            { "access.reticleColor",     ("照準の色", "Reticle Color") },
            { "access.reticleColor.desc", ("照準の色を変えます。背景に溶け込んで見えにくいときに。", "Changes the reticle color, in case it blends into the background.") },
            { "access.hud",              ("HUD の大きさ", "HUD Size") },
            { "access.hud.desc",         ("ラウンドや体力などの表示の大きさを変えます。", "Changes the size of on-screen information such as rounds and health.") },
            { "color.red",               ("赤", "Red") },
            { "color.white",             ("白", "White") },
            { "color.yellow",            ("黄", "Yellow") },
            { "color.cyan",              ("水色", "Cyan") },
            { "color.green",             ("緑", "Green") },
            { "color.magenta",           ("ピンク", "Magenta") },
        };

        public static bool TryGet(string key, string language, out string text)
        {
            if (table.TryGetValue(key, out var entry))
            {
                text = language == "en" ? entry.en : entry.ja;
                return true;
            }
            text = null;
            return false;
        }
    }
}
