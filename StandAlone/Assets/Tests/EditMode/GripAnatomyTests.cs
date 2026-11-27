using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class GripAnatomyTests
{
    [TestCase("R",1f)]
    [TestCase("L",-1f)]
    public void AnatomicalHandOccupiesItsOwnSideAndCurlsTowardPalm(string side,float sign)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Operator.prefab");
        Assert.IsNotNull(prefab);
        var bones=prefab.GetComponentsInChildren<Transform>();
        Transform Bone(string name)=>bones.First(t=>t.name=="J_Bip_"+side+"_"+name);
        var gun=bones.First(t=>t.name=="Training carbine");var hand=Bone("Hand");
        Assert.Greater(gun.InverseTransformPoint(hand.position).x*sign,.01f,"Right hand must be right of the rifle, left hand left of it, looking along the muzzle");
        var forward=Bone("Middle1").localPosition.normalized;
        var across=Bone("Little1").localPosition-Bone("Index1").localPosition;
        var palm=Vector3.Cross(forward,across).normalized*(side=="R"?-1:1);
        var worldPalm=hand.TransformDirection(palm);
        var contactNormal=side=="R"?-gun.right:gun.up;
        Assert.Greater(Vector3.Dot(worldPalm,contactNormal),.8f,"Right palm faces the grip; left palm supports the fore-end from below");
        var firstPhalanx=(Bone("Middle2").position-Bone("Middle1").position).normalized;
        Assert.Greater(Vector3.Dot(firstPhalanx,worldPalm),.2f,"Fingers must flex toward the palm rather than extend backward");
        if(side=="R")Assert.Greater(gun.InverseTransformPoint(Bone("Index3_end").position).z,.03f,"Index finger reaches toward the trigger rather than gripping like the other fingers");
    }
}
