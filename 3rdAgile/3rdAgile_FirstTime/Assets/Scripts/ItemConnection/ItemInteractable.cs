using ExitGames.Client.Photon.StructWrapping;
using Fusion;
using Network.Player;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ItemInteractable : NetworkBehaviour, IInteractable
{
    public int RequiredPeople { get; private set; }

    // アイテムを運ぶプレイヤーのリスト
    public List<PlayerController> carriers = new List<PlayerController>();

    [Networked, Capacity(4)]
    public NetworkLinkedList<PlayerRef> carriersItem { get; }

    [Header("開くときの角度")]
    [SerializeField] private Vector3 openRotation;

    [Header("閉じるときの角度")]
    [SerializeField] private Vector3 closeRotation;

    [Header("宝箱の蓋")]
    [SerializeField] private Transform chestLid;

    [Header("オブジェクトのパーティクル")]
    [SerializeField] private GameObject particleObject;

    // IInteractableインターフェースの実装
    public Transform Transform => transform;

    public ItemDataStorage itemDataStorage;

    [SerializeField] private float followSpeed = 8.0f;
    [SerializeField] private Vector3 carryOffset = Vector3.zero;

    // 運搬中かどうかのフラグ
    public bool isCarrying = false;

    // アイテムを持っているかどうかのフラグ
    [Networked] public NetworkBool IsHaveItem { get; set; }

    // 運搬中で人手が欲しいことを知らせるフラグ
    [Networked] public NetworkBool IsHelpPeople { get; set; }

    public override void Spawned()
    {
        //Debug.Log("ItemInteractable Spawned");
        itemDataStorage = GetComponent<ItemDataStorage>();

        // アイテムの必要人数を取得
        // 必要人数の情報が書かれていなかった場合の保険として1人に設定する
        RequiredPeople = itemDataStorage.itemData.GetInt("RequiredPeople", 1);

        if (itemDataStorage.sampleMasterData.GetString("Name") == "SmallChest" ||
            itemDataStorage.sampleMasterData.GetString("Name") == "MimicChest" ||
            itemDataStorage.sampleMasterData.GetString("Name") == "LegendaryChest")
        {
            OpenChest();
        }

    }

    public bool CanInteract(PlayerController player)
    {
        if (itemDataStorage == null)
        {
            Debug.LogError("ItemDataStorageが見つかりませんでした。");
            return false;
        }

        if (carriers.Contains(player))
        {
            return false;
        }

        if (carriersItem.Contains(player.Object.InputAuthority))
        {
            return false;
        }

        // 現在の運び手の数が必要人数以上であれば、これ以上運び手を追加できない
        if (carriers.Count >= RequiredPeople)
        {
            return false;
        }

        return true;
    }

    public void Interact(PlayerController player)
    {
        if (!CanInteract(player))
            return;

        // プレイヤーを運び手リストに追加
        carriers.Add(player);
        carriersItem.Add(player.Object.InputAuthority);
        IsHaveItem = true;

        player.SetHoldingItem(this);
        Debug.Log(player.name + " が持った");

        PlayPickupSE(player.Object.InputAuthority);

        if (CanCarry())
        {
            StartCarry();
        }
        else
        {
            // 人数が不足しているとき
            IsHelpPeople = true;
        }
    }

    /// <summary>
    /// 宝箱の蓋を開く
    /// particleObjectを有効化してパーティクルを再生する
    /// </summary>
    private void OpenChest()
    {
        Debug.Log(
        $"OpenChest呼び出し: {gameObject.name}\n" +
        $"設定角度: {openRotation}\n" +
        $"変更前の角度: {chestLid.localEulerAngles}"
    );
        chestLid.localRotation = Quaternion.Euler(openRotation);
        particleObject.SetActive(true);

        Debug.Log($"変更後の角度: {chestLid.localEulerAngles}");
    }

    /// <summary>
    /// 宝箱の蓋を閉じる
    /// particleObjectを無効化してパーティクルを停止する
    /// </summary>
    private void CloseChest()
    {
        Debug.Log("宝箱を閉じる");
        chestLid.localRotation = Quaternion.Euler(closeRotation);
        particleObject.SetActive(false);
    }

    /// <summary>
    /// 運搬可能かの判定
    /// </summary>
    /// <returns></returns>
    private bool CanCarry()
    {
        return carriers.Count == RequiredPeople;
    }

    private void StartCarry()
    {
        isCarrying = true;
        IsHelpPeople = false;
        // 運搬中の処理
        //GetString()の中の文字はKeyに入力している文字と同じ文字を入力し、アイテムを指定するときはValueの文字を指定する
        if (itemDataStorage.sampleMasterData.GetString("Name") == "SmallChest" ||
            itemDataStorage.sampleMasterData.GetString("Name") == "MimicChest" ||
            itemDataStorage.sampleMasterData.GetString("Name") == "LegendaryChest")
        {
            Debug.Log("宝箱を拾った");
            CloseChest();
        }

        Vector3 center = GetCarriersCenter();
        carryOffset = transform.position - center;

        Debug.Log("アイテムを運び始める");
    }

    private Vector3 GetCarriersCenter()
    {
        Vector3 center = Vector3.zero;
        foreach (var carrier in carriers)
        {
            center += carrier.Transform.position;
        }
        center /= carriers.Count;

        return center;
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority) return;

        if (!isCarrying) return;

        // 運搬中の処理
        FollowCarries();
    }

    private void FollowCarries()
    {
        if (carriers.Count == 0) return;

        Vector3 center = Vector3.zero;

        foreach (var carrier in carriers)
        {
            center += carrier.Transform.position;
        }

        center /= carriers.Count;

        Vector3 targetPosition = center + carryOffset;

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            followSpeed * Runner.DeltaTime
        );
    }

    public void Release(PlayerController player)
    {
        if (!carriers.Contains(player)) return;

        carriers.Remove(player);
        carriersItem.Remove(player.Object.InputAuthority);
        IsHaveItem = false;
        player.ClearHoldingItem(this);

        if (carriers.Count < RequiredPeople)
        {
            isCarrying = false;
            IsHelpPeople = true;
            Debug.Log("人数不足でアイテムの運搬を中止");
        }

        if (carriers.Count == 0)
        {
            IsHelpPeople = false;
            Debug.Log("全員がアイテムを離した");
        }
    }

    /// <summary>
    /// このアイテムを運んでいるプレイヤーを全員解除する処理
    /// </summary>
    public void ReleaseAll()
    {
        //　アイテムを持っていない状態に戻す処理
        foreach (var carrier in carriers)
        {
            if (carrier != null)
            {
                carrier.ClearHoldingItem(this);
            }
        }

        // 運び手リストを空にする
        carriers.Clear();
        carriersItem.Clear();
        IsHaveItem = false;
        IsHelpPeople = true;
        // 運搬状態を終了する
        isCarrying = false;
    }

    /// <summary>
    /// アイテムを拾ったプレイヤーだけにSEを再生する
    /// StateAuthority側から呼び出す
    /// </summary>
    public void PlayPickupSE(PlayerRef target)
    {
        if (!Object.HasStateAuthority) return;

        RPC_PlayPickupSE(target);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_PlayPickupSE([RpcTarget] PlayerRef target)
    {
        if (Runner.LocalPlayer != target) return;

        SEManager seManager = FindAnyObjectByType<SEManager>();

        if (seManager == null) return;

        seManager.SEPlayOneShot(seManager.SEList.treasurePickupSE);
    }
}
