using System.Linq;
using TeamG.Core;
using TeamG.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TeamG.EditorTools
{
    /// <summary>いかだバトルのシーン・マテリアル・ボールをまとめて作る。作る場所は Raft フォルダの中だけ</summary>
    public static class RaftSceneBuilder
    {
        const string Root = "Assets/_Project/Scripts/Runtime/Gameplay/Raft";
        const string ScenePath = Root + "/RaftBattle.unity";
        const string InputPath = "Assets/_Project/Settings/Input/InputSystem_Actions.inputactions";
        const string AudioPrefabPath = "Assets/_Project/Prefabs/System/audio_manager.prefab";
        const float RaftDistance = 16f;

        static readonly Color Blue = new Color(0.20f, 0.68f, 1f);
        static readonly Color Red = new Color(1f, 0.36f, 0.30f);

        [MenuItem("Tools/Raft/いかだバトルのシーンを作る")]
        static void BuildFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Raft] 再生を止めてから実行してください。");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("いかだバトル", "RaftBattle シーンを作り直します。\nシーンに加えた変更は消えます。", "作り直す", "やめる")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        [MenuItem("Tools/Raft/いかだバトルを開く")]
        static void Open()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                Debug.LogWarning("[Raft] 先に「いかだバトルのシーンを作る」を実行してください。");
                return;
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Root + "/Materials")) AssetDatabase.CreateFolder(Root, "Materials");

            Material wood = AssetDatabase.LoadAssetAtPath<Material>(Root + "/RaftMateriasl.mat");
            if (wood == null) wood = Lit("mat_raft_wood", new Color(0.55f, 0.36f, 0.22f));
            Material rope = Lit("mat_raft_rope", new Color(0.84f, 0.74f, 0.52f));
            Material blue = Lit("mat_raft_blue", Blue);
            Material red = Lit("mat_raft_red", Red);
            Material skin = Lit("mat_raft_skin", new Color(1f, 0.80f, 0.64f));
            Material dark = Lit("mat_raft_dark", new Color(0.10f, 0.11f, 0.14f));
            Material rock = Lit("mat_raft_rock", new Color(0.30f, 0.33f, 0.34f));
            Material ballMaterial = Lit("mat_raft_ball", new Color(1f, 0.86f, 0.25f), 0.7f);
            Material water = FromShader("mat_raft_sea", "RaftSea");
            Material sky = FromShader("mat_raft_sky", "RaftSky");
            Material particle = FromShader("mat_raft_particle", "RaftParticle");
            Material lineMaterial = FromShader("mat_raft_line", "RaftParticle");
            lineMaterial.SetFloat("_Round", 0f);
            PhysicsMaterial slippery = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(Root + "/New Physics Material.physicMaterial");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // シーンを切り替えると、読み込んだプレハブが片付けられることがあるので、切り替えた後に作る
            RaftBall ballPrefab = BuildBall(ballMaterial, lineMaterial);

            // 光と海
            var sunObject = new GameObject("Sun");
            sunObject.transform.rotation = Quaternion.Euler(34f, 115f, 0f);
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.intensity = 1.5f;

            var seaObject = new GameObject("Sea");
            SeaState sea = seaObject.AddComponent<SeaState>();
            SeaSurface surface = seaObject.AddComponent<SeaSurface>();
            MeshRenderer seaRenderer = seaObject.GetComponent<MeshRenderer>();
            seaRenderer.sharedMaterial = water;
            seaRenderer.shadowCastingMode = ShadowCastingMode.Off;
            Set(surface, "sea", sea);
            SeaAtmosphere atmosphere = seaObject.AddComponent<SeaAtmosphere>();
            Set(atmosphere, "sea", sea);
            Set(atmosphere, "sunLight", sun);

            // いかだ
            RaftMotion raftA = BuildRaft("Raft_Player", Vector3.zero, Quaternion.identity, wood, rope, blue);
            RaftMotion raftB = BuildRaft("Raft_Enemy", new Vector3(0f, 0f, RaftDistance), Quaternion.Euler(0f, 180f, 0f), wood, rope, red);

            // 自分と相手
            RaftFighter player = BuildFighter("Player", new Vector3(0f, 1.75f, 0f), Quaternion.identity, "あなた", Blue, sea, surface, slippery);
            RaftFighter enemy = BuildFighter("Enemy", new Vector3(0f, 1.75f, RaftDistance), Quaternion.Euler(0f, 180f, 0f), "あいて", Red, sea, surface, slippery);

            Camera playerCamera = BuildCamera("Main Camera", player.transform, new Vector3(0f, 0.6f, 0f));
            playerCamera.gameObject.AddComponent<AudioListener>();
            FirstPersonView view = playerCamera.gameObject.AddComponent<FirstPersonView>();
            Set(view, "lookAction", Action("Look"));
            Set(view, "raft", raftA.transform);

            Transform playerHand = Empty("Hand", playerCamera.transform, new Vector3(0.6f, -0.40f, 1.1f));
            Shape(PrimitiveType.Sphere, "Fist", playerHand, new Vector3(0.05f, -0.24f, 0f), new Vector3(0.13f, 0.12f, 0.16f), skin);
            BuildBody(enemy, red, skin, dark, rope, out Transform enemyVisual, out Transform enemyHand);
            Set(enemy, "visual", enemyVisual);
            BuildBody(player, blue, skin, dark, rope, out Transform playerVisual, out _);   // 一人称では影だけ見える
            Set(player, "visual", playerVisual);
            Set(player, "firstPersonHand", playerHand.gameObject);

            SetThrower(player, ballPrefab, playerHand, surface, new Vector3(0.05f, 0.10f, -0.25f));
            SetThrower(enemy, ballPrefab, enemyHand, surface, new Vector3(0.05f, 0.55f, -0.35f));

            Set(player.GetComponent<RaftPlayerMove>(), "moveAction", Action("Move"));
            Set(player.GetComponent<RaftPlayerMove>(), "view", playerCamera.transform);
            var held = new SerializedObject(player.GetComponent<RaftThrower>());
            held.FindProperty("heldScale").floatValue = 0.55f;   // 目の前なので小さく見せる
            held.ApplyModifiedPropertiesWithoutUndo();
            SetRiders(raftA, sea, surface, player.transform);
            SetRiders(raftB, sea, surface, enemy.transform);

            LineRenderer line = new GameObject("AimLine").AddComponent<LineRenderer>();
            line.sharedMaterial = lineMaterial;
            line.widthCurve = AnimationCurve.Linear(0f, 0.03f, 1f, 0.14f);
            line.startColor = new Color(1f, 1f, 1f, 0.15f);
            line.endColor = new Color(1f, 0.9f, 0.35f, 0.9f);
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.enabled = false;

            RaftPlayerControl control = player.gameObject.AddComponent<RaftPlayerControl>();
            Set(control, "throwAction", Action("Throw"));
            Set(control, "view", view);
            Set(control, "surface", surface);
            Set(control, "line", line);

            RaftEnemyAI ai = enemy.gameObject.AddComponent<RaftEnemyAI>();
            Set(ai, "target", player);
            Set(ai, "sea", sea);
            RaftEnemyAI auto = player.gameObject.AddComponent<RaftEnemyAI>();
            Set(auto, "target", enemy);
            Set(auto, "sea", sea);
            auto.enabled = false;

            // 遠くの岩（傾きが分かる目印）
            Transform rocks = new GameObject("Rocks").transform;
            Rock(rocks, new Vector3(-55f, -2f, 95f), new Vector3(26f, 20f, 18f), rock);
            Rock(rocks, new Vector3(-34f, -2f, 108f), new Vector3(14f, 10f, 12f), rock);
            Rock(rocks, new Vector3(70f, -3f, 120f), new Vector3(34f, 28f, 22f), rock);
            Rock(rocks, new Vector3(85f, -2f, -30f), new Vector3(20f, 14f, 24f), rock);
            Rock(rocks, new Vector3(-90f, -2f, -20f), new Vector3(24f, 18f, 20f), rock);

            // 進行・表示・演出
            Camera titleCamera = BuildCamera("Title Camera", null, new Vector3(-16f, 5.5f, -4f));
            titleCamera.transform.LookAt(new Vector3(0f, 0.5f, RaftDistance * 0.5f));

            var game = new GameObject("RaftGame");
            RaftHud hud = game.AddComponent<RaftHud>();
            Set(hud, "sea", sea);
            Set(hud, "surface", surface);
            Set(hud, "player", player);
            Set(hud, "enemy", enemy);
            Set(hud, "view", playerCamera.transform);

            RaftFx fx = new GameObject("RaftFx").AddComponent<RaftFx>();
            Set(fx, "particleMaterial", particle);
            Set(fx, "sea", sea);
            Set(fx, "surface", surface);
            SetArray(fx, "rafts", raftA.transform, raftB.transform);

            RaftAudio audio = new GameObject("RaftAudio").AddComponent<RaftAudio>();
            Set(audio, "sea", sea);

            RaftMatch match = game.AddComponent<RaftMatch>();
            Set(match, "player", player);
            Set(match, "enemy", enemy);
            Set(match, "playerControl", control);
            Set(match, "view", view);
            Set(match, "enemyAI", ai);
            Set(match, "sea", sea);
            Set(match, "hud", hud);
            Set(match, "playerCamera", playerCamera);
            Set(match, "titleCamera", titleCamera);
            Set(match, "autoPlayer", auto);

            var audioPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AudioPrefabPath);
            if (audioPrefab != null)
            {
                PrefabUtility.InstantiatePrefab(audioPrefab);
                SceneBgm bgm = game.AddComponent<SceneBgm>();
                var serialized = new SerializedObject(bgm);
                serialized.FindProperty("bgmName").stringValue = "bgm_battle";
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            atmosphere.Apply(0f);

            AssetDatabase.SaveAssets();
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log(saved ? "[Raft] 完成しました。再生ボタンで遊べます。" : "[Raft] シーンを保存できませんでした。");
        }

        // ───────── 部品 ─────────

        static RaftMotion BuildRaft(string name, Vector3 position, Quaternion rotation, Material wood, Material rope, Material team)
        {
            var root = new GameObject(name);
            root.transform.SetPositionAndRotation(position, rotation);
            Rigidbody body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            Transform deck = Empty("Deck", root.transform, Vector3.zero);
            deck.gameObject.AddComponent<BoxCollider>().size = new Vector3(8f, 0.4f, 8f);

            Transform looks = Empty("Looks", root.transform, Vector3.zero);
            for (int i = 0; i < 9; i++)
            {
                Transform log = Shape(PrimitiveType.Cylinder, "Log", looks, new Vector3((i - 4) * 0.89f, 0f, 0f),
                    new Vector3(0.9f, 4f + (i % 3) * 0.06f, 0.42f), wood);
                log.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            foreach (float z in new[] { -2.7f, 0f, 2.7f })
            {
                Shape(PrimitiveType.Cube, "Rope", looks, new Vector3(0f, 0.205f, z), new Vector3(8.02f, 0.05f, 0.16f), rope);
            }
            // 縁の色：一人称でも端が分かるようにする
            foreach (float side in new[] { -3.9f, 3.9f })
            {
                Shape(PrimitiveType.Cube, "Edge", looks, new Vector3(side, 0.22f, 0f), new Vector3(0.2f, 0.07f, 8f), team);
                Shape(PrimitiveType.Cube, "Edge", looks, new Vector3(0f, 0.22f, side), new Vector3(8f, 0.07f, 0.2f), team);
            }
            foreach (float x in new[] { -3.8f, 3.8f })
            {
                Shape(PrimitiveType.Cylinder, "Pole", looks, new Vector3(x, 1.1f, -3.8f), new Vector3(0.1f, 0.95f, 0.1f), wood);
                Shape(PrimitiveType.Cube, "Flag", looks, new Vector3(x - Mathf.Sign(x) * 0.36f, 1.78f, -3.8f), new Vector3(0.7f, 0.42f, 0.03f), team);
            }
            return root.AddComponent<RaftMotion>();
        }

        static RaftFighter BuildFighter(string name, Vector3 position, Quaternion rotation, string label, Color color,
            SeaState sea, SeaSurface surface, PhysicsMaterial slippery)
        {
            var root = new GameObject(name);
            root.transform.SetPositionAndRotation(position, rotation);
            CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = 2f;
            capsule.radius = 0.5f;
            capsule.sharedMaterial = slippery;
            Rigidbody body = root.AddComponent<Rigidbody>();
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            Set(root.AddComponent<RaftPlayerMove>(), "sea", sea);
            RaftFighter fighter = root.AddComponent<RaftFighter>();
            var serialized = new SerializedObject(fighter);
            serialized.FindProperty("displayName").stringValue = label;
            serialized.FindProperty("color").colorValue = color;
            serialized.FindProperty("surface").objectReferenceValue = surface;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<RaftThrower>();
            return fighter;
        }

        static void BuildBody(RaftFighter fighter, Material team, Material skin, Material dark, Material belt,
            out Transform visual, out Transform hand)
        {
            visual = Empty("Visual", fighter.transform, new Vector3(0f, -1f, 0f));   // 足元を軸に傾く
            Shape(PrimitiveType.Capsule, "Body", visual, new Vector3(0f, 0.85f, 0f), new Vector3(0.78f, 0.55f, 0.62f), team);
            Shape(PrimitiveType.Cylinder, "Belt", visual, new Vector3(0f, 0.66f, 0f), new Vector3(0.82f, 0.05f, 0.66f), belt);
            Shape(PrimitiveType.Sphere, "Head", visual, new Vector3(0f, 1.62f, 0f), Vector3.one * 0.62f, skin);
            Shape(PrimitiveType.Cylinder, "HatBrim", visual, new Vector3(0f, 1.80f, 0f), new Vector3(0.82f, 0.025f, 0.82f), team);
            Shape(PrimitiveType.Sphere, "HatTop", visual, new Vector3(0f, 1.82f, 0f), new Vector3(0.56f, 0.42f, 0.56f), team);
            foreach (float x in new[] { -1f, 1f })
            {
                Shape(PrimitiveType.Sphere, "Eye", visual, new Vector3(x * 0.12f, 1.64f, 0.285f), new Vector3(0.08f, 0.12f, 0.06f), dark);
                Shape(PrimitiveType.Capsule, "Leg", visual, new Vector3(x * 0.19f, 0.26f, 0f), new Vector3(0.24f, 0.27f, 0.24f), dark);
            }
            Transform left = Shape(PrimitiveType.Capsule, "ArmL", visual, new Vector3(-0.46f, 0.98f, 0.1f), new Vector3(0.18f, 0.3f, 0.18f), skin);
            left.localRotation = Quaternion.Euler(-25f, 0f, -20f);

            hand = Empty("Hand", visual, new Vector3(0.52f, 1.35f, 0.32f));
            Transform right = Shape(PrimitiveType.Capsule, "ArmR", hand, new Vector3(-0.04f, -0.36f, -0.12f), new Vector3(0.18f, 0.3f, 0.18f), skin);
            right.localRotation = Quaternion.Euler(20f, 0f, 0f);
        }

        static RaftBall BuildBall(Material material, Material trailMaterial)
        {
            const string path = Root + "/raft_ball.prefab";
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(ball.GetComponent<Collider>());
            ball.name = "raft_ball";
            ball.transform.localScale = Vector3.one * 0.44f;
            ball.GetComponent<MeshRenderer>().sharedMaterial = material;
            TrailRenderer trail = ball.AddComponent<TrailRenderer>();
            trail.sharedMaterial = trailMaterial;
            trail.time = 0.28f;
            trail.widthCurve = AnimationCurve.Linear(0f, 0.34f, 1f, 0f);
            trail.shadowCastingMode = ShadowCastingMode.Off;
            ball.AddComponent<RaftBall>();
            PrefabUtility.SaveAsPrefabAsset(ball, path);
            Object.DestroyImmediate(ball);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<RaftBall>();
        }

        static Camera BuildCamera(string name, Transform parent, Vector3 localPosition)
        {
            var cameraObject = new GameObject(name) { tag = "MainCamera" };
            cameraObject.transform.SetParent(parent, false);
            cameraObject.transform.localPosition = localPosition;
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 70f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 1000f;
            return camera;
        }

        static void Rock(Transform parent, Vector3 position, Vector3 size, Material material)
        {
            Transform rock = Shape(PrimitiveType.Sphere, "Rock", parent, position, size, material);
            rock.localRotation = Quaternion.Euler(position.x, position.z * 3f, position.x * 0.3f);
        }

        static Transform Empty(string name, Transform parent, Vector3 localPosition)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = localPosition;
            return child;
        }

        static Transform Shape(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(shape.GetComponent<Collider>());   // 見た目だけ
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            shape.GetComponent<MeshRenderer>().sharedMaterial = material;
            return shape.transform;
        }

        // ───────── 設定 ─────────

        static void SetThrower(RaftFighter fighter, RaftBall ball, Transform hand, SeaSurface surface, Vector3 offset)
        {
            var serialized = new SerializedObject(fighter.GetComponent<RaftThrower>());
            serialized.FindProperty("ballPrefab").objectReferenceValue = ball;
            serialized.FindProperty("hand").objectReferenceValue = hand;
            serialized.FindProperty("surface").objectReferenceValue = surface;
            serialized.FindProperty("chargeOffset").vector3Value = offset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetRiders(RaftMotion raft, SeaState sea, SeaSurface surface, Transform rider)
        {
            Set(raft, "sea", sea);
            Set(raft, "surface", surface);
            SetArray(raft, "riders", rider);
        }

        static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null || value == null)
            {
                Debug.LogError($"[Raft] {target.GetType().Name} の {field} を設定できませんでした。", target);
                return;
            }
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(Object target, string field, params Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static InputActionReference Action(string name)
            => AssetDatabase.LoadAllAssetsAtPath(InputPath).OfType<InputActionReference>()
                .FirstOrDefault(r => r.action != null && r.action.name == name && r.action.actionMap.name == "Player");

        /// <summary>すでにあるマテリアルは作り直さない（色を変えていても消えない）</summary>
        static Material Lit(string name, Color color, float smoothness = 0.2f)
        {
            string path = $"{Root}/Materials/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Material FromShader(string name, string shaderFile)
        {
            string path = $"{Root}/Materials/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(AssetDatabase.LoadAssetAtPath<Shader>($"{Root}/Shaders/{shaderFile}.shader"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
