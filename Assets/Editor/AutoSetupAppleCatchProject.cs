#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using AppleCatch3D;

namespace AppleCatch3D.Editor
{
    /// <summary>
    /// 專案開啟自動建置腳本：
    /// 首次在 Unity 開啟專案時自動建立 Tag (Apple, Bomb)、材質、Apple/Bomb 3D Prefab、
    /// 3x3 九宮格舞台、Directional Light 陰影、籐籃、Factory、GameDirector 與完整 UI 場景。
    /// 也可從上方功能表「AppleCatch > 一鍵重建完整 3D 遊戲場景」隨時重新生成。
    /// </summary>
    [InitializeOnLoad]
    public static class AutoSetupAppleCatchProject
    {
        private const string ScenePath = "Assets/Scenes/GameScene.unity";
        private const string ApplePrefabPath = "Assets/Prefabs/Apple.prefab";
        private const string BombPrefabPath = "Assets/Prefabs/Bomb.prefab";
        private const string CoverTexturePath = "Assets/Textures/CoverOrchard25D.jpg";
        private const string WoodPlankTexturePath = "Assets/Textures/WoodButtonPlank.png";
        private const string SessionKey = "AppleCatch3D_AutoSetupDone";

        static AutoSetupAppleCatchProject()
        {
            EditorApplication.delayCall += () =>
            {
                if (SessionState.GetBool(SessionKey, false)) return;
                SessionState.SetBool(SessionKey, true);

                if (!File.Exists(ScenePath) || !File.Exists(ApplePrefabPath) || !File.Exists(BombPrefabPath))
                {
                    BuildCompleteProject();
                }
            };
        }

