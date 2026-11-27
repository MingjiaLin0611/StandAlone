using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Nightfall;

public class LeanTests
{
    [UnityTest] public IEnumerator WallsLimitBothSidesButOpenSpaceAllowsFullLean()
    {
        Vector3 origin=new Vector3(100,10,100);
        Assert.AreEqual(.28f,FirstPersonLean.LimitOffset(origin,Vector3.right,.28f),.001f);
        foreach(float sign in new[]{-1f,1f})
        {
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=origin+Vector3.right*(sign*.28f);
            wall.transform.localScale=new Vector3(.05f,2,2);Physics.SyncTransforms();
            float allowed=FirstPersonLean.LimitOffset(origin,Vector3.right,sign*.28f);
            Assert.AreEqual(sign,Mathf.Sign(allowed));Assert.Less(Mathf.Abs(allowed),.15f);Assert.Greater(Mathf.Abs(allowed),.08f);
            Object.Destroy(wall);yield return null;
        }
        Assert.AreEqual(0,FirstPersonLean.Direction(true,true));
        Assert.AreEqual(-1,FirstPersonLean.Direction(true,false));
        Assert.AreEqual(1,FirstPersonLean.Direction(false,true));
        Assert.AreEqual(0,FirstPersonLean.Direction(false,false));
    }
}
