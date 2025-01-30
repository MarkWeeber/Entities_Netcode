using Unity.Entities;
using Unity.VisualScripting;
using UnityEngine;

public class PrefabAuthoringComponent : MonoBehaviour
{
    public GameObject prefab;
    private class PrefabAuthoringComponentBaker : Baker<PrefabAuthoringComponent>
    {
        public override void Bake(PrefabAuthoringComponent authoring)
        {
            var entity = GetEntity(TransformUsageFlags.None);
            AddComponent(entity, new PlayerPrefabEntityComponent
            {
                Value = GetEntity(authoring.prefab, TransformUsageFlags.Dynamic)
            });
        }
    }
}


