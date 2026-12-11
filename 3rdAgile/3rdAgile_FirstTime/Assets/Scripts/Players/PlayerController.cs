//=========================================================================
// 制作者：スズキ
//=========================================================================

using UnityEngine;
using Fusion;
using System;

namespace Network.Player
{
    public interface IDamage
    {
        void TakeDamage(int damage);
    }

    /// <summary>
    /// プレイヤーの移動、アイテムの持ち運び、ダメージ処理、インタラクト処理を担当するクラス
    /// </summary>
    [RequireComponent(typeof(PlayerInputHandler))]
    public class PlayerController : NetworkBehaviour, IDamage, IInteractable
    {
        #region イベント
        // プレイヤーがアイテムを拾ったときのイベント
        public event Action OnPickUpItem;
        // プレイヤーの生死に関するイベント
        public event Action OnPlayerDied;
        public event Action OnPlayerRevived;
        #endregion

        #region READONLY
        // プレイヤーのタグ
        private readonly string PLAYER_TAG_NAME = "Player";
        // プレイヤー死亡時のタグ
        private readonly string PLAYER_DEATH_TAG_NAME = "DeathPlayer";

        private readonly float RESPAWN_JUDGE_HEIGHT = -10.0f;
        private readonly Vector3 RESPAWN_POSITION = new Vector3(0.0f, 1.5f, -3.0f);
        #endregion

        [Header("-- Player Settings --")]
        [Header("プレイヤーの移動速度")]
        [SerializeField] private float moveSpeed = 7.0f;
        [SerializeField] private float carryingMoveSpeed = 6.0f;

        [Header("インタラクト判定半径")]
        [SerializeField] private float interactRadius = 2.0f;

        [Header("インタラクト対象レイヤー")]
        [SerializeField] private LayerMask interactLayerMask;

        [Header("アイテムを持っているときの最大距離")]
        [SerializeField] private float maxCarryDistance = 1.0f;

        [Header("FPS視点のマウス感度")]
        [SerializeField] private float mouseSensitivity = 0.1f;

        #region ネットワーク共有変数
        [Networked] public NetworkBool IsHoldingItem { get; set; }

        [Networked] public NetworkBool PreviousInteractPressed { get; set; }
        [Networked] public NetworkBool PreviousInteractHeld { get; set; }

        [Networked] public NetworkBool IsAlive { get; set; }
        #endregion

        // ローカルでプレイヤーの入力を受け取るためのコンポーネント
        private PlayerInputHandler inputHandler;

        private CharacterController characterController;

        // アニメーション制御用のコンポーネント
        private Animator animator;

        #region 前のフレームの状態を保存するための変数
        private bool prevAlive;

        private bool prevHoldingItem;
        #endregion

        // プレイヤーが現在持っているアイテム（持っていないときはnull）
        public ItemInteractable holdingItem;

        // プレイヤーの現在の回転角度
        private Quaternion currentAngle = Quaternion.identity;

        // IInteractableインターフェースの実装
        public Transform Transform => transform;

        // プレイヤーのHP
        [Networked] public int playerHp { get; set; } = 3;

        private int prevHp = 0;

        // InGameUIController参照用
        private InGameUIController gameUIController = null;

        public bool isAliveCount = false;

        private bool isInStartArea = false;
        public bool IsInStartArea => isInStartArea;

        [SerializeField] private Vector3 startAreaCenter;
        [SerializeField] private Vector3 startAreaSize;

        private DungeonMapMemberMarker memberMarker;

        /// <summary>
        /// InGameUIController の参照取得
        /// </summary>
        private void Start()
        {
            gameUIController = FindAnyObjectByType<InGameUIController>();
        }

        /// <summary>
        /// ネットワーク上でオブジェクトが確定したときに呼び出されるコールバック関数
        /// UnityのStart()のようなものだが、ネットワーク上でオブジェクトが確定したときに呼び出されるため、
        /// ネットワークオブジェクトの初期化に適している
        /// </summary>
        public override void Spawned()
        {
            inputHandler = GetComponent<PlayerInputHandler>();
            animator = GetComponent<Animator>();
            characterController = GetComponent<CharacterController>();

            characterController.enabled = Object.HasStateAuthority;

            // StateAuthority側で初期化
            if (Object.HasStateAuthority)
            {
                IsAlive = true;
                IsHoldingItem = false;

                interactLayerMask = LayerMask.GetMask("Item", "Player");

                isInStartArea = true;
            }

            prevAlive = IsAlive;
            prevHoldingItem = IsHoldingItem;
            prevHp = playerHp;

            // 仲間のプレイヤーをマップに登録
            if (!Object.HasInputAuthority)
            {
                memberMarker = FindAnyObjectByType<DungeonMapMemberMarker>();

                if (memberMarker != null)
                {
                    memberMarker.RegisterMember(this);
                }

                return;
            }

            // 以下は自分のプレイヤー専用処理
            PlayerInputGetter inputGetter = FindAnyObjectByType<PlayerInputGetter>();

            if (inputGetter != null)
            {
                inputGetter.RegisterLocalInput(inputHandler);
            }

            DungeonMapPlayerMarker marker = FindAnyObjectByType<DungeonMapPlayerMarker>();

            if (marker != null)
            {
                marker.SetPlayer(transform);
            }
        }

