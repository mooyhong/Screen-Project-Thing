using System.Collections;
using MoonCellLEDInput;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LedVenue.Tests
{
    /// <summary>The rig comes up by itself, steps reach the open game, and the rig survives a scene switch.</summary>
    public sealed class VenueRigTests
    {
        const float SwitchTimeoutSeconds = 30f;
        const string TestRunnerScene = "Init Test Scene";    // the Test Runner adds its own scene to the list

        static IEnumerator Open(int scene)
        {
            SceneSwitcher scenes = VenueRig.Instance.Scenes;
            yield return WaitUntilReady(scenes);
            Assert.IsTrue(scenes.SwitchTo(scene));
            yield return WaitUntilReady(scenes);
            Assert.AreEqual(scene, scenes.Current);
        }

        static IEnumerator WaitUntilReady(SceneSwitcher scenes)
        {
            float giveUpAt = Time.realtimeSinceStartup + SwitchTimeoutSeconds;
            while (scenes.IsSwitching && Time.realtimeSinceStartup < giveUpAt) yield return null;
            Assert.IsFalse(scenes.IsSwitching, "The scene switch never finished.");
        }

        [UnityTest]
        public IEnumerator EverySceneOpensWithOneGameAndTheSameRig()
        {
            VenueRig rig = VenueRig.Instance;
            var sensors = rig.GetComponent<LedInputSystem>();
            for (int scene = 0; scene < rig.Scenes.Names.Count; scene++)
            {
                if (rig.Scenes.Names[scene].Contains(TestRunnerScene)) continue;
                yield return Open(scene);
                Assert.AreEqual(1, Object.FindObjectsByType<FloorGame>(FindObjectsSortMode.None).Length);
                Assert.AreSame(rig, VenueRig.Instance);
                Assert.AreSame(sensors, Object.FindFirstObjectByType<LedInputSystem>());
                Assert.AreEqual(SceneManager.GetActiveScene().buildIndex, scene);
            }
        }

        [UnityTest]
        public IEnumerator ASensorPressBecomesAStepAtTheRightPlace()
        {
            yield return Open(0);
            VenueRig rig = VenueRig.Instance;
            FloorStep? got = null;
            void Note(FloorStep step) => got = step;
            rig.FloorInput.Stepped += Note;
            Vector2Int grid = rig.Stage.Grid;
            rig.GetComponent<LedInputSystem>().OnRawSensorPress.Invoke(grid.x - 1, 0);   // the top-right sensor
            rig.FloorInput.Stepped -= Note;

            Assert.IsTrue(got.HasValue);
            Assert.AreEqual(rig.Stage.Size.x * .5f, got.Value.Position.x, .1f);
            Assert.AreEqual(rig.Stage.Size.y * .5f, got.Value.Position.z, .1f);
            Assert.AreEqual(new Vector2Int(grid.x - 1, 0), rig.Stage.WorldToCell(got.Value.Position));
        }
    }
}
