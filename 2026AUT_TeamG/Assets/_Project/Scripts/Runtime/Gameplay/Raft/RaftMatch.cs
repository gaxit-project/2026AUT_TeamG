using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TeamG.Gameplay
{
    /// <summary>試合の流れ：タイトル → カウントダウン → 対戦 → 判定 → 結果。シーンは読み直さない</summary>
    public sealed class RaftMatch : MonoBehaviour
    {
        enum State { Title, Fighting, Result }

        struct MenuItem
        {
            public Func<string> Label;
            public Action Confirm;
            public Action<int> Change;   // 左右で値を変える項目だけ
        }

        [SerializeField] RaftFighter player;
        [SerializeField] RaftFighter enemy;
        [SerializeField] RaftPlayerControl playerControl;
        [SerializeField] FirstPersonView view;
        [SerializeField] RaftEnemyAI enemyAI;
        [SerializeField] SeaState sea;
        [SerializeField] RaftHud hud;
        [SerializeField] Camera playerCamera;
        [SerializeField] Camera titleCamera;

        [Header("ルール")]
        [SerializeField] int roundsToWin = 2;
        [SerializeField] int countdownSeconds = 3;
        [SerializeField] float roundEndSeconds = 2.8f;
        [SerializeField] RaftDifficulty difficulty = RaftDifficulty.Normal;

        [Header("テスト用")]
        [SerializeField, Tooltip("オンにすると、自分も CPU が動かす")] RaftEnemyAI autoPlayer;
        [SerializeField] bool autoPlay;

        static readonly string[] DifficultyNames = { "よわい", "ふつう", "つよい" };

        readonly List<MenuItem> items = new List<MenuItem>();
        readonly List<string> labels = new List<string>();
        RaftMenuInput input;
        MatchRules rules;
        Coroutine flow;
        State state;
        string menuTitle, menuNote;
        Color menuColor;
        int selected;
        bool menuOpen;
        bool paused;
        bool playing;
        int openedFrame;

        void Awake() => input = new RaftMenuInput();

        void Start()
        {
            player.Fell += OnSomeoneFell;
            enemy.Fell += OnSomeoneFell;
            sea.PhaseChanged += OnSeaChanged;
            ShowTitle();
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            player.Fell -= OnSomeoneFell;
            enemy.Fell -= OnSomeoneFell;
            sea.PhaseChanged -= OnSeaChanged;
            input.Dispose();
        }

        void OnSomeoneFell()
        {
            if (RaftAudio.Instance != null) RaftAudio.Instance.PlaySplash();
            foreach (RaftFighter fighter in new[] { player, enemy })
            {
                if (fighter.HasFallen && RaftFx.Instance != null) RaftFx.Instance.Splash(fighter.Position, 1f);
            }
        }

        void OnSeaChanged(SeaPhase phase)
        {
            if (playing && phase == SeaPhase.Warning && RaftAudio.Instance != null) RaftAudio.Instance.PlayBeep();
        }

        // ───────── 場面 ─────────

        void ShowTitle()
        {
            StopFlow();
            state = State.Title;
            Resume();
            ResetFighters();
            UseTitleCamera(true);
            hud.ShowPlay(false);
            hud.SetMessage("");

            items.Clear();
            items.Add(new MenuItem { Label = () => "はじめる", Confirm = StartMatch });
            items.Add(new MenuItem
            {
                Label = () => $"相手の強さ　◀ {DifficultyNames[(int)difficulty]} ▶",
                Confirm = () => ChangeDifficulty(1),
                Change = ChangeDifficulty,
            });
            items.Add(new MenuItem { Label = () => "ゲームを終わる", Confirm = Quit });
            OpenMenu("いかだバトル", "ボールをぶつけて、相手を海に落とせ！", Color.white);
        }

        void ChangeDifficulty(int step)
        {
            int count = DifficultyNames.Length;
            difficulty = (RaftDifficulty)(((int)difficulty + step + count) % count);
        }

        void StartMatch()
        {
            StopFlow();
            Resume();
            CloseMenu();
            rules = new MatchRules(2, roundsToWin);
            enemyAI.Difficulty = difficulty;
            state = State.Fighting;
            flow = StartCoroutine(PlayMatch());
        }

        IEnumerator PlayMatch()
        {
            UseTitleCamera(false);
            hud.ShowPlay(true);

            while (!rules.IsOver)
            {
                // ① 準備
                ResetFighters();
                hud.SetWins(rules.GetWins(0), rules.GetWins(1), roundsToWin);
                hud.SetMessage($"ラウンド {rules.Round}", $"先に {roundsToWin} 回落とした方の勝ち");
                yield return new WaitForSeconds(1.4f);

                // ② カウントダウン
                for (int i = countdownSeconds; i > 0; i--)
                {
                    hud.SetMessage(i.ToString());
                    if (RaftAudio.Instance != null) RaftAudio.Instance.PlayBeep();
                    yield return new WaitForSeconds(0.8f);
                }

                // ③ 対戦
                SetPlaying(true);
                hud.SetMessage("はじめ！");
                if (RaftAudio.Instance != null) RaftAudio.Instance.PlayGo();
                float hideAt = Time.time + 0.8f;
                bool hidden = false;
                while (!player.HasFallen && !enemy.HasFallen)
                {
                    if (!hidden && Time.time > hideAt)
                    {
                        hidden = true;
                        hud.SetMessage("");
                    }
                    yield return null;
                }

                // ④ 判定。ほぼ同時に落ちたら引き分け
                yield return new WaitForSeconds(0.25f);
                SetPlaying(false);
                int winner = player.HasFallen && enemy.HasFallen ? -1 : player.HasFallen ? 1 : 0;
                rules.FinishRound(winner);
                hud.SetWins(rules.GetWins(0), rules.GetWins(1), roundsToWin);
                if (winner < 0) hud.SetMessage("引き分け", "2人とも海へ…");
                else if (winner == 0) hud.SetMessage("落とした！", "", player.Color);
                else hud.SetMessage("落とされた…", "", enemy.Color);
                yield return new WaitForSeconds(roundEndSeconds);
            }

            ShowResult();
        }

        void ShowResult()
        {
            flow = null;
            state = State.Result;
            bool won = rules.Winner == 0;
            ResetFighters();
            UseTitleCamera(true);
            hud.ShowPlay(false);
            hud.SetMessage("");

            items.Clear();
            items.Add(new MenuItem { Label = () => "もう一度", Confirm = StartMatch });
            items.Add(new MenuItem { Label = () => "タイトルへ", Confirm = ShowTitle });
            OpenMenu(won ? "勝ち！" : "負け…",
                $"{player.DisplayName}  {rules.GetWins(0)} - {rules.GetWins(1)}  {enemy.DisplayName}",
                won ? player.Color : enemy.Color);
        }

        void ResetFighters()
        {
            SetPlaying(false);
            RaftBall.RemoveAll();
            player.ResetForRound();
            enemy.ResetForRound();
            view.ResetView();
            enemyAI.ResetForRound();
            if (autoPlayer != null) autoPlayer.ResetForRound();
        }

        void SetPlaying(bool value)
        {
            playing = value;
            bool auto = autoPlay && autoPlayer != null;
            sea.SetCycling(value);
            player.Move.ControlEnabled = value && !player.HasFallen;
            enemy.Move.ControlEnabled = value && !enemy.HasFallen;
            playerControl.CanThrow = value && !auto;
            playerControl.enabled = !auto;
            enemyAI.Active = value;
            if (autoPlayer != null)
            {
                autoPlayer.enabled = auto;
                autoPlayer.Active = value && auto;
            }
        }

        void UseTitleCamera(bool title)
        {
            titleCamera.enabled = title;
            playerCamera.enabled = !title;
            player.SetFirstPerson(!title);
            view.enabled = !title;   // オフの間はマウスカーソルが出る
        }

        void StopFlow()
        {
            if (flow != null) StopCoroutine(flow);
            flow = null;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ───────── ポーズ ─────────

        void Pause()
        {
            paused = true;
            Time.timeScale = 0f;
            view.enabled = false;
            items.Clear();
            items.Add(new MenuItem { Label = () => "つづける", Confirm = ClosePause });
            items.Add(new MenuItem { Label = () => "最初からやり直す", Confirm = StartMatch });
            items.Add(new MenuItem { Label = () => "タイトルへ", Confirm = ShowTitle });
            OpenMenu("ポーズ", "", Color.white);
        }

        void ClosePause()
        {
            Resume();
            CloseMenu();
            view.enabled = true;
        }

        void Resume()
        {
            paused = false;
            Time.timeScale = 1f;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && state == State.Fighting && !paused && !autoPlay && !Application.isEditor) Pause();
        }

        // ───────── メニュー ─────────

        void OpenMenu(string title, string note, Color color)
        {
            menuOpen = true;
            menuTitle = title;
            menuNote = note;
            menuColor = color;
            selected = 0;
            openedFrame = Time.frameCount;
        }

        void CloseMenu()
        {
            menuOpen = false;
            hud.HideMenu();
        }

        void Update()
        {
            input.UpdateDevice();
            hud.SetHint(input.UsingPad
                ? "左スティック：移動　　右スティック：視点　　RT 長押し：溜めて投げる　　LT / B：やめる　　START：ポーズ"
                : "WASD：移動　　マウス：視点　　左クリック長押し：溜めて投げる　　右クリック：やめる　　ESC：ポーズ");

            if (state == State.Fighting && input.Pause)
            {
                if (paused) ClosePause();
                else Pause();
                return;
            }

            if (menuOpen) UpdateMenu();
            if (state != State.Fighting) OrbitTitleCamera();
        }

        void UpdateMenu()
        {
            int before = selected;
            selected = (selected + input.Vertical + items.Count) % items.Count;

            int hover = input.UsingPad ? -1 : hud.MenuItemAt(input.Pointer);
            if (hover >= 0 && input.PointerMoved) selected = hover;
            if (selected != before && RaftAudio.Instance != null) RaftAudio.Instance.PlayBeep();

            if (input.Horizontal != 0) items[selected].Change?.Invoke(input.Horizontal);

            labels.Clear();
            foreach (MenuItem item in items) labels.Add(item.Label());
            hud.ShowMenu(menuTitle, menuNote, labels, selected, menuColor);

            // メニューを開いたのと同じフレームの入力で、そのまま決定しない
            if (Time.frameCount == openedFrame) return;
            if (input.Confirm || (input.Click && hover >= 0))
            {
                if (RaftAudio.Instance != null) RaftAudio.Instance.PlayGo();
                items[selected].Confirm();
            }
        }

        void OrbitTitleCamera()
        {
            Vector3 center = (player.Home + enemy.Home) * 0.5f;
            Quaternion turn = Quaternion.Euler(0f, 60f + Time.unscaledTime * 5f, 0f);
            Transform cam = titleCamera.transform;
            cam.position = center + turn * new Vector3(0f, 5.5f, -19f);
            cam.LookAt(center + Vector3.up * 0.5f);
        }
    }
}
