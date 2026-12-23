using System.Collections.Generic;
using TeamG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TeamG.Gameplay
{
    /// <summary>画面の表示。部品は起動時にここで作る（シーンには置かない）</summary>
    public sealed class RaftHud : MonoBehaviour
    {
        [SerializeField] SeaState sea;
        [SerializeField] SeaSurface surface;
        [SerializeField] RaftFighter player;
        [SerializeField] RaftFighter enemy;
        [SerializeField] Transform view;

        static readonly Color Dark = new Color(0.02f, 0.07f, 0.11f, 0.72f);
        static readonly Color Warn = new Color(1f, 0.78f, 0.2f);
        static readonly Color Danger = new Color(1f, 0.36f, 0.28f);

        Font font;
        Canvas canvas;
        CanvasScaler scaler;
        GameObject play, menu;
        Image water, flash, shade, chargeRing, reticle, seaFill;
        Text message, subMessage, seaLabel, playerDamage, enemyDamage, playerWins, enemyWins, hint, balance;
        Text menuTitle, menuNote;
        readonly List<Text> menuItems = new List<Text>();
        float flashAlpha;
        float enemyPunch, playerPunch;

        void Awake()
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic UI", "Meiryo", "Hiragino Sans", "Noto Sans CJK JP" }, 40);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Build();
        }

        void OnEnable()
        {
            player.Damaged += OnPlayerDamaged;
            enemy.Damaged += OnEnemyDamaged;
        }

        void OnDisable()
        {
            player.Damaged -= OnPlayerDamaged;
            enemy.Damaged -= OnEnemyDamaged;
        }

        void OnPlayerDamaged(Vector3 direction, float strength)
        {
            flashAlpha = 0.25f + 0.3f * strength;
            playerPunch = 1f;
        }

        void OnEnemyDamaged(Vector3 direction, float strength) => enemyPunch = 1f;

        // ───────── 外から呼ぶもの ─────────

        public void ShowPlay(bool show) => play.SetActive(show);

        public void SetMessage(string main, string sub = "", Color? color = null)
        {
            message.text = main;
            message.color = color ?? Color.white;
            subMessage.text = sub;
        }

        public void SetWins(int playerCount, int enemyCount, int needed)
        {
            playerWins.text = Pips(playerCount, needed);
            enemyWins.text = Pips(enemyCount, needed);
        }

        static string Pips(int count, int needed)
            => new string('●', Mathf.Min(count, needed)) + new string('○', Mathf.Max(0, needed - count));

        public void SetHint(string text) => hint.text = text;

        public void ShowMenu(string title, string note, IReadOnlyList<string> labels, int selected, Color? titleColor = null)
        {
            menu.SetActive(true);
            menuTitle.text = title;
            menuTitle.color = titleColor ?? Color.white;
            menuNote.text = note;
            while (menuItems.Count < labels.Count)
            {
                Text item = MakeText(menu.transform, "Item", 46, new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -40f - 82f * menuItems.Count), new Vector2(760f, 70f));
                menuItems.Add(item);
            }
            for (int i = 0; i < menuItems.Count; i++)
            {
                bool used = i < labels.Count;
                menuItems[i].gameObject.SetActive(used);
                if (!used) continue;
                bool on = i == selected;
                menuItems[i].text = on ? $"▶ {labels[i]}" : labels[i];
                menuItems[i].color = on ? Warn : new Color(1f, 1f, 1f, 0.75f);
            }
        }

        public void HideMenu() => menu.SetActive(false);

        /// <summary>マウスが乗っている項目。なければ -1</summary>
        public int MenuItemAt(Vector2 screenPoint)
        {
            for (int i = 0; i < menuItems.Count; i++)
            {
                if (menuItems[i].gameObject.activeSelf &&
                    RectTransformUtility.RectangleContainsScreenPoint(menuItems[i].rectTransform, screenPoint)) return i;
            }
            return -1;
        }

        // ───────── 毎フレームの更新 ─────────

        void LateUpdate()
        {
            GameSettings settings = SettingsService.Current;
            scaler.referenceResolution = new Vector2(1920f, 1080f) / settings.hudScale;

            // 目が水の中に入ったら青くする
            bool under = play.activeSelf && view.position.y < surface.GetHeight(view.position, Time.time);
            water.enabled = under;

            flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.deltaTime * 1.2f);
            flash.color = new Color(1f, 0.15f, 0.1f, flashAlpha);

            if (!play.activeSelf) return;

            UpdateDamage(playerDamage, player, ref playerPunch);
            UpdateDamage(enemyDamage, enemy, ref enemyPunch);

            float charge = player.Thrower.Charge01;
            chargeRing.fillAmount = charge;
            chargeRing.color = charge >= 1f ? Danger : Warn;
            reticle.rectTransform.localScale = Vector3.one * settings.reticleSize;

            UpdateSea();
            UpdateBalance();
        }

        static void UpdateDamage(Text text, RaftFighter fighter, ref float punch)
        {
            punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 4f);
            text.text = $"{Mathf.RoundToInt(fighter.Damage)}<size=44>%</size>";
            text.color = Color.Lerp(Color.white, Danger, fighter.Damage / 120f);
            text.rectTransform.localScale = Vector3.one * (1f + 0.35f * punch);
        }

        void UpdateSea()
        {
            float rough = sea.Roughness;
            seaFill.rectTransform.anchorMax = new Vector2(rough, 1f);
            switch (sea.Phase)
            {
                case SeaPhase.Warning:
                    seaLabel.text = "大波が来る！";
                    seaLabel.color = Mathf.Repeat(Time.time * 4f, 1f) < 0.6f ? Warn : Color.white;
                    break;
                case SeaPhase.Rough:
                    seaLabel.text = "荒波！";
                    seaLabel.color = Color.Lerp(Danger, Color.white, 0.4f);
                    break;
                default:
                    seaLabel.text = rough > 0.35f ? "おさまってきた" : "おだやか";
                    seaLabel.color = Color.white;
                    break;
            }
            seaFill.color = Color.Lerp(new Color(0.3f, 0.8f, 0.85f), Danger, rough);
        }

        /// <summary>滑っているとき、スティックを倒す向きを矢印で教える</summary>
        void UpdateBalance()
        {
            Vector3 slide = player.Move.SlideAcceleration;
            bool show = player.Move.ControlEnabled && sea.Roughness > 0.3f && slide.magnitude > 0.9f;
            balance.enabled = show;
            if (!show) return;

            Vector3 local = Quaternion.Euler(0f, -view.eulerAngles.y, 0f) * -slide.normalized;
            var way = new Vector2(local.x, local.z);
            balance.rectTransform.anchoredPosition = way * 130f;
            balance.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg);
            balance.color = new Color(Warn.r, Warn.g, Warn.b, Mathf.InverseLerp(0.7f, 2f, slide.magnitude));
        }

        // ───────── 部品を作る ─────────

        void Build()
        {
            var root = new GameObject("RaftHudCanvas", typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            water = MakeFull(root.transform, "Water", new Color(0.01f, 0.20f, 0.29f, 0.88f));
            flash = MakeFull(root.transform, "Flash", Color.clear);

            play = MakeGroup(root.transform, "Play");
            Vector2 middle = new Vector2(0.5f, 0.5f);

            Sprite ring = MakeRing(128, 0.80f, 0.98f);
            Sprite dot = MakeRing(32, 0f, 0.9f);
            Image ringBack = MakeImage(play.transform, "RingBack", middle, Vector2.zero, new Vector2(64f, 64f), new Color(1f, 1f, 1f, 0.25f));
            ringBack.sprite = ring;
            chargeRing = MakeImage(play.transform, "Charge", middle, Vector2.zero, new Vector2(64f, 64f), Warn);
            chargeRing.sprite = ring;
            chargeRing.type = Image.Type.Filled;
            chargeRing.fillMethod = Image.FillMethod.Radial360;
            chargeRing.fillOrigin = (int)Image.Origin360.Top;
            chargeRing.fillAmount = 0f;
            reticle = MakeImage(play.transform, "Reticle", middle, Vector2.zero, new Vector2(10f, 10f), Color.white);
            reticle.sprite = dot;
            balance = MakeText(play.transform, "Balance", 54, middle, Vector2.zero, new Vector2(80f, 80f));
            balance.text = "▲";

            // 上：勝ち数と海のようす
            var top = new Vector2(0.5f, 1f);
            MakeImage(play.transform, "TopBack", top, new Vector2(0f, -62f), new Vector2(860f, 96f), Dark);
            MakeSide(top, new Vector2(-320f, -62f), player, out playerWins);
            MakeSide(top, new Vector2(320f, -62f), enemy, out enemyWins);
            seaLabel = MakeText(play.transform, "SeaLabel", 32, top, new Vector2(0f, -48f), new Vector2(380f, 48f));
            Image seaBack = MakeImage(play.transform, "SeaBack", top, new Vector2(0f, -86f), new Vector2(300f, 12f), new Color(1f, 1f, 1f, 0.2f));
            seaFill = MakeImage(seaBack.transform, "SeaFill", Vector2.zero, Vector2.zero, Vector2.zero, Color.white);
            seaFill.rectTransform.anchorMin = Vector2.zero;
            seaFill.rectTransform.offsetMin = Vector2.zero;
            seaFill.rectTransform.offsetMax = Vector2.zero;

            // 下：ダメージ
            playerDamage = MakeDamage(new Vector2(0f, 0f), new Vector2(210f, 120f), player);
            enemyDamage = MakeDamage(new Vector2(1f, 0f), new Vector2(-210f, 120f), enemy);
            MakeImage(play.transform, "HintBack", new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(1180f, 50f), Dark);
            hint = MakeText(play.transform, "Hint", 26, new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(1100f, 40f));

            message = MakeText(root.transform, "Message", 130, middle, new Vector2(0f, 170f), new Vector2(1800f, 180f));
            message.fontStyle = FontStyle.Bold;
            subMessage = MakeText(root.transform, "SubMessage", 44, middle, new Vector2(0f, 60f), new Vector2(1600f, 70f));

            menu = MakeGroup(root.transform, "Menu");
            shade = MakeFull(menu.transform, "Shade", new Color(0.01f, 0.05f, 0.09f, 0.5f));
            menuTitle = MakeText(menu.transform, "Title", 120, middle, new Vector2(0f, 230f), new Vector2(1800f, 170f));
            menuTitle.fontStyle = FontStyle.Bold;
            menuNote = MakeText(menu.transform, "Note", 34, middle, new Vector2(0f, 100f), new Vector2(1600f, 120f));
            menu.SetActive(false);
            play.SetActive(false);
        }

        void MakeSide(Vector2 anchor, Vector2 position, RaftFighter fighter, out Text wins)
        {
            Text label = MakeText(play.transform, "Name", 30, anchor, position + new Vector2(0f, 20f), new Vector2(220f, 42f));
            label.text = fighter.DisplayName;
            label.color = Color.Lerp(fighter.Color, Color.white, 0.45f);
            wins = MakeText(play.transform, "Wins", 34, anchor, position + new Vector2(0f, -20f), new Vector2(220f, 46f));
        }

        Text MakeDamage(Vector2 anchor, Vector2 position, RaftFighter fighter)
        {
            MakeImage(play.transform, "DamageBack", anchor, position, new Vector2(300f, 160f), Dark);
            Image bar = MakeImage(play.transform, "DamageBar", anchor, position + new Vector2(0f, 76f), new Vector2(300f, 8f), fighter.Color);
            bar.raycastTarget = false;
            Text label = MakeText(play.transform, "DamageName", 28, anchor, position + new Vector2(0f, 46f), new Vector2(280f, 40f));
            label.text = fighter.DisplayName;
            Text number = MakeText(play.transform, "Damage", 84, anchor, position + new Vector2(0f, -20f), new Vector2(290f, 110f));
            number.fontStyle = FontStyle.Bold;
            return number;
        }

        static GameObject MakeGroup(Transform parent, string objectName)
        {
            var group = new GameObject(objectName, typeof(RectTransform));
            group.transform.SetParent(parent, false);
            Stretch((RectTransform)group.transform);
            return group;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static Image MakeFull(Transform parent, string objectName, Color color)
        {
            Image image = MakeImage(parent, objectName, Vector2.zero, Vector2.zero, Vector2.zero, color);
            Stretch(image.rectTransform);
            return image;
        }

        static Image MakeImage(Transform parent, string objectName, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var child = new GameObject(objectName, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            Image image = child.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            Place(image.rectTransform, anchor, position, size);
            return image;
        }

        Text MakeText(Transform parent, string objectName, int size, Vector2 anchor, Vector2 position, Vector2 box)
        {
            var child = new GameObject(objectName, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            Text text = child.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            Outline outline = child.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0.05f, 0.08f, 0.8f);
            outline.effectDistance = new Vector2(2f, -2f);
            Place(text.rectTransform, anchor, position, box);
            return text;
        }

        static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        /// <summary>輪っか（内側 0 なら丸）の画像を計算で作る</summary>
        static Sprite MakeRing(int size, float inner, float outer)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            float soft = 2.5f / size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f).magnitude;
                    float a = Mathf.InverseLerp(outer + soft, outer - soft, d);
                    if (inner > 0f) a *= Mathf.InverseLerp(inner - soft, inner + soft, d);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