        [MenuItem("AppleCatch/一鍵重建完整 3D 遊戲場景與 Prefab")]
        public static void BuildCompleteProject()
        {
            EnsureFolder("Assets/Materials");
            EnsureFolder("Assets/Prefabs");
            EnsureFolder("Assets/Scenes");
            EnsureFolder("Assets/Textures");

            // 1. 註冊 Tag: Apple, Bomb
            EnsureTag("Apple");
            EnsureTag("Bomb");

            // 2. 建立 PBR 材質（含 3D 蘋果園背景材質）
            Material matGround = CreateOrLoadMaterial("Assets/Materials/MeadowGround.mat", new Color(0.46f, 0.70f, 0.30f), 0.12f, 0.0f);
            Material matHill = CreateOrLoadMaterial("Assets/Materials/OrchardHill.mat", new Color(0.56f, 0.78f, 0.34f), 0.10f, 0.0f);
            Material matTreeTrunk = CreateOrLoadMaterial("Assets/Materials/TreeTrunk.mat", new Color(0.42f, 0.26f, 0.13f), 0.15f, 0.0f);
            Material matTreeLeafLight = CreateOrLoadMaterial("Assets/Materials/TreeLeafLight.mat", new Color(0.24f, 0.62f, 0.22f), 0.25f, 0.0f);
            Material matTreeLeafDark = CreateOrLoadMaterial("Assets/Materials/TreeLeafDark.mat", new Color(0.15f, 0.46f, 0.16f), 0.22f, 0.0f);
            Material matFenceWood = CreateOrLoadMaterial("Assets/Materials/FenceWood.mat", new Color(0.58f, 0.38f, 0.20f), 0.20f, 0.02f);
            Material matCrateWood = CreateOrLoadMaterial("Assets/Materials/CrateWood.mat", new Color(0.68f, 0.46f, 0.24f), 0.24f, 0.02f);
            Material matCloud = CreateOrLoadMaterial("Assets/Materials/CloudWhite.mat", new Color(0.97f, 0.99f, 1.0f), 0.15f, 0.0f);
            Material matFlowerYellow = CreateOrLoadMaterial("Assets/Materials/FlowerYellow.mat", new Color(0.98f, 0.84f, 0.24f), 0.35f, 0.0f);
            Material matFlowerWhite = CreateOrLoadMaterial("Assets/Materials/FlowerWhite.mat", new Color(0.98f, 0.98f, 0.96f), 0.35f, 0.0f);

            Material matFrame = CreateOrLoadMaterial("Assets/Materials/StageFrame.mat", new Color(0.36f, 0.23f, 0.13f), 0.25f, 0.05f);
            Material matTileLight = CreateOrLoadMaterial("Assets/Materials/TileLight.mat", new Color(0.91f, 0.81f, 0.65f), 0.3f, 0.02f);
            Material matTileDark = CreateOrLoadMaterial("Assets/Materials/TileDark.mat", new Color(0.82f, 0.68f, 0.48f), 0.28f, 0.02f);
            Material matBasket = CreateOrLoadMaterial("Assets/Materials/BasketRattan.mat", new Color(0.76f, 0.52f, 0.28f), 0.22f, 0.05f);
            Material matBasketRim = CreateOrLoadMaterial("Assets/Materials/BasketRim.mat", new Color(0.49f, 0.29f, 0.13f), 0.28f, 0.08f);
            Material matAppleRed = CreateOrLoadMaterial("Assets/Materials/AppleRed.mat", new Color(0.86f, 0.16f, 0.16f), 0.78f, 0.05f);
            Material matAppleStem = CreateOrLoadMaterial("Assets/Materials/AppleStem.mat", new Color(0.36f, 0.22f, 0.11f), 0.15f, 0.0f);
            Material matAppleLeaf = CreateOrLoadMaterial("Assets/Materials/AppleLeaf.mat", new Color(0.14f, 0.65f, 0.28f), 0.45f, 0.02f);
            Material matBombIron = CreateOrLoadMaterial("Assets/Materials/BombIron.mat", new Color(0.14f, 0.16f, 0.20f), 0.55f, 0.72f);
            Material matBombCollar = CreateOrLoadMaterial("Assets/Materials/BombCollar.mat", new Color(0.82f, 0.64f, 0.28f), 0.72f, 0.85f);
            Material matBombSpark = CreateOrLoadMaterial("Assets/Materials/BombSpark.mat", new Color(1.0f, 0.55f, 0.12f), 0.8f, 0.1f, true);

            // 3. 建立 Apple & Bomb Prefabs (附帶 Rigidbody, Collider, Tag, ItemController)
            GameObject applePrefab = CreateApplePrefab(matAppleRed, matAppleStem, matAppleLeaf);
            GameObject bombPrefab = CreateBombPrefab(matBombIron, matBombCollar, matBombSpark);

            // 4. 建立全新 3D 遊戲場景
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientLight = new Color(0.78f, 0.86f, 0.94f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.84f, 0.93f, 0.98f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 20f;
            RenderSettings.fogEndDistance = 58f;

            // 4.1 Main Camera（俯視九宮格與 3D 蘋果園背景）
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.82f, 0.92f, 0.98f);
            cam.fieldOfView = 45f;
            camObj.transform.position = new Vector3(0f, 6.2f, -6.8f);
            camObj.transform.LookAt(new Vector3(0f, 0.85f, 0.4f));
            camObj.AddComponent<AudioListener>();

            // 4.2 Directional Light（開啟柔和陰影）
            GameObject lightObj = new GameObject("Directional Light");
            Light dirLight = lightObj.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(1.0f, 0.96f, 0.88f);
            dirLight.intensity = 1.28f;
            dirLight.shadows = LightShadows.Soft;
            dirLight.shadowStrength = 0.72f;
            lightObj.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            // 4.3 以 3D 物件打造完整陽光蘋果園背景（草地、遠山、木柵欄、蘋果樹群、採收木箱、灌木、野花、雲朵）
            CreateOrchardEnvironment(
                matGround,
                matHill,
                matTreeTrunk,
                matTreeLeafLight,
                matTreeLeafDark,
                matAppleRed,
                matFenceWood,
                matCrateWood,
                matCloud,
                matFlowerYellow,
                matFlowerWhite);

            // 4.3b 3x3 木質九宮格舞台
            GameObject stageRoot = new GameObject("Stage3x3");
            float cellSize = 1.5f;

            // 外框底座
            GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frame.name = "StageFrame";
            frame.transform.SetParent(stageRoot.transform);
            frame.transform.position = new Vector3(0f, 0.1f, 0f);
            frame.transform.localScale = new Vector3(cellSize * 3f + 0.4f, 0.2f, cellSize * 3f + 0.4f);
            frame.GetComponent<Renderer>().sharedMaterial = matFrame;
            Object.DestroyImmediate(frame.GetComponent<Collider>());

            // 9 個獨立九宮格地磚
            for (int gx = -1; gx <= 1; gx++)
            {
                for (int gz = -1; gz <= 1; gz++)
                {
                    GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tile.name = $"Tile_{gx + 1}_{gz + 1}";
                    tile.transform.SetParent(stageRoot.transform);
                    tile.transform.position = new Vector3(gx * cellSize, 0.21f, gz * cellSize);
                    tile.transform.localScale = new Vector3(cellSize - 0.08f, 0.08f, cellSize - 0.08f);
                    tile.GetComponent<Renderer>().sharedMaterial = ((gx + gz + 4) % 2 == 0) ? matTileLight : matTileDark;
                }
            }

            // 透明舞台點擊感測平面（讓 Raycast 命中更流暢無死角）
            GameObject stageColliderObj = new GameObject("StageClickPlane");
            stageColliderObj.transform.SetParent(stageRoot.transform);
            stageColliderObj.transform.position = new Vector3(0f, 0.25f, 0f);
            BoxCollider stageCol = stageColliderObj.AddComponent<BoxCollider>();
            stageCol.size = new Vector3(cellSize * 3f, 0.05f, cellSize * 3f);

            // 4.4 建立 3D 籐籃（Basket）與音效特效管理器
            GameObject basketObj = CreateBasketObject(matBasket, matBasketRim);
            BasketController basketController = basketObj.GetComponent<BasketController>();

            GameObject sfxObj = new GameObject("SoundEffectsManager");
            sfxObj.AddComponent<SoundEffectsManager>();

            // 4.5 建立產生器（ItemFactory）
            GameObject factoryObj = new GameObject("ItemFactory");
            ItemFactory factory = factoryObj.AddComponent<ItemFactory>();
            SerializedObject factorySO = new SerializedObject(factory);
            factorySO.FindProperty("applePrefab").objectReferenceValue = applePrefab;
            factorySO.FindProperty("bombPrefab").objectReferenceValue = bombPrefab;
            factorySO.FindProperty("cellSize").floatValue = cellSize;
            factorySO.ApplyModifiedPropertiesWithoutUndo();

            // 4.6 建立封面選關 UI 與關卡制 HUD（CoverPanel + TopHudBar + ResultPanel）
            GameObject directorObj = new GameObject("GameDirector");
            GameDirector director = directorObj.AddComponent<GameDirector>();

            CreateGameUI(
                director,
                out GameObject coverPanel,
                out GameObject hudBar,
                out Text levelText,
                out Text goalText,
                out Text livesText,
                out Text timerText,
                out Text scoreText,
                out GameObject resultPanel,
                out Text resultTitleText,
                out Text resultDetailText,
                out GameObject nextLevelButton,
                out Text retryButtonLabel);

            // 4.7 綁定 GameDirector 與 BasketController 所有 Inspector 參照
            SerializedObject dirSO = new SerializedObject(director);
            dirSO.FindProperty("itemFactory").objectReferenceValue = factory;
            dirSO.FindProperty("basketController").objectReferenceValue = basketController;
            dirSO.FindProperty("coverPanel").objectReferenceValue = coverPanel;
            dirSO.FindProperty("hudBar").objectReferenceValue = hudBar;
            dirSO.FindProperty("levelText").objectReferenceValue = levelText;
            dirSO.FindProperty("goalText").objectReferenceValue = goalText;
            dirSO.FindProperty("livesText").objectReferenceValue = livesText;
            dirSO.FindProperty("timerText").objectReferenceValue = timerText;
            dirSO.FindProperty("scoreText").objectReferenceValue = scoreText;
            dirSO.FindProperty("resultPanel").objectReferenceValue = resultPanel;
            dirSO.FindProperty("resultTitleText").objectReferenceValue = resultTitleText;
            dirSO.FindProperty("resultDetailText").objectReferenceValue = resultDetailText;
            dirSO.FindProperty("nextLevelButton").objectReferenceValue = nextLevelButton;
            dirSO.FindProperty("retryButtonLabel").objectReferenceValue = retryButtonLabel;
            dirSO.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject basketSO = new SerializedObject(basketController);
            basketSO.FindProperty("gameDirector").objectReferenceValue = director;
            basketSO.FindProperty("cellSize").floatValue = cellSize;
            basketSO.FindProperty("basketY").floatValue = 0.25f;
            basketSO.ApplyModifiedPropertiesWithoutUndo();

            // 5. 儲存場景並加入 Build Settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[AppleCatch3D] 已自動建置 3D 蘋果園背景、九宮格舞台、音效與接取動畫、Prefabs 與木質封面 UI！直接按下 Play 即可遊玩並自由編輯。");
        }

