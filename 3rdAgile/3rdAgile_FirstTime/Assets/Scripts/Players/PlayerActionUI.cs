// -----------------------------------------------------------------------------------
// プレイヤーがアイテムを拾える状況で表示する行動UIの制御クラス
// PlayerActionUI.cs
// Create.by TakahashiSaya
//-----------------------------------------------------------------------------------
using Fusion;
using Network.Player;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerActionUI : MonoBehaviour
{
    // UI表示時に使用する文字
    private readonly string TO_PICK_UP = "拾う";
    private readonly string THROW_AWAY = "捨てる";

    // アイテム納品箱まで案内する矢印のタグ名
    private readonly string GREEN_ARROW_TAG_NAME = "GreenArrow";

    // アイテムのタグ名
    private readonly string ITEM_TAG_NAME = "Item";

    [Header("実行可能なアクションを表示するテキスト")]
    [SerializeField] private TextMeshProUGUI actionText = null;

    [Header("アイテム取得時に使用するキャンバス")]
    [SerializeField] private GameObject itemCanvas = null;
    [Header("お宝運搬中表示UI")]
    [SerializeField] private GameObject playerCanvas = null;

    [Header("ゲームパッド用のボタンUI")]
    [SerializeField] private Image actionImageGamepad = null;
    [Header("キーボード・マウス用のボタンUI")]
    [SerializeField] private Image actionImageMouce = null;

    [Header("アイテムの金額表示テキスト")]
    [SerializeField] private TextMeshProUGUI itemPriceText = null;
    [Header("アイテムの運搬人数表示テキスト")]
    [SerializeField] private TextMeshProUGUI itemTransportCountText = null;


    // 現在触れているアイテムを保持する
    private Collider currentItem = null;

    // プレイヤーコントローラー参照用
    private PlayerController playerController = null;

    // アイテムの情報
    private Item itemData = null;

    // アイテム納品箱まで案内する矢印
    private GameObject greenArrow = null;

    // アイテムの運搬人数参照用
    private ItemInteractable itemInteractable = null;

    // ゲーム参加人数を保持する変数
    private int numberOfParticipants = 0;

    /// <summary>
    /// 参照用プレイヤーコントローラー取得、UIの初期化
    /// </summary>
    private void Start()
    {
        playerController = GetComponentInParent<PlayerController>();

        greenArrow = GameObject.FindGameObjectWithTag(GREEN_ARROW_TAG_NAME);

        ActionUIDisplay(false);

        playerCanvas.SetActive(false);

        // PlayerController が取得できなかった場合は処理を終了
        if (playerController == null) return;

        // 自分が操作していないプレイヤーのUIは無効化する
        if (!playerController.HasInputAuthority)
        {
            gameObject.SetActive(false);
            return;
        }

        NetworkRunner runner = NetworkGameStarter.Instance.networkRunner;

        if (runner == null) return;
        numberOfParticipants = runner.ActivePlayers.Count();
    }

    /// <summary>
    /// アイテムに触れたときにUIを表示する
    /// </summary>
    private void OnTriggerEnter(Collider other)
    {
        if (playerController == null || !playerController.HasInputAuthority) return;

        // Itemタグのオブジェクトに触れたときUIを表示
        if (other.CompareTag(ITEM_TAG_NAME) && itemInteractable == null)
        {
            itemInteractable = other.GetComponent<ItemInteractable>();
            itemData = other.GetComponent<Item>();
            currentItem = other;
            actionText.text = TO_PICK_UP;
            actionText.fontSize = 0.3f;
            ActionUIDisplay(true);
        }
    }

    /// <summary>
    /// アイテムに振れている間、UIの表示状態を更新する
    /// </summary>
    private void OnTriggerStay(Collider other)
    {
        if (playerController == null || !playerController.HasInputAuthority) return;

        // 現在の対象アイテム以外は処理しない
        if (other != currentItem) return;

        if (itemInteractable == null || itemData == null) return;
        if (itemData.ItemData == null) return;

        ItemUIChangePosition(other.transform);

        // 必要人数を取得
        if (!int.TryParse(itemData.ItemData.ItemTransportCount, out int requiredCount)) return;

        // 必要人数がそろっているか判定
        bool isEnoughPeople = itemInteractable.carriersItem.Count >= requiredCount;
        // 自分が運搬メンバーに含まれているか
        PlayerRef myPlayerRef = playerController.Object.InputAuthority;
        // 自分が運搬メンバーに含まれているか
        bool isCarryingItem = itemInteractable.carriersItem.Contains(myPlayerRef);

        if (isCarryingItem)
        {
            actionText.text = THROW_AWAY;
            actionText.fontSize = 0.2f;
        }
        else
        {
            actionText.text = TO_PICK_UP;
            actionText.fontSize = 0.3f;
        }

        // 人数が不足していれば、ほかのプレイヤーも参加できる
        ActionUIDisplay(!isEnoughPeople);
        // 矢印は、必要人数がそろい、自分も運搬している場合だけ表示
        SetVisible(isEnoughPeople && isCarryingItem);
    }

    /// <summary>
    /// アイテムが離れたときにUIを非表示
    /// </summary>
    private void OnTriggerExit(Collider other)
    {
        if (playerController == null || !playerController.HasInputAuthority) return;

        if (other != currentItem) return;
        // アイテムから離れたら行動UIを非表示
        ActionUIDisplay(false);

        // 持っていない または　アイテムから離れた場合は参照を解除
        if (itemInteractable == null || !itemInteractable.IsHaveItem)
        {
            currentItem = null;
            itemInteractable = null;
            itemData = null;

            SetVisible(false);
        }
    }

    /// <summary>
    /// 行動UIの表示状態を更新する
    /// </summary>
    private void Update()
    {
        if (playerController == null || !playerController.HasInputAuthority) return;
        // 現在のアイテムから離れており、アイテムも持っていない場合
        if (currentItem == null || !currentItem.bounds.Intersects(GetComponent<Collider>().bounds))
        {
            if (itemInteractable != null && !itemInteractable.IsHaveItem)
            {
                currentItem = null;
                itemInteractable = null;
                itemData = null;

                ActionUIDisplay(false);
                SetVisible(false);
            }
        }
        // アイテムを離したとき
        if (itemInteractable == null)
        {
            ActionUIDisplay(false);
            SetVisible(false);
            return;
        }
    }

    /// <summary>
    /// 行動UIの表示・非表示を切り替え、入力デバイスに応じたボタン画像切り替え
    /// </summary>
    private void ActionUIDisplay(bool display)
    {
        itemCanvas.SetActive(display);

        if (itemData != null && itemInteractable != null)
        {
            // アイテムの金額と運搬人数をUIに反映する
            itemPriceText.text = itemData.ItemData.ItemPrice;

            // 伝説の宝箱だった場合
            if (itemData.SampleMasterData != null && itemData.SampleMasterData.id == 16)
            {
                // 表示人数を部屋にいる人数にする
                itemTransportCountText.text = "<color=#FF0000>" + itemInteractable.carriersItem.Count + "</color>" + "/" + numberOfParticipants;

            }
            else
            {
                itemTransportCountText.text = "<color=#FF0000>" + itemInteractable.carriersItem.Count + "</color>" + "/" + itemData.ItemData.ItemTransportCount;
            }
        }

        // 「拾う」テキストを表示、非表示にする
        if (!display)
        {
            actionText.text = "";
        }

        // ボタン画像を一度すべて非表示にする
        actionImageGamepad.enabled = false;
        actionImageMouce.enabled = false;

        // UI非表示時は処理を終了する
        if (!display) return;

        // 使用中の入力デバイスに応じてボタンUIを表示する
        if (Gamepad.current != null)
        {
            // ゲームパッド版UIの表示
            actionImageGamepad.enabled = true;
        }
        else
        {
            // キーボード・マウス用UIを表示
            actionImageMouce.enabled = true;
        }
    }

    /// <summary>
    /// UIの位置をアイテムの位置に合わせて更新する処理
    /// </summary>
    private void ItemUIChangePosition(Transform itemPosition)
    {
        Vector3 item=new Vector3(itemPosition.position.x, itemPosition.position.y + 0.5f, itemPosition.position.z);
        // UIの表示位置を更新
        itemCanvas.transform.position = item;
    }

    /// <summary>
    /// 納品先への矢印の表示・非表示を切り替える
    /// </summary>
    public void SetVisible(bool visible)
    {
        greenArrow.gameObject.SetActive(visible);
        playerCanvas.SetActive(visible);
    }
}