        /// <summary>
        /// プレイヤーの状態に合わせてタグ変更
        /// </summary>
        private void Update()
        {
            if (IsAlive)
            {
                gameObject.tag = PLAYER_TAG_NAME;
            }
            else
            {
                gameObject.tag = PLAYER_DEATH_TAG_NAME;
            }
        }

        /// <summary>
        /// ネットワーク上でオブジェクトが確定した後、毎Tick呼び出されるコールバック関数
        /// </summary>
        public override void FixedUpdateNetwork()
        {
            isInStartArea = InStartArea(transform.position);

            // 入力を取得
            if (!GetInput<PlayerInputData>(out var input)) return;

            if (Runner.IsForward)
            {
                UpdateAnimation(input.move);
            }

            if (!Object.HasStateAuthority) return;

            if (transform.position.y <= RESPAWN_JUDGE_HEIGHT)
            {
                Respawn();
            }

            // 入力状態の変化を検出
            bool justPressed = input.interactPressed && !PreviousInteractPressed;

            bool justHeld = input.interactHeld && !PreviousInteractHeld;

            // 前回の入力状態を更新
            PreviousInteractPressed = input.interactPressed;
            PreviousInteractHeld = input.interactHeld;

            // 死亡中は移動やインタラクトを受け付けない
            if (!IsAlive) return;

            if (input.isFPS)
            {
                RotateFPS(input.lookX);
            }

            // 移動処理
            Move(input.move, input.isFPS);

            // インタラクト処理
            if (justPressed && IsHoldingItem)
            {
                TryDropItem();
            }
            else if (justHeld && !IsHoldingItem)
            {
                TryInteract();
            }
        }

        /// <summary>
        /// アニメーション再生処理
        /// </summary>
        private void UpdateAnimation(Vector2 moveInput)
        {
            bool isMoving = moveInput.sqrMagnitude > 0.01f;

            bool isRunning = moveInput.magnitude > 0.8f;

            animator.SetBool("Walk", isMoving && !isRunning);

            animator.SetBool("Run", isRunning);
        }

        /// <summary>
        /// 受け取ったVector2型を使って移動
        /// </summary>
        private void Move(Vector2 moveInput, bool isFPS)
        {
            Vector3 move = new Vector3(moveInput.x, 0f, moveInput.y);

            // 斜め移動の速度補正
            if (move.sqrMagnitude > 1f)
            {
                move.Normalize();
            }

            // アイテム所持状態による速度変更
            float speed = IsHoldingItem
                ? carryingMoveSpeed
                : moveSpeed;

            // 移動予定座標
            Vector3 nextPosition =
                transform.position + move * carryingMoveSpeed * Runner.DeltaTime;

            // アイテム運搬時の移動制限
            if (IsHoldingItem && holdingItem != null)
            {
                Vector3 itemPosition = holdingItem.Transform.position;

                Vector3 offset = nextPosition - itemPosition;
                offset.y = 0f;

                if (offset.sqrMagnitude >
                    maxCarryDistance * maxCarryDistance)
                {
                    offset = offset.normalized * maxCarryDistance;

                    nextPosition.x = itemPosition.x + offset.x;
                    nextPosition.z = itemPosition.z + offset.z;
                }
            }
            else if (move.sqrMagnitude > 0.01f)
            {
                currentAngle = Quaternion.LookRotation(move);
                transform.rotation = currentAngle;
            }

            // 現在座標からの移動量を計算
            Vector3 displacement = nextPosition - transform.position;

            // 衝突判定を伴う移動
            characterController.Move(displacement);

            UpdateAnimation(moveInput);
        }

        private Vector3 CalculateMoveDirection(Vector2 input, bool isFPS)
        {
            if (isFPS)
            {
                return transform.forward * input.y + transform.right * input.x;
            }

            return new Vector3(input.x, 0f, input.y);
        }

