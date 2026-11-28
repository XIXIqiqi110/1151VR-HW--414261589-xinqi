using UnityEngine;

namespace AppleCatch3D
{
    /// <summary>
    /// 掉落物產生器（Factory）：
    /// 1. 每隔 interval 秒自動產生 Apple 或 Bomb Prefab
    /// 2. 隨機挑選 3x3 九宮格其中一格上方作為生成位置
    /// 3. 依照 bombRate 機率決定產生炸彈或蘋果
    /// 4. 支援分別設定蘋果與炸彈掉落速度（appleSpeed / bombSpeed），供關卡系統動態切換
    /// </summary>
    public class ItemFactory : MonoBehaviour
    {
        [Header("Prefab 參考")]
        [SerializeField] private GameObject applePrefab;
        [SerializeField] private GameObject bombPrefab;

        [Header("可調整參數 (Interval / Speed / BombRate)")]
        [Tooltip("產生間隔（秒），數值越小生成越密集")]
        [Range(0.2f, 3.0f)]
        public float interval = 1f;

        [Tooltip("蘋果掉落速度（單位/秒）")]
        [Range(1.5f, 12.0f)]
        public float appleSpeed = 3.4f;

        [Tooltip("炸彈掉落速度（單位/秒）")]
        [Range(1.5f, 14.0f)]
        public float bombSpeed = 3.4f;

        [Tooltip("炸彈生成機率（0.0 ~ 1.0）")]
        [Range(0f, 0.85f)]
        public float bombRate = 0.15f;

        [Header("3x3 生成空間設定")]
        [SerializeField] private float cellSize = 1.5f;
        [SerializeField] private float spawnHeight = 6.5f;

        private float timer = 0f;
        private bool isSpawning = true;
        private Vector2Int lastSpawnCell = new Vector2Int(99, 99);

        private void Update()
        {
            if (!isSpawning) return;

            timer += Time.deltaTime;
            if (timer >= interval)
            {
                timer = 0f;
                SpawnRandomItem();
            }
        }

        /// <summary>
        /// 供 GameDirector 在不同關卡設定產生間隔、蘋果速度、炸彈速度與炸彈比例
        /// </summary>
        public void SetParameter(float newInterval, float newAppleSpeed, float newBombSpeed, float newBombRate)
        {
            interval = Mathf.Max(0.2f, newInterval);
            appleSpeed = Mathf.Max(1.0f, newAppleSpeed);
            bombSpeed = Mathf.Max(1.0f, newBombSpeed);
            bombRate = Mathf.Clamp01(newBombRate);
            timer = 0f;
        }

        public void SetSpawning(bool enabled)
        {
            isSpawning = enabled;
        }

        private void SpawnRandomItem()
        {
            bool spawnBomb = Random.value < bombRate;
            GameObject prefab = spawnBomb ? bombPrefab : applePrefab;
            if (prefab == null) return;

            // 隨機挑選 3x3 九宮格座標 (-1, 0, 1)，並避免連續兩次重疊於同一格
            int gx = Random.Range(-1, 2);
            int gz = Random.Range(-1, 2);
            if (gx == lastSpawnCell.x && gz == lastSpawnCell.y)
            {
                gx = Random.Range(-1, 2);
                gz = Random.Range(-1, 2);
            }
            lastSpawnCell = new Vector2Int(gx, gz);

            Vector3 spawnPos = new Vector3(gx * cellSize, spawnHeight, gz * cellSize);
            GameObject instance = Instantiate(prefab, spawnPos, Quaternion.identity);

            ItemController controller = instance.GetComponent<ItemController>();
            if (controller != null)
            {
                controller.dropSpeed = spawnBomb ? bombSpeed : appleSpeed;
            }
        }
    }
}