        private static void CreateOrchardEnvironment(
            Material matGround,
            Material matHill,
            Material matTrunk,
            Material matLeafLight,
            Material matLeafDark,
            Material matAppleRed,
            Material matFenceWood,
            Material matCrateWood,
            Material matCloud,
            Material matFlowerYellow,
            Material matFlowerWhite)
        {
            GameObject envRoot = new GameObject("OrchardEnvironment");

            // 1. 寬廣果園草地
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "OrchardGround";
            ground.transform.SetParent(envRoot.transform, false);
            ground.transform.position = new Vector3(0f, -0.05f, 3f);
            ground.transform.localScale = new Vector3(14f, 1f, 14f);
            ground.GetComponent<Renderer>().sharedMaterial = matGround;
            Object.DestroyImmediate(ground.GetComponent<Collider>());

            // 2. 遠景層疊綠丘（柔和背景層次）
            GameObject hillsRoot = new GameObject("OrchardHills");
            hillsRoot.transform.SetParent(envRoot.transform, false);
            Vector3[] hillPositions = new Vector3[]
            {
                new Vector3(-16f, -1.8f, 22f),
                new Vector3(-3f, -2.2f, 26f),
                new Vector3(13f, -1.6f, 21f),
                new Vector3(24f, -2.0f, 12f),
            };
            Vector3[] hillScales = new Vector3[]
            {
                new Vector3(24f, 7.5f, 15f),
                new Vector3(28f, 9.0f, 16f),
                new Vector3(25f, 8.2f, 14f),
                new Vector3(18f, 6.4f, 16f),
            };
            for (int i = 0; i < hillPositions.Length; i++)
            {
                GameObject hill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                hill.name = $"OrchardHill_{i + 1}";
                hill.transform.SetParent(hillsRoot.transform, false);
                hill.transform.position = hillPositions[i];
                hill.transform.localScale = hillScales[i];
                hill.GetComponent<Renderer>().sharedMaterial = matHill;
                Object.DestroyImmediate(hill.GetComponent<Collider>());
            }

            // 3. 環繞九宮格舞台的鄉村木柵欄（後方與左右兩側，前方留空不遮擋視角）
            GameObject fenceRoot = new GameObject("OrchardFence");
            fenceRoot.transform.SetParent(envRoot.transform, false);
            BuildFenceSegment(fenceRoot.transform, "BackFence", new Vector3(-6.2f, 0f, 4.6f), new Vector3(6.2f, 0f, 4.6f), 9, matFenceWood);
            BuildFenceSegment(fenceRoot.transform, "LeftFence", new Vector3(-6.2f, 0f, -2.6f), new Vector3(-6.2f, 0f, 4.6f), 6, matFenceWood);
            BuildFenceSegment(fenceRoot.transform, "RightFence", new Vector3(6.2f, 0f, -2.6f), new Vector3(6.2f, 0f, 4.6f), 6, matFenceWood);

            // 4. 3D 蘋果樹群（每棵包含樹幹、三層樹冠與 6 顆結實紅蘋果）
            GameObject treesRoot = new GameObject("OrchardTrees");
            treesRoot.transform.SetParent(envRoot.transform, false);
            Vector3[] treePositions = new Vector3[]
            {
                new Vector3(-7.6f, 0f, 6.2f),
                new Vector3(-4.2f, 0f, 7.4f),
                new Vector3(-0.6f, 0f, 8.2f),
                new Vector3(3.4f, 0f, 7.5f),
                new Vector3(7.2f, 0f, 6.3f),
                new Vector3(-9.2f, 0f, 2.2f),
                new Vector3(-8.4f, 0f, -1.6f),
                new Vector3(8.8f, 0f, 2.4f),
                new Vector3(8.2f, 0f, -1.5f),
                new Vector3(-11.5f, 0f, 9.8f),
                new Vector3(1.8f, 0f, 12.2f),
                new Vector3(11.2f, 0f, 9.6f),
            };
            float[] treeScales = new float[] { 1.05f, 0.95f, 1.12f, 1.00f, 1.08f, 0.96f, 0.90f, 1.02f, 0.92f, 1.20f, 1.25f, 1.18f };
            for (int i = 0; i < treePositions.Length; i++)
            {
                CreateAppleTree(
                    $"AppleTree_{i + 1}",
                    treesRoot.transform,
                    treePositions[i],
                    treeScales[i],
                    i * 37f,
                    matTrunk,
                    matLeafLight,
                    matLeafDark,
                    matAppleRed);
            }

            // 5. 果園裝飾（採收蘋果木箱、灌木叢、野花、立體雲朵）
            GameObject propsRoot = new GameObject("OrchardProps");
            propsRoot.transform.SetParent(envRoot.transform, false);

            CreateHarvestCrate("HarvestCrate_Left", propsRoot.transform, new Vector3(-4.5f, 0f, 3.2f), 18f, matCrateWood, matAppleRed);
            CreateHarvestCrate("HarvestCrate_Right", propsRoot.transform, new Vector3(4.6f, 0f, 2.9f), -24f, matCrateWood, matAppleRed);

            Vector3[] bushPositions = new Vector3[]
            {
                new Vector3(-5.2f, 0.35f, 4.1f),
                new Vector3(5.3f, 0.35f, 4.2f),
                new Vector3(-5.6f, 0.30f, -1.4f),
                new Vector3(5.7f, 0.32f, -1.2f),
                new Vector3(-2.4f, 0.36f, 5.4f),
                new Vector3(2.8f, 0.36f, 5.5f),
            };
            for (int i = 0; i < bushPositions.Length; i++)
            {
                GameObject bush = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bush.name = $"OrchardBush_{i + 1}";
                bush.transform.SetParent(propsRoot.transform, false);
                bush.transform.position = bushPositions[i];
                bush.transform.localScale = new Vector3(1.15f + (i % 2) * 0.25f, 0.72f, 1.05f);
                bush.GetComponent<Renderer>().sharedMaterial = (i % 2 == 0) ? matLeafLight : matLeafDark;
                Object.DestroyImmediate(bush.GetComponent<Collider>());
            }

            Vector3[] flowerSpots = new Vector3[]
            {
                new Vector3(-4.1f, 0.06f, -2.5f),
                new Vector3(-3.8f, 0.06f, -2.2f),
                new Vector3(4.2f, 0.06f, -2.1f),
                new Vector3(4.5f, 0.06f, -1.8f),
                new Vector3(-4.8f, 0.06f, 0.8f),
                new Vector3(4.9f, 0.06f, 0.5f),
                new Vector3(-1.4f, 0.06f, 3.8f),
                new Vector3(1.9f, 0.06f, 3.7f),
            };
            for (int i = 0; i < flowerSpots.Length; i++)
            {
                GameObject flower = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                flower.name = $"MeadowFlower_{i + 1}";
                flower.transform.SetParent(propsRoot.transform, false);
                flower.transform.position = flowerSpots[i];
                flower.transform.localScale = new Vector3(0.18f, 0.10f, 0.18f);
                flower.GetComponent<Renderer>().sharedMaterial = (i % 2 == 0) ? matFlowerYellow : matFlowerWhite;
                Object.DestroyImmediate(flower.GetComponent<Collider>());
            }

            CreateCloudCluster("Cloud_1", propsRoot.transform, new Vector3(-9.5f, 9.5f, 18f), 1.2f, matCloud);
            CreateCloudCluster("Cloud_2", propsRoot.transform, new Vector3(0.8f, 10.6f, 22f), 1.45f, matCloud);
            CreateCloudCluster("Cloud_3", propsRoot.transform, new Vector3(10.2f, 9.2f, 17f), 1.15f, matCloud);
        }

