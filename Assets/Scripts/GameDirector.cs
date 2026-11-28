using System;
using UnityEngine;
using UnityEngine.UI;

namespace AppleCatch3D
{
    [Serializable]
    public struct LevelConfig
    {
        public int levelNumber;
        public string levelName;
        public float durationSeconds;
        public int targetApples;
        public bool hasLivesLimit;
        public int maxLives;
        public float spawnInterval;
        public float appleSpeed;
        public float bombSpeed;
        [Range(0f, 1f)] public float bombRate;
    }

    /// <summary>
    /// 關卡制遊戲導演（GameDirector）：
    /// - 第一關（教學關）：60 秒內接到 10 顆蘋果過關（不扣命）
    /// - 第二關（三命實戰）：45 秒內接到 20 顆蘋果過關，3 條命，接到炸彈 -1 命，扣完算輸
    /// - 第三關（極速挑戰）：30 秒內接到 25 顆蘋果過關，3 條命，接到炸彈 -1 命，蘋果與炸彈雙加速
    /// </summary>
    public class GameDirector : MonoBehaviour
    {
        [Header("計分設定")]
        [SerializeField] private int applePoints = 100;

        [Header("三關卡參數設定（可於 Inspector 自由編輯）")]
        [SerializeField] private LevelConfig[] levels = new LevelConfig[]
        {
            new LevelConfig { levelNumber = 1, levelName = "第一關：教學關", durationSeconds = 60f, targetApples = 10, hasLivesLimit = false, maxLives = 0, spawnInterval = 1f, appleSpeed = 3.4f, bombSpeed = 3.4f, bombRate = 0.15f },
            new LevelConfig { levelNumber = 2, levelName = "第二關：三命實戰", durationSeconds = 45f, targetApples = 20, hasLivesLimit = true, maxLives = 3, spawnInterval = 0.72f, appleSpeed = 4.6f, bombSpeed = 5.2f, bombRate = 0.28f },
            new LevelConfig { levelNumber = 3, levelName = "第三關：極速挑戰", durationSeconds = 30f, targetApples = 25, hasLivesLimit = true, maxLives = 3, spawnInterval = 0.46f, appleSpeed = 6.4f, bombSpeed = 7.6f, bombRate = 0.34f }
        };

        [Header("場景物件參考")]
        [SerializeField] private ItemFactory itemFactory;
        [SerializeField] private BasketController basketController;

        [Header("封面選關與 HUD 容器")]
        [SerializeField] private GameObject coverPanel;
        [SerializeField] private GameObject hudBar;

        [Header("HUD UI 元件")]
        [SerializeField] private Text levelText;
        [SerializeField] private Text goalText;
        [SerializeField] private Text livesText;
        [SerializeField] private Text timerText;
        [SerializeField] private Text scoreText;

        [Header("結算面板 UI 元件")]
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultTitleText;
        [SerializeField] private Text resultDetailText;
        [SerializeField] private GameObject nextLevelButton;
        [SerializeField] private Text retryButtonLabel;

        private int currentLevelIndex = 0;
        private float remainingTime;
        private int applesCaught = 0;
        private int currentLives = 0;
        private int levelScore = 0;
        private int totalScore = 0;
        private bool isRoundActive = false;
        private bool isAllCleared = false;

        private void Start()
        {
            totalScore = 0;
            ShowCover();
        }

        public void ShowCover()
        {
            StopRound();
            if (resultPanel != null)
                resultPanel.SetActive(false);

            if (coverPanel != null)
            {
                coverPanel.SetActive(true);
                if (hudBar != null) hudBar.SetActive(false);
            }
            else
            {
                StartLevel(0);
            }
        }

        public void StartLevel1()
        {
            totalScore = 0;
            StartLevel(0);
        }

        public void StartLevel2()
        {
            totalScore = 0;
            StartLevel(1);
        }

        public void StartLevel3()
        {
            totalScore = 0;
            StartLevel(2);
        }

        private void Update()
        {
            if (!isRoundActive) return;

            remainingTime -= Time.deltaTime;
            if (remainingTime <= 0f)
            {
                remainingTime = 0f;
                OnLevelFailed("時間到！未在限時內集滿目標蘋果");
                return;
            }

            RefreshUI();
        }

        public void StartLevel(int index)
        {
            if (levels == null || levels.Length == 0) return;

            currentLevelIndex = Mathf.Clamp(index, 0, levels.Length - 1);
            LevelConfig lvl = levels[currentLevelIndex];

            ClearFallingItems();

            remainingTime = lvl.durationSeconds;
            applesCaught = 0;
            levelScore = 0;
            currentLives = lvl.hasLivesLimit ? lvl.maxLives : 0;
            isRoundActive = true;
            isAllCleared = false;

            if (coverPanel != null)
                coverPanel.SetActive(false);

            if (hudBar != null)
                hudBar.SetActive(true);

            if (resultPanel != null)
                resultPanel.SetActive(false);

            if (itemFactory != null)
            {
                itemFactory.SetParameter(lvl.spawnInterval, lvl.appleSpeed, lvl.bombSpeed, lvl.bombRate);
                itemFactory.SetSpawning(true);
            }

            if (basketController != null)
            {
                basketController.MoveToGridCell(0, 0);
                basketController.SetControllable(true);
            }

            RefreshUI();
        }

