using NUnit.Framework;
using Game.Core;
using UnityEngine;
public class StickTests
{
    [Test] public void StickIsClamped()
    {
        Assert.AreEqual(Vector2.zero, Stick.Direction(Vector2.one,0));
        Assert.AreEqual(Vector2.up,Stick.Direction(Vector2.up*200,80));
        Assert.AreEqual(Vector2.right*.5f,Stick.Direction(Vector2.right,2));
    }
}