        private static void BuildFenceSegment(Transform parent, string segName, Vector3 start, Vector3 end, int postCount, Material matFence)
        {
            GameObject segRoot = new GameObject(segName);
            segRoot.transform.SetParent(parent, false);

            for (int i = 0; i < postCount; i++)
            {
                float t = (postCount == 1) ? 0f : (float)i / (postCount - 1);
                Vector3 pos = Vector3.Lerp(start, end, t);
                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = $"{segName}_Post_{i + 1}";
                post.transform.SetParent(segRoot.transform, false);
                post.transform.position = pos + new Vector3(0f, 0.52f, 0f);
                post.transform.localScale = new Vector3(0.18f, 1.05f, 0.18f);
                post.GetComponent<Renderer>().sharedMaterial = matFence;
                Object.DestroyImmediate(post.GetComponent<Collider>());
            }

            Vector3 dir = end - start;
            float len = dir.magnitude;
            Vector3 mid = (start + end) * 0.5f;
            Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);

            float[] railHeights = new float[] { 0.36f, 0.78f };
            for (int r = 0; r < railHeights.Length; r++)
            {
                GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rail.name = $"{segName}_Rail_{r + 1}";
                rail.transform.SetParent(segRoot.transform, false);
                rail.transform.position = mid + new Vector3(0f, railHeights[r], 0f);
                rail.transform.rotation = rot;
                rail.transform.localScale = new Vector3(0.09f, 0.13f, len);
                rail.GetComponent<Renderer>().sharedMaterial = matFence;
                Object.DestroyImmediate(rail.GetComponent<Collider>());
            }
        }

