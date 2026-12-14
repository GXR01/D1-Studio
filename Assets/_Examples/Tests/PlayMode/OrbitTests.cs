using NUnit.Framework;
using System.Collections;
using D1.Examples;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;

public class OrbitTests
{
    [UnityTest] public IEnumerator DemoPlays()
    {
        yield return SceneManager.LoadSceneAsync(0);
        var demo=Object.FindObjectOfType<OrbitRun>();
        yield return null;
        Assert.IsNotNull(demo);
        Assert.IsNotNull(demo.Player);
        demo.Player.position=GameObject.Find("Shard").transform.position;
        yield return null;
        yield return null;
        Assert.AreEqual(1,demo.Score);
        demo.Restart();
        Assert.AreEqual(0,demo.Score);
        Assert.AreEqual(0,demo.Player.position.x);
    }
}