        private void RotateFPS(float lookX)
        {
            float yaw = lookX * mouseSensitivity;

            transform.Rotate(0.0f, yaw, 0.0f);
        }

        /// <summary>
        /// インタラクト処理
        /// </summary>
        private void TryInteract()
        {
            // プレイヤーの周囲にあるインタラクト可能なオブジェクトを探す
            IInteractable target = FindNearestInteractable();

            // インタラクト可能なオブジェクトが見つかった場合は、インタラクト処理を実行
            if (target == null) return;
            if (!target.CanInteract(this)) return;

            target.Interact(this);
        }

        private void TryDropItem()
        {
            if (!Object.HasStateAuthority) return;
            if (!IsHoldingItem) return;
            if (holdingItem == null) return;


            holdingItem.Release(this);
        }

        private IInteractable FindNearestInteractable()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, interactRadius, interactLayerMask);

            IInteractable nearest = null;
            float minSqrDistance = float.MaxValue;

            foreach (Collider hit in hits)
            {
                if (hit.transform == transform) continue;


                IInteractable interactable = hit.GetComponentInParent<IInteractable>();
                if (interactable == null) continue;

                if (interactable.Transform == transform) continue;

                float sqrDistance = (interactable.Transform.position - transform.position).sqrMagnitude;

                if (sqrDistance < minSqrDistance)
                {
                    minSqrDistance = sqrDistance;
                    nearest = interactable;
                }
            }

            return nearest;
        }

        public void SetHoldingItem(ItemInteractable item)
        {
            if (!Object.HasStateAuthority) return;

            holdingItem = item;
            IsHoldingItem = true;
        }
        public void ClearHoldingItem(ItemInteractable item)
        {
            if (!Object.HasStateAuthority) return;
            if (holdingItem != item) return;

            holdingItem = null;
            IsHoldingItem = false;
        }

        private bool InStartArea(Vector3 position)
        {
            Vector3 halfSize = startAreaSize * 0.5f;

            return position.x >= startAreaCenter.x - halfSize.x &&
                   position.x <= startAreaCenter.x + halfSize.x &&
                   position.z >= startAreaCenter.z - halfSize.z &&
                   position.z <= startAreaCenter.z + halfSize.z;
        }

        /// <summary>
        /// ローカル通知用の関数
        /// </summary>
        public override void Render()
        {
            if (prevAlive && !IsAlive)
            {
                animator.SetBool("IsDeath", true);
                OnPlayerDied?.Invoke();
            }

            if (!prevAlive && IsAlive)
            {
                animator.SetBool("IsDeath", false);
                OnPlayerRevived?.Invoke();
            }


            if (!prevHoldingItem && IsHoldingItem)
            {
                OnPickUpItem?.Invoke();
            }

            prevAlive = IsAlive;
            prevHoldingItem = IsHoldingItem;

            if (Object.HasInputAuthority && prevHp != playerHp)
            {
                gameUIController.PlayerHPDisplay(playerHp);
                prevHp = playerHp;
            }
        }

        /// <summary>
        /// モンスターからダメージを受けたときに実行される関数
        /// </summary>
        public void TakeDamage(int damage)
        {
            if (!Object.HasStateAuthority) return;
            if (!IsAlive) return;

            playerHp -= damage;

            if (holdingItem != null)
            {
                holdingItem.Release(this);
                holdingItem = null;
            }

            IsHoldingItem = false;

            // 死亡時
            if (playerHp <= 0)
            {
                IsAlive = false;
            }
        }

        public void Revive()
        {
            if (!Object.HasStateAuthority) return;
            if (IsAlive) return;

            playerHp = 3;
            IsAlive = true;
        }

        private void Respawn()
        {
            if (!Object.HasStateAuthority) return;

            characterController.enabled = false;

            transform.position = RESPAWN_POSITION;

            characterController.enabled = true;
        }


        // =========================
        // IInteractable 実装
        // 「死亡中プレイヤーは蘇生対象になる」
        // =========================

        public bool CanInteract(PlayerController player)
        {
            if (player == null) return false;

            // 自分自身にはインタラクトしない
            if (player == this) return false;

            // 死亡中のプレイヤーだけ蘇生対象
            return !IsAlive;
        }

        public void Interact(PlayerController player)
        {
            if (!Object.HasStateAuthority) return;
            if (IsAlive) return;

            Revive();
        }


        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (memberMarker != null)
            {
                memberMarker.UnregisterMember(this);
            }
        }
    }
}