        private static void CreateAppleTree(
            string name,
            Transform parent,
            Vector3 pos,
            float scale,
            float rotY,
            Material matTrunk,
            Material matLeafLight,
            Material matLeafDark,
            Material matAppleRed)
        {
            GameObject tree = new GameObject(name);
            tree.transform.SetParent(parent, false);
            tree.transform.position = pos;
            tree.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            tree.transform.localScale = Vector3.one * scale;

            // 樹幹
            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.SetParent(tree.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            trunk.transform.localScale = new Vector3(0.55f, 1.15f, 0.55f);
            trunk.GetComponent<Renderer>().sharedMaterial = matTrunk;
            Object.DestroyImmediate(trunk.GetComponent<Collider>());

            // 三層立體樹冠
            Vector3[] crownOffsets = new Vector3[]
            {
                new Vector3(0f, 2.75f, 0f),
                new Vector3(-0.72f, 2.45f, 0.32f),
                new Vector3(0.75f, 2.50f, -0.28f),
                new Vector3(0.05f, 3.45f, 0.12f),
            };
            Vector3[] crownScales = new Vector3[]
            {
                new Vector3(2.35f, 1.95f, 2.35f),
                new Vector3(1.65f, 1.45f, 1.65f),
                new Vector3(1.60f, 1.45f, 1.60f),
                new Vector3(1.55f, 1.35f, 1.55f),
            };
            for (int i = 0; i < crownOffsets.Length; i++)
            {
                GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown.name = $"Canopy_{i + 1}";
                crown.transform.SetParent(tree.transform, false);
                crown.transform.localPosition = crownOffsets[i];
                crown.transform.localScale = crownScales[i];
                crown.GetComponent<Renderer>().sharedMaterial = (i % 2 == 0) ? matLeafLight : matLeafDark;
                Object.DestroyImmediate(crown.GetComponent<Collider>());
            }

            // 掛在樹冠上的 6 顆 3D 紅蘋果
            Vector3[] appleOffsets = new Vector3[]
            {
                new Vector3(-0.92f, 2.55f, -0.78f),
                new Vector3(0.85f, 2.72f, -0.82f),
                new Vector3(-0.15f, 3.12f, -1.06f),
                new Vector3(1.12f, 2.30f, 0.35f),
                new Vector3(-1.18f, 2.32f, 0.45f),
                new Vector3(0.28f, 3.55f, -0.62f),
            };
            for (int i = 0; i < appleOffsets.Length; i++)
            {
                GameObject fruit = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                fruit.name = $"TreeApple_{i + 1}";
                fruit.transform.SetParent(tree.transform, false);
                fruit.transform.localPosition = appleOffsets[i];
                fruit.transform.localScale = new Vector3(0.30f, 0.28f, 0.30f);
                fruit.GetComponent<Renderer>().sharedMaterial = matAppleRed;
                Object.DestroyImmediate(fruit.GetComponent<Collider>());
            }
        }

        private static void CreateHarvestCrate(string name, Transform parent, Vector3 pos, float rotY, Material matCrate, Material matAppleRed)
        {
            GameObject crate = new GameObject(name);
            crate.transform.SetParent(parent, false);
            crate.transform.position = pos;
            crate.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "CrateBox";
            box.transform.SetParent(crate.transform, false);
            box.transform.localPosition = new Vector3(0f, 0.32f, 0f);
            box.transform.localScale = new Vector3(0.95f, 0.64f, 0.72f);
            box.GetComponent<Renderer>().sharedMaterial = matCrate;
            Object.DestroyImmediate(box.GetComponent<Collider>());

            Vector3[] pileOffsets = new Vector3[]
            {
                new Vector3(-0.22f, 0.70f, -0.14f),
                new Vector3(0.18f, 0.70f, -0.12f),
                new Vector3(-0.08f, 0.72f, 0.14f),
                new Vector3(0.22f, 0.70f, 0.16f),
                new Vector3(0.02f, 0.86f, 0.00f),
            };
            for (int i = 0; i < pileOffsets.Length; i++)
            {
                GameObject apple = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                apple.name = $"CrateApple_{i + 1}";
                apple.transform.SetParent(crate.transform, false);
                apple.transform.localPosition = pileOffsets[i];
                apple.transform.localScale = new Vector3(0.28f, 0.26f, 0.28f);
                apple.GetComponent<Renderer>().sharedMaterial = matAppleRed;
                Object.DestroyImmediate(apple.GetComponent<Collider>());
            }
        }

        private static void CreateCloudCluster(string name, Transform parent, Vector3 pos, float scale, Material matCloud)
        {
            GameObject cloud = new GameObject(name);
            cloud.transform.SetParent(parent, false);
            cloud.transform.position = pos;
            cloud.transform.localScale = Vector3.one * scale;

            Vector3[] puffs = new Vector3[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(-1.1f, -0.15f, 0.1f),
                new Vector3(1.15f, -0.18f, -0.1f),
            };
            Vector3[] puffScales = new Vector3[]
            {
                new Vector3(2.2f, 1.15f, 1.3f),
                new Vector3(1.6f, 0.90f, 1.1f),
                new Vector3(1.5f, 0.85f, 1.1f),
            };
            for (int i = 0; i < puffs.Length; i++)
            {
                GameObject puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                puff.name = $"Puff_{i + 1}";
                puff.transform.SetParent(cloud.transform, false);
                puff.transform.localPosition = puffs[i];
                puff.transform.localScale = puffScales[i];
                puff.GetComponent<Renderer>().sharedMaterial = matCloud;
                Object.DestroyImmediate(puff.GetComponent<Collider>());
            }
        }

        private static GameObject CreateBasketObject(Material matBasket, Material matRim)
        {
            GameObject basket = new GameObject("Basket");
            basket.transform.position = new Vector3(0f, 0.25f, 0f);

            // 籃身
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "BasketBody";
            body.transform.SetParent(basket.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.30f, 0f);
            body.transform.localScale = new Vector3(1.05f, 0.30f, 1.05f);
            body.GetComponent<Renderer>().sharedMaterial = matBasket;
            Object.DestroyImmediate(body.GetComponent<Collider>());

            // 編織上緣
            GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rim.name = "BasketRim";
            rim.transform.SetParent(basket.transform, false);
            rim.transform.localPosition = new Vector3(0f, 0.58f, 0f);
            rim.transform.localScale = new Vector3(1.16f, 0.06f, 1.16f);
            rim.GetComponent<Renderer>().sharedMaterial = matRim;
            Object.DestroyImmediate(rim.GetComponent<Collider>());

            // 左右提把
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
                handle.name = side < 0 ? "HandleLeft" : "HandleRight";
                handle.transform.SetParent(basket.transform, false);
                handle.transform.localPosition = new Vector3(side * 0.56f, 0.62f, 0f);
                handle.transform.localScale = new Vector3(0.08f, 0.16f, 0.28f);
                handle.GetComponent<Renderer>().sharedMaterial = matRim;
                Object.DestroyImmediate(handle.GetComponent<Collider>());
            }

            // Collider (Trigger) + Kinematic Rigidbody + BasketController
            BoxCollider col = basket.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.38f, 0f);
            col.size = new Vector3(1.05f, 0.65f, 1.05f);

            Rigidbody rb = basket.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;

