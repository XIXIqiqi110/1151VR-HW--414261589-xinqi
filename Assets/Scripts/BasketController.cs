using UnityEngine;

namespace AppleCatch3D
{
    /// <summary>
    /// 籐籃控制器：
    /// 1. 支援滑鼠點擊/拖曳與觸控，透過 Raycast 取得九宮格落點並移動至該格中央
    /// 2. 支援鍵盤方向鍵 / WASD 輔助測試
    /// 3. 限制移動座標始終保持在 3x3 舞台範圍內
    /// 4. 撞到 Apple / Bomb 掉落物時觸發接取事件並通知 GameDirector
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class BasketController : MonoBehaviour
    {
        [Header("3x3 舞台參數")]
        [SerializeField] private float cellSize = 1.5f;
        [SerializeField] private float basketY = 0.25f;
        [SerializeField] private float moveSmoothSpeed = 18f;

        [Header("參考元件")]
        [SerializeField] private GameDirector gameDirector;

        private Vector3 targetPosition;
        private int currentGridX = 0;
        private int currentGridZ = 0;
        private bool isControllable = true;
        private Camera mainCamera;

        // 接取動畫狀態（蘋果彈性彈跳 / 炸彈震動搖晃）
        private float appleAnimTimer = 0f;
        private float bombAnimTimer = 0f;
        private const float AppleAnimDuration = 0.32f;
        private const float BombAnimDuration = 0.38f;
        private Vector3 smoothBasePos;

        private void Awake()
        {
            mainCamera = Camera.main;
            targetPosition = new Vector3(0f, basketY, 0f);
            smoothBasePos = targetPosition;
            transform.position = targetPosition;

            if (gameDirector == null)
            {
#if UNITY_2023_1_OR_NEWER
                gameDirector = FindFirstObjectByType<GameDirector>();
#else
                gameDirector = FindObjectOfType<GameDirector>();
#endif
            }
        }

        private void Update()
        {
            if (isControllable)
            {
                HandlePointerInput();
                HandleKeyboardInput();
            }

            // 平滑移動至九宮格中心，同時強制 Clamp 在舞台範圍內
            float maxBound = cellSize;
            targetPosition.x = Mathf.Clamp(targetPosition.x, -maxBound, maxBound);
            targetPosition.z = Mathf.Clamp(targetPosition.z, -maxBound, maxBound);
            targetPosition.y = basketY;

            smoothBasePos = Vector3.Lerp(
                smoothBasePos,
                targetPosition,
                1f - Mathf.Exp(-moveSmoothSpeed * Time.deltaTime)
            );

            UpdateCatchAnimations();
        }

        private void UpdateCatchAnimations()
        {
            Vector3 animOffset = Vector3.zero;
            Vector3 animScale = Vector3.one;
            Quaternion animRot = Quaternion.identity;

            if (appleAnimTimer > 0f)
            {
                appleAnimTimer = Mathf.Max(0f, appleAnimTimer - Time.deltaTime);
                float t = 1f - (appleAnimTimer / AppleAnimDuration);
                float damp = Mathf.Exp(-5.5f * t);
                float bounce = Mathf.Sin(t * Mathf.PI * 2.5f) * damp;
                animScale = new Vector3(1f + bounce * 0.20f, 1f - bounce * 0.18f, 1f + bounce * 0.20f);
                animOffset.y = Mathf.Max(0f, Mathf.Sin(t * Mathf.PI)) * 0.14f;
            }

            if (bombAnimTimer > 0f)
            {
                bombAnimTimer = Mathf.Max(0f, bombAnimTimer - Time.deltaTime);
                float t = 1f - (bombAnimTimer / BombAnimDuration);
                float decay = 1f - t;
                float shake = Mathf.Sin(t * Mathf.PI * 9f) * decay;
                animOffset.x += shake * 0.24f;
                animOffset.z += Mathf.Cos(t * Mathf.PI * 7f) * decay * 0.10f;
                animRot = Quaternion.Euler(0f, 0f, -shake * 14f);
                float squish = 1f - decay * 0.12f;
                animScale = new Vector3(1f + decay * 0.12f, squish, 1f + decay * 0.12f);
            }

            transform.position = smoothBasePos + animOffset;
            transform.localScale = animScale;
            transform.localRotation = animRot;
        }

        public void PlayAppleCatchAnim()
        {
            appleAnimTimer = AppleAnimDuration;
            SoundEffectsManager.Instance?.PlayAppleCatch();
            SoundEffectsManager.Instance?.SpawnCatchBurst(transform.position + Vector3.up * 0.72f, false);
        }

        public void PlayBombHitAnim()
        {
            bombAnimTimer = BombAnimDuration;
            SoundEffectsManager.Instance?.PlayBombHit();
            SoundEffectsManager.Instance?.SpawnCatchBurst(transform.position + Vector3.up * 0.72f, true);
        }

        private void HandlePointerInput()
        {
            Vector3 screenPos;
            bool hasInput = false;

            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began || touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                {
                    screenPos = touch.position;
                    hasInput = true;
                }
                else
                {
                    screenPos = Vector3.zero;
                }
            }
            else if (Input.GetMouseButton(0))
            {
                screenPos = Input.mousePosition;
                hasInput = true;
            }
            else
            {
                screenPos = Vector3.zero;
            }

            if (!hasInput) return;
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null) return;

            Ray ray = mainCamera.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 100f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                // 僅接受來自舞台平面的點擊，或將落點四捨五入至最近的九宮格中心
                if (hit.collider.gameObject.name.Contains("Stage") || hit.collider.gameObject.name.Contains("Tile"))
                {
                    int gx = Mathf.Clamp(Mathf.RoundToInt(hit.point.x / cellSize), -1, 1);
                    int gz = Mathf.Clamp(Mathf.RoundToInt(hit.point.z / cellSize), -1, 1);
                    MoveToGridCell(gx, gz);
                }
            }
        }

        private void HandleKeyboardInput()
        {
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
                MoveToGridCell(currentGridX - 1, currentGridZ);
            else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
                MoveToGridCell(currentGridX + 1, currentGridZ);
            else if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
                MoveToGridCell(currentGridX, currentGridZ + 1);
            else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
                MoveToGridCell(currentGridX, currentGridZ - 1);
        }

        public void MoveToGridCell(int gx, int gz)
        {
            int nextX = Mathf.Clamp(gx, -1, 1);
            int nextZ = Mathf.Clamp(gz, -1, 1);
            bool moved = (nextX != currentGridX || nextZ != currentGridZ);
            currentGridX = nextX;
            currentGridZ = nextZ;
            targetPosition = new Vector3(currentGridX * cellSize, basketY, currentGridZ * cellSize);

            if (moved && isControllable)
            {
                SoundEffectsManager.Instance?.PlayBasketMove();
            }
        }

        public void SetControllable(bool enabled)
        {
            isControllable = enabled;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!isControllable) return;

            if (other.CompareTag("Apple") || other.CompareTag("Bomb"))
            {
                ItemController item = other.GetComponent<ItemController>();
                if (item != null)
                {
                    item.OnCaughtByBasket(gameDirector);
                }
                else
                {
                    if (other.CompareTag("Apple")) gameDirector?.GetApple();
                    else if (other.CompareTag("Bomb")) gameDirector?.GetBomb();
                    Destroy(other.gameObject);
                }
            }
        }
    }
}
