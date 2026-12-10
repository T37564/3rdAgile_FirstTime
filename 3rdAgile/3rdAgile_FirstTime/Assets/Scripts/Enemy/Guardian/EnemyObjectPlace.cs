using NUnit.Framework;
using System.Collections.Generic;
using Unity.AI.Navigation;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;

public class EnemyObjectPlace : MonoBehaviour
{
    private Dictionary<StageTypeKinds, List<BoxCollider>> groundDictionary = new();


    public Vector3 GetRandomPosition(StageTypeKinds stageType)
    {
        List<BoxCollider> grounds = new();

        // StageTypeSettingクラスのインスタンスをすべて取得し、指定されたStageTypeに一致するものを探す
        StageTypeSetting[] stages = FindObjectsByType<StageTypeSetting>(FindObjectsSortMode.None);
        foreach (StageTypeSetting stage in stages)
        {
            if (stage.StageType != stageType)
            {
                continue;
            }
            Transform[] children=stage.GetComponentsInChildren<Transform>();
            foreach (Transform child in children)
            {
                // ItemGroundタグがついていないオブジェクトはスキップ
                if (!child.CompareTag("ItemGround"))
                {
                    continue;
                }
                BoxCollider boxCollider = child.GetComponent<BoxCollider>();

                // BoxColliderが存在する場合、groundsリストに追加
                if (boxCollider != null)
                {
                    grounds.Add(boxCollider);
                }
            }
        }

        if (grounds.Count == 0)
        {
            Debug.LogError(
                $"{stageType} の敵出現用地面がありません"
            );

            return Vector3.zero;
        }

        // ランダムに1つのBoxColliderを選択
        BoxCollider ground = grounds[Random.Range(0, grounds.Count)];

        Physics.SyncTransforms();

        // groundのオブジェクトの範囲を取得
        Bounds boxBounds=ground.bounds;

        // 生成位置をランダムに決定する
        float x = Random.Range(boxBounds.min.x + 0.5f, boxBounds.max.x - 0.5f);
        float z = Random.Range(boxBounds.min.z + 0.5f, boxBounds.max.z - 0.5f);
        float y=boxBounds.max.y;
        
        // 生成位置を決定
        Vector3 position = new Vector3(x, y, z);
        //Debug.Log($"生成位置: {position}");
        
        return position;
    }
}
