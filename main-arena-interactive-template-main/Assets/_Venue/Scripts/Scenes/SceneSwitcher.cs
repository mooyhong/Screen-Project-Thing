using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LedVenue
{
    /// <summary>
    /// Switches between the game scenes of this project: every scene in File > Build Profiles > Scene List, in that
    /// order. The first one opens at start. A switch fades to black, swaps the scene and fades in; the venue rig
    /// (screens, floor sensors, admin screen) stays. It never starts another program.
    /// </summary>
    [RequireComponent(typeof(SceneCurtain))]
    public sealed class SceneSwitcher : MonoBehaviour
    {
        const string LogTag = "[SceneSwitcher] ";
        const int NoScene = -1;
        const string WordStart = "(?<=[a-z0-9])(?=[A-Z])";

        readonly List<string> names = new();
        SceneCurtain curtain;
        float openedAt;

        /// <summary>The scenes' names in key order (1-9, then 0): "StepRipples" reads "Step Ripples".</summary>
        public IReadOnlyList<string> Names => names;

        /// <summary>The open scene's place in <see cref="Names"/>, or -1 for a scene that is not in the Scene List.</summary>
        public int Current { get; private set; } = NoScene;

        /// <summary>The open scene's name.</summary>
        public string CurrentName => Current >= 0 ? names[Current] : SceneManager.GetActiveScene().name;

        /// <summary>True from the start of a switch until the new scene has faded in.</summary>
        public bool IsSwitching { get; private set; }

        /// <summary>Seconds each scene stays before the next one opens by itself (0 = only by hand).</summary>
        public float AutoRotateSeconds { get; private set; }

        /// <summary>Seconds until the next scene opens by itself, or -1 when it never does.</summary>
        public float NextSceneIn =>
            Rotates ? Mathf.Max(0f, AutoRotateSeconds - (Time.unscaledTime - openedAt)) : -1f;

        bool Rotates => AutoRotateSeconds > 0f && names.Count > 1;

        void Awake()
        {
            curtain = GetComponent<SceneCurtain>();
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
                names.Add(ReadableName(Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i))));
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        IEnumerator Start()
        {
            IsSwitching = true;
            NoteOpenScene(SceneManager.GetActiveScene());
            yield return null;          // the first scene has drawn once
            yield return curtain.Open();
            IsSwitching = false;
        }

        void Update()
        {
            if (Rotates && !IsSwitching && NextSceneIn <= 0f) Next();
        }

        /// <summary>Sets how long each scene stays (0 = only by hand). The open scene keeps the time it has already been on.</summary>
        public void SetAutoRotateSeconds(float seconds) => AutoRotateSeconds = Mathf.Max(0f, seconds);

        /// <summary>Opens the scene at that place in <see cref="Names"/>.</summary>
        /// <returns>False when there is no such scene or a switch is already under way.</returns>
        public bool SwitchTo(int index)
        {
            if (IsSwitching || index < 0 || index >= names.Count) return false;
            StartCoroutine(Switch(index));
            return true;
        }

        /// <summary>Opens the next scene; after the last comes the first.</summary>
        public bool Next() => names.Count > 0 && SwitchTo((Current + 1) % names.Count);

        /// <summary>Opens the current scene again from the start.</summary>
        public bool Restart() => SwitchTo(Current);

        IEnumerator Switch(int index)
        {
            IsSwitching = true;
            yield return curtain.Close();
            Debug.Log($"{LogTag}Opening scene {index + 1}/{names.Count}: {names[index]}", this);
            yield return SceneManager.LoadSceneAsync(index, LoadSceneMode.Single);
            yield return curtain.Open();
            IsSwitching = false;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive) return;
            NoteOpenScene(scene);
            WarnAboutOwnCameras(scene);
        }

        void NoteOpenScene(Scene scene)
        {
            Current = scene.buildIndex >= 0 && scene.buildIndex < names.Count ? scene.buildIndex : NoScene;
            openedAt = Time.unscaledTime;
        }

        // Unity's "Basic" scene comes with a Main Camera, which would draw over the admin screen on Display 1.
        void WarnAboutOwnCameras(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Camera extra in root.GetComponentsInChildren<Camera>())
                    if (!extra.targetTexture)
                        Debug.LogWarning($"{LogTag}Scene \"{scene.name}\" has its own camera \"{extra.name}\" drawing on Display {extra.targetDisplay + 1}. " +
                                         "The venue rig already has the floor and wall cameras: delete it, or give it a target texture.", extra);
        }

        static string ReadableName(string fileName) => Regex.Replace(fileName, WordStart, " ");
    }
}
