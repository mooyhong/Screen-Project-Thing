using UnityEngine;

namespace LedVenue
{
    /// <summary>
    /// The base of every game: put one subclass on an object in the game's own scene. The screens, the floor
    /// sensors and the admin screen are already there (<see cref="VenueRig"/>), so a game only reacts to steps and
    /// draws. It starts when its scene opens and ends when the admin switches to another scene.
    /// </summary>
    public abstract class FloorGame : MonoBehaviour
    {
        FloorInput input;
        bool hasBegun;

        /// <summary>The LED floor and wall to draw on. Set before <see cref="OnLayout"/> and <see cref="OnBegin"/>.</summary>
        protected FloorStage Stage { get; private set; }

        void Start()
        {
            VenueRig rig = VenueRig.Instance;
            if (!rig)
            {
                Debug.LogError($"[{GetType().Name}] No VenueRig in the game: Resources/{VenueRig.PrefabName}.prefab is missing.", this);
                enabled = false;
                return;
            }
            Stage = rig.Stage;
            input = rig.FloorInput;
            hasBegun = true;
            OnLayout();
            OnBegin();
            Stage.LayoutChanged += OnLayout;
            input.Stepped += OnStep;
        }

        void OnDestroy()
        {
            if (!hasBegun) return;
            Stage.LayoutChanged -= OnLayout;
            input.Stepped -= OnStep;
            OnEnd();
        }

        /// <summary>The scene has opened: set the game up.</summary>
        protected virtual void OnBegin() { }

        /// <summary>Fit the pictures to the LED floor and wall. Called before <see cref="OnBegin"/> and whenever the F3 page changes the sizes.</summary>
        protected virtual void OnLayout() { }

        /// <summary>Someone pressed the floor. A foot that stays down keeps calling this several times a second; there is no "foot up".</summary>
        protected abstract void OnStep(FloorStep step);

        /// <summary>The scene is closing: free what <see cref="OnBegin"/> made.</summary>
        protected virtual void OnEnd() { }
    }
}
