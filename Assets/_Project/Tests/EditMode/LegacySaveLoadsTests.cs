using System.IO;
using NUnit.Framework;

namespace ReefBuilder.Tests
{
    public class LegacySaveLoadsTests
    {
        const string FixturePath = "Assets/_Project/Tests/EditMode/Fixtures/legacy_save.gd";

        [Test]
        public void LegacyFixture_Deserializes()
        {
            // Written by the pre-refactor build (types in Assembly-CSharp, no namespace).
            using (var stream = File.OpenRead(FixturePath))
            {
                var save = SaveLoad.Deserialize(stream);

                Assert.AreEqual(123, save.polyps);
                Assert.AreEqual(4, save.fossils);
                Assert.AreEqual(56, save.gameCounter);
                Assert.AreEqual("BrainCoral", save.coral[0].prefab);
                Assert.AreEqual(1.5f, save.coral[0].relativeSize);
                Assert.AreEqual("Rock1", save.objects[0].prefab);
                Assert.AreEqual(1, save.fish.Count);
            }
        }

        [Test]
        public void NewSave_RoundTrips()
        {
            var original = new GameData
            {
                polyps = 7, fossils = 8, gameCounter = 9, lastTime = new System.DateTime(2026, 12, 21),
                fish = new System.Collections.Generic.List<FishData>(),
                coral = new System.Collections.Generic.List<CoralData> { new CoralData { prefab = "Anemone" } },
                objects = new System.Collections.Generic.List<RockData>(),
            };
            using (var stream = new MemoryStream())
            {
#pragma warning disable UAC0023 // the save format is BinaryFormatter by design
                new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter().Serialize(stream, original);
#pragma warning restore UAC0023
                stream.Position = 0;
                var save = SaveLoad.Deserialize(stream);

                Assert.AreEqual(7, save.polyps);
                Assert.AreEqual(original.lastTime, save.lastTime);
                Assert.AreEqual("Anemone", save.coral[0].prefab);
            }
        }
    }
}
