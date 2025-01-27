using Unity.Entities;
using Unity.VisualScripting;
using UnityEngine;

class PrefabAuthoringComponent : MonoBehaviour
{
    [SerializeField] private GameObject prefab;
    public GameObject Prefab { get => prefab; }
}

class PrefabAuthoringComponentBaker : Baker<PrefabAuthoringComponent>
{
    public override void Bake(PrefabAuthoringComponent authoring)
    {
        var entity = GetEntity(TransformUsageFlags.None);
        AddComponent(entity, new PlayerPrefabEntityComponent
        {
            Value = GetEntity(authoring.Prefab, TransformUsageFlags.Dynamic)
        });
    }
}
