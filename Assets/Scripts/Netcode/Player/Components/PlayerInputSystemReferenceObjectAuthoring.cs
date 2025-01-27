using Unity.Entities;
using UnityEngine;
using UnityEngine.InputSystem;

class PlayerInputSystemReferenceObjectAuthoring : MonoBehaviour
{
    [SerializeField] private InputActionAsset Asset;
    class PlayerInputSystemReferenceObjectAuthoringBaker : Baker<PlayerInputSystemReferenceObjectAuthoring>
    {
        public override void Bake(PlayerInputSystemReferenceObjectAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.None);
            AddComponentObject(entity, new PlayerInputSystemReferenceObject
            {
                Value = authoring.Asset
            });
        }
    }
}