        public void GetApple()
        {
            if (!isRoundActive) return;

            basketController?.PlayAppleCatchAnim();

            LevelConfig lvl = levels[currentLevelIndex];
            applesCaught++;
            levelScore += applePoints;
            RefreshUI();

            if (applesCaught >= lvl.targetApples)
            {
                OnLevelCleared();
            }
        }

        public void GetBomb()
        {
            if (!isRoundActive) return;

            basketController?.PlayBombHitAnim();

            LevelConfig lvl = levels[currentLevelIndex];
            if (lvl.hasLivesLimit)
            {
                currentLives = Mathf.Max(0, currentLives - 1);
                RefreshUI();

                if (currentLives <= 0)
                {
                    OnLevelFailed("生命值歸零！誤觸炸彈 3 次");
                }
            }
            else
            {
                // 第一關教學關不扣命，僅小幅扣分提示避開炸彈
                levelScore = Mathf.Max(0, levelScore - 50);
                RefreshUI();
            }
        }

        public void NextLevel()
        {
            if (currentLevelIndex + 1 < levels.Length)
            {
                StartLevel(currentLevelIndex + 1);
            }
            else
            {
                RestartFromLevel1();
            }
        }

        public void RetryCurrentLevel()
        {
            if (isAllCleared)
            {
                RestartFromLevel1();
                return;
            }
            StartLevel(currentLevelIndex);
        }

        public void RestartFromLevel1()
        {
            totalScore = 0;
            StartLevel(0);
        }

        private void OnLevelCleared()
        {
            StopRound();
            SoundEffectsManager.Instance?.PlayLevelClear();
            totalScore += levelScore;

            LevelConfig lvl = levels[currentLevelIndex];
            bool isFinalLevel = currentLevelIndex >= levels.Length - 1;
            isAllCleared = isFinalLevel;

            if (resultTitleText != null)
                resultTitleText.text = isFinalLevel ? "全部三關通關！" : $"{lvl.levelName} 過關！";

            if (resultDetailText != null)
            {
                string lifeSummary = lvl.hasLivesLimit ? $"剩餘生命：{currentLives} / {lvl.maxLives}" : "教學關完成";
                resultDetailText.text =
                    $"蘋果達成：{applesCaught} / {lvl.targetApples} 顆\n" +
                    $"剩餘時間：{remainingTime:F1} 秒 · {lifeSummary}\n" +
                    $"累積總分：{totalScore} 分";
            }

            if (nextLevelButton != null)
                nextLevelButton.SetActive(!isFinalLevel);

            if (retryButtonLabel != null)
                retryButtonLabel.text = isFinalLevel ? "從第一關重玩" : "重玩本關";

            if (resultPanel != null)
                resultPanel.SetActive(true);
        }

        private void OnLevelFailed(string reason)
        {
            StopRound();
            SoundEffectsManager.Instance?.PlayGameOver();
            LevelConfig lvl = levels[currentLevelIndex];

            if (resultTitleText != null)
                resultTitleText.text = $"{lvl.levelName} 挑戰失敗";

            if (resultDetailText != null)
            {
                resultDetailText.text =
                    $"{reason}\n" +
                    $"已接蘋果：{applesCaught} / {lvl.targetApples} 顆\n" +
                    $"累積總分：{totalScore} 分";
            }

            if (nextLevelButton != null)
                nextLevelButton.SetActive(false);

            if (retryButtonLabel != null)
                retryButtonLabel.text = "重試本關";

            if (resultPanel != null)
                resultPanel.SetActive(true);
        }

        private void StopRound()
        {
            isRoundActive = false;

            if (itemFactory != null)
                itemFactory.SetSpawning(false);

            if (basketController != null)
                basketController.SetControllable(false);

            ClearFallingItems();
            RefreshUI();
        }

        private void ClearFallingItems()
        {
            foreach (GameObject apple in GameObject.FindGameObjectsWithTag("Apple"))
                Destroy(apple);
            foreach (GameObject bomb in GameObject.FindGameObjectsWithTag("Bomb"))
                Destroy(bomb);
        }

        private void RefreshUI()
        {
            if (levels == null || levels.Length == 0) return;
            LevelConfig lvl = levels[currentLevelIndex];

            if (levelText != null)
                levelText.text = lvl.levelName;

            if (goalText != null)
                goalText.text = $"蘋果 {applesCaught} / {lvl.targetApples}";

            if (livesText != null)
                livesText.text = lvl.hasLivesLimit ? $"生命 {currentLives} / {lvl.maxLives}" : "生命 無限(教學)";

            if (timerText != null)
                timerText.text = $"TIME {remainingTime:F1}s";

            if (scoreText != null)
                scoreText.text = $"SCORE {totalScore + levelScore}";
        }
    }
}
