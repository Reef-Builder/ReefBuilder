using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ReefBuilder.Tests
{
    public class ResourcesPrefabPathsTests
    {
        const string ResourcesRoot = "Assets/_Project/Resources/";

        [Test]
        public void AllSavedPrefabNames_Resolve()
        {
            // Saves store prefab names relative to Resources/Prefabs/GameObjects;
            // RockScript and CoralScript load them back with Resources.Load.
            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { ResourcesRoot + "Prefabs/GameObjects" });
            Assert.That(guids.Length, Is.GreaterThanOrEqualTo(43));
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var resourcePath = path.Substring(ResourcesRoot.Length, path.Length - ResourcesRoot.Length - ".prefab".Length);
                Assert.IsNotNull(Resources.Load(resourcePath), resourcePath);
            }
        }

        [Test]
        public void RockPrefabs_ResolveUnderRocksFolder()
        {
            var rocks = Resources.LoadAll<GameObject>("Prefabs/GameObjects/Rocks");
            Assert.That(rocks, Is.Not.Empty);
        }
    }
}