            basket.AddComponent<BasketController>();
            return basket;
        }

        private static GameObject CreateApplePrefab(Material matRed, Material matStem, Material matLeaf)
        {
            GameObject root = new GameObject("Apple");
            root.tag = "Apple";

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "AppleBody";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.72f, 0.66f, 0.72f);
            body.GetComponent<Renderer>().sharedMaterial = matRed;
            Object.DestroyImmediate(body.GetComponent<Collider>());

            GameObject stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stem.name = "Stem";
            stem.transform.SetParent(root.transform, false);
            stem.transform.localPosition = new Vector3(0f, 0.38f, 0f);
            stem.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            stem.transform.localScale = new Vector3(0.06f, 0.14f, 0.06f);
            stem.GetComponent<Renderer>().sharedMaterial = matStem;
            Object.DestroyImmediate(stem.GetComponent<Collider>());

            GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf.name = "Leaf";
            leaf.transform.SetParent(root.transform, false);
            leaf.transform.localPosition = new Vector3(0.14f, 0.42f, 0f);
            leaf.transform.localRotation = Quaternion.Euler(15f, 20f, 25f);
            leaf.transform.localScale = new Vector3(0.24f, 0.04f, 0.13f);
            leaf.GetComponent<Renderer>().sharedMaterial = matLeaf;
            Object.DestroyImmediate(leaf.GetComponent<Collider>());

            SphereCollider col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.38f;

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = false;
            rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ;

            root.AddComponent<ItemController>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ApplePrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateBombPrefab(Material matIron, Material matCollar, Material matSpark)
        {
            GameObject root = new GameObject("Bomb");
            root.tag = "Bomb";

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "BombBody";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.74f, 0.74f, 0.74f);
            body.GetComponent<Renderer>().sharedMaterial = matIron;
            Object.DestroyImmediate(body.GetComponent<Collider>());

            GameObject collar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            collar.name = "FuseCollar";
            collar.transform.SetParent(root.transform, false);
            collar.transform.localPosition = new Vector3(0f, 0.37f, 0f);
            collar.transform.localScale = new Vector3(0.24f, 0.09f, 0.24f);
            collar.GetComponent<Renderer>().sharedMaterial = matCollar;
            Object.DestroyImmediate(collar.GetComponent<Collider>());

            GameObject spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spark.name = "FuseSpark";
            spark.transform.SetParent(root.transform, false);
            spark.transform.localPosition = new Vector3(0.08f, 0.54f, 0f);
            spark.transform.localScale = new Vector3(0.15f, 0.15f, 0.15f);
            spark.GetComponent<Renderer>().sharedMaterial = matSpark;
            Object.DestroyImmediate(spark.GetComponent<Collider>());

            SphereCollider col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.38f;

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = false;
            rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ;

            root.AddComponent<ItemController>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, BombPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void CreateGameUI(
            GameDirector director,
            out GameObject coverPanel,
            out GameObject hudBar,
            out Text levelText,
            out Text goalText,
            out Text livesText,
            out Text timerText,
            out Text scoreText,
            out GameObject resultPanel,
            out Text resultTitleText,
            out Text resultDetailText,
            out GameObject nextLevelButton,
            out Text retryButtonLabel)
        {
            Font builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (builtinFont == null)
                builtinFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            GameObject canvasObj = new GameObject("Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasObj.AddComponent<GraphicRaycaster>();

            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
            eventSystemObj.AddComponent<StandaloneInputModule>();

            // Top HUD bar background
            hudBar = new GameObject("TopHudBar");
            hudBar.transform.SetParent(canvasObj.transform, false);
            Image barImg = hudBar.AddComponent<Image>();
            barImg.color = new Color(0.08f, 0.11f, 0.16f, 0.82f);
            RectTransform barRect = hudBar.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0f, 1f);
            barRect.anchorMax = new Vector2(1f, 1f);
            barRect.pivot = new Vector2(0.5f, 1f);
            barRect.sizeDelta = new Vector2(0f, 92f);
            barRect.anchoredPosition = Vector2.zero;

            levelText = CreateHudCell("LevelText", hudBar.transform, builtinFont, "第一關：教學關", 30, TextAnchor.MiddleLeft, new Color(0.82f, 0.94f, 0.86f), 0.02f, 0.24f);
            goalText = CreateHudCell("GoalText", hudBar.transform, builtinFont, "蘋果 0 / 10", 34, TextAnchor.MiddleCenter, Color.white, 0.24f, 0.44f);
            livesText = CreateHudCell("LivesText", hudBar.transform, builtinFont, "生命 無限(教學)", 32, TextAnchor.MiddleCenter, new Color(0.99f, 0.65f, 0.65f), 0.44f, 0.64f);
            timerText = CreateHudCell("TimerText", hudBar.transform, builtinFont, "TIME 60.0s", 34, TextAnchor.MiddleCenter, Color.white, 0.64f, 0.82f);
            scoreText = CreateHudCell("ScoreText", hudBar.transform, builtinFont, "SCORE 0", 34, TextAnchor.MiddleRight, new Color(1f, 0.92f, 0.55f), 0.82f, 0.98f);

            // Result Panel (Level Clear / Victory / Game Over)
            resultPanel = new GameObject("ResultPanel");
            resultPanel.transform.SetParent(canvasObj.transform, false);
            Image panelImg = resultPanel.AddComponent<Image>();
            panelImg.color = new Color(0.06f, 0.09f, 0.14f, 0.92f);
            RectTransform panelRect = resultPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(780f, 440f);

            resultTitleText = CreateUiText("ResultTitleText", resultPanel.transform, builtinFont, "過關！", 48, TextAnchor.MiddleCenter, new Color(0.75f, 0.97f, 0.82f));
            RectTransform rtRect = resultTitleText.GetComponent<RectTransform>();
            rtRect.anchorMin = new Vector2(0.08f, 0.70f);
            rtRect.anchorMax = new Vector2(0.92f, 0.92f);
            rtRect.offsetMin = Vector2.zero;
            rtRect.offsetMax = Vector2.zero;

            resultDetailText = CreateUiText("ResultDetailText", resultPanel.transform, builtinFont, "", 32, TextAnchor.MiddleCenter, Color.white);
            RectTransform rdRect = resultDetailText.GetComponent<RectTransform>();
            rdRect.anchorMin = new Vector2(0.08f, 0.34f);
            rdRect.anchorMax = new Vector2(0.92f, 0.68f);
            rdRect.offsetMin = Vector2.zero;
            rdRect.offsetMax = Vector2.zero;

            // Back to Cover Button
            GameObject coverBtnObj = CreatePanelButton("CoverButton", resultPanel.transform, builtinFont, "回封面選關", new Color(0.14f, 0.20f, 0.28f, 1f), new Vector2(-245f, -135f), new Vector2(215f, 72f), out _);
            UnityEventTools.AddPersistentListener(coverBtnObj.GetComponent<Button>().onClick, director.ShowCover);

            // Retry / Restart Button
            GameObject retryBtnObj = CreatePanelButton("RetryButton", resultPanel.transform, builtinFont, "重試本關", new Color(0.22f, 0.30f, 0.40f, 1f), new Vector2(0f, -135f), new Vector2(215f, 72f), out retryButtonLabel);
            UnityEventTools.AddPersistentListener(retryBtnObj.GetComponent<Button>().onClick, director.RetryCurrentLevel);

            // Next Level Button
            nextLevelButton = CreatePanelButton("NextLevelButton", resultPanel.transform, builtinFont, "前往下一關", new Color(0.06f, 0.55f, 0.36f, 1f), new Vector2(245f, -135f), new Vector2(215f, 72f), out _);
            UnityEventTools.AddPersistentListener(nextLevelButton.GetComponent<Button>().onClick, director.NextLevel);

            resultPanel.SetActive(false);

            // Cover Panel (2.5D Orchard Stage Diorama + 3D Extruded Level Buttons)
            coverPanel = new GameObject("CoverPanel");
            coverPanel.transform.SetParent(canvasObj.transform, false);
            RectTransform coverRect = coverPanel.AddComponent<RectTransform>();
            coverRect.anchorMin = Vector2.zero;
            coverRect.anchorMax = Vector2.one;
            coverRect.offsetMin = Vector2.zero;
            coverRect.offsetMax = Vector2.zero;

            GameObject bgObj = new GameObject("CoverBackground");
            bgObj.transform.SetParent(coverPanel.transform, false);
            RawImage bgRaw = bgObj.AddComponent<RawImage>();
            Texture2D coverTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CoverTexturePath);
            if (coverTex != null)
            {
                bgRaw.texture = coverTex;
                bgRaw.color = Color.white;
            }
            else
            {
                bgRaw.color = new Color(0.32f, 0.56f, 0.28f, 1f);
            }
            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            AspectRatioFitter fitter = bgObj.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 16f / 9f;

            // Right-side scrim keeping the 2.5D 3x3 orchard stage on the left clear while giving 3D buttons crisp contrast
            GameObject scrimObj = new GameObject("CoverRightScrim");
            scrimObj.transform.SetParent(coverPanel.transform, false);
            Image scrimImg = scrimObj.AddComponent<Image>();
            scrimImg.color = new Color(0.05f, 0.08f, 0.13f, 0.78f);
            RectTransform scrimRect = scrimObj.GetComponent<RectTransform>();
            scrimRect.anchorMin = new Vector2(0.50f, 0f);
            scrimRect.anchorMax = new Vector2(1f, 1f);
            scrimRect.offsetMin = Vector2.zero;
            scrimRect.offsetMax = Vector2.zero;

            Text coverTitle = CreateUiText("CoverTitle", scrimObj.transform, builtinFont, "九宮格接蘋果 3D", 66, TextAnchor.MiddleCenter, Color.white);
            RectTransform ctRect = coverTitle.GetComponent<RectTransform>();
            ctRect.anchorMin = new Vector2(0.08f, 0.72f);
            ctRect.anchorMax = new Vector2(0.92f, 0.87f);
            ctRect.offsetMin = Vector2.zero;
            ctRect.offsetMax = Vector2.zero;

            Texture2D woodPlankTex = CreateOrLoadWoodButtonTexture(WoodPlankTexturePath);

            GameObject lvl1Btn = CreateCoverLevelButton(
                "Level1WoodButton3D",
                scrimObj.transform,
                builtinFont,
                woodPlankTex,
                "第一關",
                0.52f,
                0.65f);
            UnityEventTools.AddPersistentListener(lvl1Btn.GetComponent<Button>().onClick, director.StartLevel1);

            GameObject lvl2Btn = CreateCoverLevelButton(
                "Level2WoodButton3D",
                scrimObj.transform,
                builtinFont,
                woodPlankTex,
                "第二關",
                0.34f,
                0.47f);
            UnityEventTools.AddPersistentListener(lvl2Btn.GetComponent<Button>().onClick, director.StartLevel2);

            GameObject lvl3Btn = CreateCoverLevelButton(
                "Level3WoodButton3D",
                scrimObj.transform,
                builtinFont,
                woodPlankTex,
                "第三關",
                0.16f,
                0.29f);
            UnityEventTools.AddPersistentListener(lvl3Btn.GetComponent<Button>().onClick, director.StartLevel3);

            hudBar.SetActive(false);
            coverPanel.SetActive(true);
        }

        private static Texture2D CreateOrLoadWoodButtonTexture(string assetPath)
        {
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (existing != null) return existing;

            const int width = 512;
            const int height = 160;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

            for (int y = 0; y < height; y++)
            {
                float ny = (float)y / (height - 1);
                float verticalShade = Mathf.Lerp(0.80f, 1.12f, ny);
                for (int x = 0; x < width; x++)
                {
                    float nx = (float)x / (width - 1);
                    float wave = Mathf.Sin(ny * 26f + Mathf.Sin(nx * 9f) * 0.85f) * 0.06f
                               + Mathf.Sin(ny * 68f + nx * 3.5f) * 0.03f;
                    float knot = Mathf.Exp(-((nx - 0.22f) * (nx - 0.22f) * 45f + (ny - 0.62f) * (ny - 0.62f) * 18f)) * -0.08f;

                    float r = Mathf.Clamp01((0.69f + wave + knot) * verticalShade);
                    float g = Mathf.Clamp01((0.43f + wave * 0.72f + knot * 0.8f) * verticalShade);
                    float b = Mathf.Clamp01((0.20f + wave * 0.45f + knot * 0.6f) * verticalShade);

                    // Dark timber border frame around the carved plank
                    bool isBorder = x < 8 || x >= width - 8 || y < 8 || y >= height - 8;
                    if (isBorder)
                    {
                        r *= 0.52f;
                        g *= 0.48f;
                        b *= 0.44f;
                    }
                    else if (y >= height - 14)
                    {
                        // Warm top beveled chamfer highlight
                        r = Mathf.Clamp01(r + 0.16f);
                        g = Mathf.Clamp01(g + 0.13f);
                        b = Mathf.Clamp01(b + 0.09f);
                    }
                    else if (y < 14)
                    {
                        // Lower inner bevel shadow
                        r *= 0.76f;
                        g *= 0.74f;
                        b *= 0.72f;
                    }

                    tex.SetPixel(x, y, new Color(r, g, b, 1f));
                }
            }

            tex.Apply();
            byte[] pngData = ImageConversion.EncodeToPNG(tex);
            Object.DestroyImmediate(tex);

            File.WriteAllBytes(assetPath, pngData);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static GameObject CreateCoverLevelButton(
            string name,
            Transform parent,
            Font font,
            Texture2D woodTex,
            string label,
            float minY,
            float maxY)
        {
            GameObject btnRoot = new GameObject(name);
            btnRoot.transform.SetParent(parent, false);
            Image hitTarget = btnRoot.AddComponent<Image>();
            hitTarget.color = new Color(0f, 0f, 0f, 0f);
            Button button = btnRoot.AddComponent<Button>();

            RectTransform rect = btnRoot.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.12f, minY);
            rect.anchorMax = new Vector2(0.88f, maxY);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            // Layer 1: Grounded Drop Shadow
            GameObject shadowObj = new GameObject("DropShadow");
            shadowObj.transform.SetParent(btnRoot.transform, false);
            Image shadowImg = shadowObj.AddComponent<Image>();
            shadowImg.color = new Color(0.05f, 0.03f, 0.01f, 0.60f);
            shadowImg.raycastTarget = false;
            RectTransform shRect = shadowObj.GetComponent<RectTransform>();
            shRect.anchorMin = Vector2.zero;
            shRect.anchorMax = Vector2.one;
            shRect.offsetMin = new Vector2(5f, -20f);
            shRect.offsetMax = new Vector2(5f, -10f);

            // Layer 2: Solid 3D Walnut Extruded Underside
            GameObject baseObj = new GameObject("ExtrudeWoodBase3D");
            baseObj.transform.SetParent(btnRoot.transform, false);
            Image baseImg = baseObj.AddComponent<Image>();
            baseImg.color = new Color(0.30f, 0.16f, 0.06f, 1f);
            baseImg.raycastTarget = false;
            RectTransform bRect = baseObj.GetComponent<RectTransform>();
            bRect.anchorMin = Vector2.zero;
            bRect.anchorMax = Vector2.one;
            bRect.offsetMin = new Vector2(0f, -13f);
            bRect.offsetMax = new Vector2(0f, -6f);

            // Layer 3: Raised Oak Woodgrain Top Face (animates vertically via Button3DEffect)
            GameObject faceObj = new GameObject("WoodTopFace3D");
            faceObj.transform.SetParent(btnRoot.transform, false);
            RawImage faceImg = faceObj.AddComponent<RawImage>();
            if (woodTex != null)
            {
                faceImg.texture = woodTex;
                faceImg.color = Color.white;
            }
            else
            {
                faceImg.color = new Color(0.68f, 0.43f, 0.20f, 1f);
            }
            faceImg.raycastTarget = false;
            RectTransform fRect = faceObj.GetComponent<RectTransform>();
            fRect.anchorMin = Vector2.zero;
            fRect.anchorMax = Vector2.one;
            fRect.offsetMin = Vector2.zero;
            fRect.offsetMax = Vector2.zero;

            // Left & Right carved wood pegs
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject pegObj = new GameObject(side < 0 ? "WoodPegLeft" : "WoodPegRight");
                pegObj.transform.SetParent(faceObj.transform, false);
                Image pegImg = pegObj.AddComponent<Image>();
                pegImg.color = new Color(0.32f, 0.17f, 0.06f, 1f);
                pegImg.raycastTarget = false;
                RectTransform pRect = pegObj.GetComponent<RectTransform>();
                float anchorX = side < 0 ? 0.07f : 0.93f;
                pRect.anchorMin = new Vector2(anchorX, 0.5f);
                pRect.anchorMax = new Vector2(anchorX, 0.5f);
                pRect.sizeDelta = new Vector2(14f, 14f);
                pRect.anchoredPosition = Vector2.zero;
            }

            // Clean centered carved wood label ("第一關" / "第二關" / "第三關")
            Text titleTxt = CreateUiText("Label", faceObj.transform, font, label, 46, TextAnchor.MiddleCenter, new Color(1f, 0.97f, 0.91f, 1f));
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.raycastTarget = false;
            Shadow textShadow = titleTxt.gameObject.AddComponent<Shadow>();
            textShadow.effectColor = new Color(0.22f, 0.10f, 0.02f, 0.85f);
            textShadow.effectDistance = new Vector2(0f, -3f);
            RectTransform tRect = titleTxt.GetComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            button.targetGraphic = faceImg;

            // Attach interactive 3D press-down animation
            Button3DEffect pressFx = btnRoot.AddComponent<Button3DEffect>();
            SerializedObject fxSO = new SerializedObject(pressFx);
            fxSO.FindProperty("topFace").objectReferenceValue = fRect;
            fxSO.ApplyModifiedPropertiesWithoutUndo();

            return btnRoot;
        }

        private static Text CreateHudCell(string name, Transform parent, Font font, string content, int fontSize, TextAnchor align, Color color, float minX, float maxX)
        {
            Text txt = CreateUiText(name, parent, font, content, fontSize, align, color);
            RectTransform rect = txt.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(minX, 0f);
            rect.anchorMax = new Vector2(maxX, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return txt;
        }

        private static GameObject CreatePanelButton(string name, Transform parent, Font font, string label, Color bgColor, Vector2 pos, Vector2 size, out Text labelText)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            Image btnImg = btnObj.AddComponent<Image>();
            btnImg.color = bgColor;
            btnObj.AddComponent<Button>();

            RectTransform bRect = btnObj.GetComponent<RectTransform>();
            bRect.anchorMin = new Vector2(0.5f, 0.5f);
            bRect.anchorMax = new Vector2(0.5f, 0.5f);
            bRect.sizeDelta = size;
            bRect.anchoredPosition = pos;

            labelText = CreateUiText("Label", btnObj.transform, font, label, 28, TextAnchor.MiddleCenter, Color.white);
            RectTransform lRect = labelText.GetComponent<RectTransform>();
            lRect.anchorMin = Vector2.zero;
            lRect.anchorMax = Vector2.one;
            lRect.offsetMin = Vector2.zero;
            lRect.offsetMax = Vector2.zero;
            return btnObj;
        }

        private static Text CreateUiText(string name, Transform parent, Font font, string content, int fontSize, TextAnchor align, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Text txt = obj.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            return txt;
        }

        private static Material CreateOrLoadMaterial(string path, Color color, float smoothness, float metallic, bool emissive = false)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 2.2f);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string folderPath)
        {
            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        private static void EnsureTag(string tag)
        {
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty tagsProp = tagManager.FindProperty("tags");

            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag)
                    return;
            }

            tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
            tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
