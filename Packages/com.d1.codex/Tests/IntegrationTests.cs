using NUnit.Framework;
using UnityEngine;
using Newtonsoft.Json.Linq;
using System.IO;
using UnityEditor;
namespace D1.Codex
{
    public class IntegrationTests
    {
        [Test] public void ScopeFollowsProjectRoot()
        {
            var root=Directory.GetParent(Application.dataPath).FullName;
            Assert.IsTrue(Session.Matches(root));
            Assert.IsTrue(Session.Matches(root.ToLowerInvariant()+"\\"));
            Assert.IsFalse(Session.Matches(Application.dataPath));
            Assert.IsFalse(Session.Matches(root+"-other"));
            Assert.IsFalse(Session.Matches(null));
            Assert.IsTrue(Session.Id.EndsWith("@"+Session.Hash(Application.dataPath)));
        }
        [TestCase("Assets/../another.scene")]
        [TestCase("Assets/Invalid.unity")]
        [TestCase("C:/another.scene")]
        public void InvalidSceneIsRejected(string path)
        {
            var result=D1Scene.HandleCommand(new JObject{["action"]="create",["path"]=path});
            Assert.IsFalse(JObject.FromObject(result).Value<bool>("success"));
        }
        [Test] public void SidePanelCanRender()
        {
            var panel=ScriptableObject.CreateInstance<Panel>();
            try {
                panel.CreateGUI();
                Assert.Greater(panel.rootVisualElement.childCount,3);
            } finally {Object.DestroyImmediate(panel);}
        }
    }
}
