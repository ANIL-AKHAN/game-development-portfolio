using UnityEngine;

namespace MetroDrift
{
    // Upper-body inertia layers over the existing skate pose before leg IK.
    // Gameplay timing, collision, the deck and the rider root stay authoritative.
    public partial class MetroPresentation
    {
        float cityCarveLag, cityHeadLag, cityLandingLag;

        void ApplyCitySecondaryPose(MetroRun run, float carve)
        {
            float landing = Mathf.Clamp01(Motion.Landing);
            float strength = (1 - Motion.Crouch) *
                (run.WallRiding || run.Manualing || run.TrickActive ? .35f : 1f);
            float target = Mathf.Clamp(carve, -1, 1) * strength;
            if (snapPose)
            {
                cityCarveLag = cityHeadLag = target;
                cityLandingLag = landing;
            }
            else
            {
                // Simulation time freezes this layer together with the existing pose.
                float dt = Mathf.Max(0, poseDelta);
                cityCarveLag = Mathf.Lerp(cityCarveLag, target, 1 - Mathf.Exp(-14 * dt));
                cityHeadLag = Mathf.Lerp(cityHeadLag, target, 1 - Mathf.Exp(-9 * dt));
                cityLandingLag = Mathf.Lerp(cityLandingLag, landing, 1 - Mathf.Exp(-20 * dt));
            }

            // Small differences add a recoverable shoulder/head response after the
            // primary carve and touchdown. Existing trick and stance curves stay intact.
            float shoulder = Mathf.Clamp(target - cityCarveLag, -.7f, .7f);
            float glance = Mathf.Clamp(target - cityHeadLag, -.8f, .8f);
            float absorption = Mathf.Clamp(landing - cityLandingLag, -.35f, .35f);
            if (bones.TryGetValue("Spine", out var spine))
                spine.localRotation *= Quaternion.Euler(absorption * 2.5f, shoulder * 3f, -shoulder * 1.5f);
            if (bones.TryGetValue("Head", out var head))
                head.localRotation *= Quaternion.Euler(-absorption * 1.5f, -glance * 4f, 0);
            foreach (var pair in bones)
            {
                if (!pair.Key.StartsWith("UpperArm")) continue;
                float side = pair.Key.EndsWith("L") ? -1 : 1;
                pair.Value.localRotation *= Quaternion.Euler(
                    absorption * 6f + side * shoulder * 3f, 0, -shoulder * 2f);
            }
        }
    }
}
