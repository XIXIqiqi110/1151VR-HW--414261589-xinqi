using System;
using UnityEngine;

namespace AppleCatch3D
{
    /// <summary>
    /// 掉落物控制腳本（掛載於 Apple 與 Bomb Prefab）：
    /// 1. 從上方依 dropSpeed 穩定往下掉落
    /// 2. 落地接觸舞台／地面或低於 destroyY 時立即自動 Destroy 釋放資源
    /// 3. 被籐籃接住時觸發 OnItemCaught 事件並通知 GameDirector 更新分數
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class ItemController : MonoBehaviour
    {
        [Header("掉落參數")]
        public float dropSpeed = 3.5f;
        [SerializeField] private float destroyY = 0.58f;
        [SerializeField] private float rotateSpeed = 90f;

        /// <summary>當物件被籐籃接住時觸發，參數為該物件的 Tag（Apple / Bomb）</summary>
        public event Action<string> OnItemCaught;

        private bool hasBeenCaught = false;
        private bool isDestroying = false;

        private void Update()
        {
            if (isDestroying) return;

            // 從上方往下掉落
            transform.Translate(0f, -dropSpeed * Time.deltaTime, 0f, Space.World);
            transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.Self);

            // 落地高度保底判定：觸及舞台表面立即自動 Destroy
            if (transform.position.y <= destroyY)
            {
                DestroySelf();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (hasBeenCaught || isDestroying) return;

            if (IsGroundSurface(other.gameObject))
            {
                DestroySelf();
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (hasBeenCaught || isDestroying) return;

            if (IsGroundSurface(collision.gameObject))
            {
                DestroySelf();
            }
        }

        private static bool IsGroundSurface(GameObject obj)
        {
            string n = obj.name;
            return n.Contains("Stage") || n.Contains("Tile") || n.Contains("Ground");
        }

        private void DestroySelf()
        {
            if (isDestroying) return;
            isDestroying = true;
            Destroy(gameObject);
        }

        /// <summary>
        /// 由 BasketController 於 OnTriggerEnter 呼叫，確保單次接取只觸發一次事件
        /// </summary>
        public void OnCaughtByBasket(GameDirector director)
        {
            if (hasBeenCaught || isDestroying) return;
            hasBeenCaught = true;

            OnItemCaught?.Invoke(gameObject.tag);

            if (director != null)
            {
                if (CompareTag("Apple"))
                {
                    director.GetApple();
                }
                else if (CompareTag("Bomb"))
                {
                    director.GetBomb();
                }
            }

            DestroySelf();
        }
    }
}
