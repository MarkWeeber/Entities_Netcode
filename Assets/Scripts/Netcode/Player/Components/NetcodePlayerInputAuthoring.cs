using Unity.Entities;
using UnityEngine;

class NetcodePlayerInputAuthoring : MonoBehaviour
{
    
}

class NetcodePlayerInputAuthoringBaker : Baker<NetcodePlayerInputAuthoring>
{
    public override void Bake(NetcodePlayerInputAuthoring authoring)
    {
        var entity = GetEntity(TransformUsageFlags.Dynamic);
        AddComponent(entity, new NetcodePlayerInputComponent());
    }
}
