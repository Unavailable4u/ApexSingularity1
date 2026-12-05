using System.Collections.Generic;
using UnityEngine;

namespace ApexSingularity.Core
{
    /// <summary>
    /// Makes the rain visibly LAND (patch 28). The owner's brief: it rains, but it does not look like the rain falls on Raaid, on the thief
    /// or on the dry road, only the puddles show it.
    ///
    /// Why it was missing: a splash used to happen only when a falling particle hit one collision plane, a small share of the time, and a
    /// body is not a plane, so nothing ever landed on a person. This script does not wait for a collision. It puts splashes where rain
    /// would land and emits them straight into five particle systems that AlleyRain builds (specks, crowns, rings, jets, mist):
    ///   1. The road. Splashes land on the road around and ahead of the camera, dense close to the lens and thinner far away, so that
    ///      the same amount of splash is seen on screen at any distance. Lamp light makes them brighter, as real rain is.
    ///   2. The people. Each person is a few boxes (head, torso, arms, legs) measured from his bones every frame. Rain only lands on the
    ///      faces that look up, so the splashes sit on the head, the shoulders, the chest, the thighs and the hands, whichever way he lies.
    ///      The thief lying on his back gets rain on his face and chest, and Raaid gets it on his hair and shoulders.
    ///   3. Wet skin. Their materials get a higher smoothness so the lamps shine on them like on wet skin.
    /// The falling streaks that cross a body are hidden by the body itself (they are depth-tested), so they end at his skin and the splash
    /// appears there.
    ///
    /// Everything is a particle, so it is cheap: about 600 splashes a second on the road and about 50 a second on each person.
    /// To make it lighter, lower roadSplashesPerSecond and bodySplashesPerSquareMetre. To make it stronger, raise them.
    ///
    /// Patch 29: it was too much. Two new dials sit on top of those numbers, so they work even in a scene saved before they existed (the old
    /// numbers stay in the scene file, and a changed default would not reach them): splashAmount (how many) and splashSize (how big each one is).
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(1200)]
    public class RainSplasher : MonoBehaviour
    {
        [Header("The parts of a splash (AlleyRain makes and fills these)")]
        public ParticleSystem specks;
        public ParticleSystem crowns;
        public ParticleSystem rings;
        public ParticleSystem jets;
        public ParticleSystem mist;

        [Header("How much splash (patch 29)")]
        [Tooltip("Multiplies the number of splashes, on the road and on the people. 1 = the amount of patch 28, 0.6 = a bit less, 0 = none.")]
        [Range(0f, 1.5f)] public float splashAmount = 0.6f;
        [Tooltip("Multiplies how big every splash is (the crown, ring, jet, mist and how high the droplets jump). 1 = patch 28, lower = smaller.")]
        [Range(0.3f, 1.5f)] public float splashSize = 0.85f;

        [Header("The road")]
        [Tooltip("The camera. Empty = the camera tagged MainCamera.")]
        public Transform viewer;
        [Tooltip("Splashes a second on the road, in total. Most of them are near the camera.")]
        public float roadSplashesPerSecond = 600f;
        [Tooltip("Nearest and farthest distance from the camera at which the road splashes (metres).")]
        public float nearestRoadSplash = 0.6f;
        public float farthestRoadSplash = 13f;
        [Tooltip("Splashes are put this many degrees either side of where the camera looks, so none are wasted behind it.")]
        public float viewHalfAngle = 62f;
        [Tooltip("Where the alley is, so no splash lands in a wall. The road is between the kerbs, the kerbs are a little higher.")]
        public float alleyHalfWidth = 2.95f;
        public float alleyHalfLength = 11.9f;
        public float roadHalfWidth = 2.45f;
        public float kerbHeight = 0.1f;
        [Tooltip("How far above the road a splash starts (metres).")]
        public float splashLift = 0.02f;

        [Header("People (Raaid, the thief, the woman)")]
        [Tooltip("Empty = every humanoid in the scene is found when it starts.")]
        public Animator[] people;
        [Tooltip("Splashes a second for every square metre of him that faces the sky.")]
        public float bodySplashesPerSquareMetre = 75f;
        [Tooltip("Make the skin wet: its materials get at least this smoothness (0 to 1). 0 = leave them alone.")]
        [Range(0f, 1f)] public float skinSmoothness = 0.65f;

        [Header("Light")]
        [Tooltip("How bright a splash is in the dark (0 to 1). Near a lamp it goes up to 1.")]
        [Range(0f, 1f)] public float darkBrightness = 0.45f;

        // ---------------------------------------------------------------- people as boxes

        private struct Box
        {
            public Vector3 center, axisX, axisY, axisZ;   // the box's three directions
            public float halfX, halfY, halfZ;             // half its size along each
            public float area;                            // the area that faces the sky (m2): the rain it catches
            public Vector3 topNormal;                     // the face that looks most upward
            public Vector3 topU, topV;                    // the two directions across that face
            public float topHalfU, topHalfV, topHalfN;    // its half sizes: across, across, and out of the centre
        }

        private class Person
        {
            public Animator animator;
            public Transform hips, neck, head, leftUpperArm, rightUpperArm, leftLowerArm, rightLowerArm, leftHand, rightHand;
            public Transform leftUpperLeg, rightUpperLeg, leftLowerLeg, rightLowerLeg, leftFoot, rightFoot;
            public float scale = 1f;
            public readonly Box[] boxes = new Box[11];
            public int boxCount;
            public float totalArea;
        }

        private readonly List<Person> crowd = new List<Person>();
        private readonly List<Light> lamps = new List<Light>();
        private Vector3 lastFlatForward = Vector3.forward;
        private float roadCarry;                    // splashes owed from earlier frames (rate times a small frame is below 1)
        private readonly List<float> bodyCarry = new List<float>();

        // ---------------------------------------------------------------- unity

        private void Start()
        {
            // The part systems work in world space, so they must sit at the world origin, not move with a parent.
            PutAtOrigin(specks);
            PutAtOrigin(crowns);
            PutAtOrigin(rings);
            PutAtOrigin(jets);
            PutAtOrigin(mist);
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            if (people == null || people.Length == 0) people = FindPeople();
            for (int i = 0; i < people.Length; i++)
            {
                Person person = MakePerson(people[i]);
                if (person == null) continue;
                crowd.Add(person);
                bodyCarry.Add(0f);
                if (skinSmoothness > 0f) MakeSkinWet(person.animator, skinSmoothness);
            }

            Light[] all = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].type != LightType.Directional) lamps.Add(all[i]);
            }
        }

        private static void PutAtOrigin(ParticleSystem system)
        {
            if (system == null) return;
            Transform t = system.transform;
            t.position = Vector3.zero;
            t.rotation = Quaternion.identity;
            t.localScale = Vector3.one;
            if (!system.isPlaying) system.Play();
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (dt < 0.0001f) return;   // a hit-stop freezes the rain too

            if (viewer == null)
            {
                Camera main = Camera.main;
                if (main != null) viewer = main.transform;
            }

            if (viewer != null) SplashRoad(dt);
            for (int i = 0; i < crowd.Count; i++) SplashPerson(i, dt);
        }

        // ---------------------------------------------------------------- the road

        private void SplashRoad(float dt)
        {
            Vector3 flat = viewer.forward;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.04f) lastFlatForward = flat.normalized;   // looking straight down: keep the last direction

            roadCarry += roadSplashesPerSecond * splashAmount * dt;
            int count = (int)roadCarry;
            roadCarry -= count;
            count = Mathf.Min(count, 120);

            Vector3 origin = new Vector3(viewer.position.x, 0f, viewer.position.z);
            float logRange = Mathf.Log(farthestRoadSplash / nearestRoadSplash);
            for (int i = 0; i < count; i++)
            {
                // Close to the camera far more often than far from it (equal numbers for every doubling of the distance).
                float distance = nearestRoadSplash * Mathf.Exp(logRange * Random.value);
                float angle = Random.Range(-viewHalfAngle, viewHalfAngle);
                Vector3 point = origin + Quaternion.AngleAxis(angle, Vector3.up) * lastFlatForward * distance;
                if (Mathf.Abs(point.x) > alleyHalfWidth || Mathf.Abs(point.z) > alleyHalfLength) continue;   // that is a wall

                point.y = (Mathf.Abs(point.x) > roadHalfWidth ? kerbHeight : 0f) + splashLift;
                float fade = 1f - 0.5f * Mathf.InverseLerp(4f, farthestRoadSplash, distance);   // far splashes are fainter
                Splash(point, 1f, false, Brightness(point) * fade);
            }
        }

        // ---------------------------------------------------------------- the people

        private void SplashPerson(int index, float dt)
        {
            Person person = crowd[index];
            if (person.animator == null || !person.animator.gameObject.activeInHierarchy) return;

            BuildBoxes(person);
            if (person.totalArea <= 0.0001f) return;

            bodyCarry[index] += person.totalArea * bodySplashesPerSquareMetre * splashAmount * dt;
            int count = (int)bodyCarry[index];
            bodyCarry[index] -= count;
            count = Mathf.Min(count, 40);

            for (int i = 0; i < count; i++)
            {
                // Pick a box in proportion to the rain it catches, then a random place on its top face.
                float pick = Random.value * person.totalArea;
                int chosen = 0;
                for (int b = 0; b < person.boxCount; b++)
                {
                    pick -= person.boxes[b].area;
                    chosen = b;
                    if (pick <= 0f) break;
                }
                Box box = person.boxes[chosen];
                Vector3 point = box.center + box.topNormal * box.topHalfN
                                + box.topU * (Random.Range(-1f, 1f) * box.topHalfU)
                                + box.topV * (Random.Range(-1f, 1f) * box.topHalfV)
                                + Vector3.up * 0.004f;
                Splash(point, 0.45f * person.scale, true, Brightness(point));
            }
        }

        private Person MakePerson(Animator animator)
        {
            if (animator == null) return null;
            Person p = new Person();
            p.animator = animator;
            p.hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            p.neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            p.head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (p.hips == null || p.head == null) return null;
            if (p.neck == null) p.neck = p.head;
            p.leftUpperArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            p.rightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            p.leftLowerArm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            p.rightLowerArm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            p.leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            p.rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            p.leftUpperLeg = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            p.rightUpperLeg = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            p.leftLowerLeg = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            p.rightLowerLeg = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
            p.leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            p.rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            p.scale = Mathf.Max(0.1f, animator.transform.lossyScale.y);
            return p;
        }

        private static Animator[] FindPeople()
        {
            Animator[] all = Object.FindObjectsByType<Animator>(FindObjectsSortMode.None);
            List<Animator> found = new List<Animator>();
            for (int i = 0; i < all.Length; i++)
            {
                Animator a = all[i];
                if (a != null && a.avatar != null && a.avatar.isHuman && a.GetBoneTransform(HumanBodyBones.Hips) != null) found.Add(a);
            }
            return found.ToArray();
        }

        // Measures the boxes from the bones as they are NOW (the thief lies, Raaid sits, so they change every frame).
        private void BuildBoxes(Person p)
        {
            p.boxCount = 0;
            p.totalArea = 0f;
            float s = p.scale;

            Vector3 hips = p.hips.position;
            Vector3 neck = p.neck.position;
            Vector3 spine = neck - hips;
            float spineLength = spine.magnitude;
            if (spineLength < 0.05f) return;
            Vector3 bodyUp = spine / spineLength;

            Vector3 right = Vector3.right;
            if (p.leftUpperArm != null && p.rightUpperArm != null)
            {
                Vector3 across = p.rightUpperArm.position - p.leftUpperArm.position;
                if (across.sqrMagnitude > 0.0004f) right = across.normalized;
            }

            // The trunk, from the hips to the neck.
            AddBox(p, hips + bodyUp * (spineLength * 0.5f), bodyUp, right, 0.19f * s, spineLength * 0.5f + 0.03f * s, 0.12f * s);

            // The head sits above the head bone. (Raaid's head is shrunk to nothing in the first-person shot: no rain on a head that is not there.)
            if (p.head.lossyScale.y > 0.01f)
            {
                Vector3 headUp = p.head.position - p.neck.position;
                headUp = headUp.sqrMagnitude > 0.0001f ? headUp.normalized : bodyUp;
                AddBox(p, p.head.position + headUp * (0.1f * s), headUp, right, 0.085f * s, 0.115f * s, 0.1f * s);
            }

            AddLimb(p, p.leftUpperArm, p.leftLowerArm, 0f, 0.05f * s, right);
            AddLimb(p, p.rightUpperArm, p.rightLowerArm, 0f, 0.05f * s, right);
            AddLimb(p, p.leftLowerArm, p.leftHand, 0.09f * s, 0.04f * s, right);    // the forearm and the hand
            AddLimb(p, p.rightLowerArm, p.rightHand, 0.09f * s, 0.04f * s, right);
            AddLimb(p, p.leftUpperLeg, p.leftLowerLeg, 0f, 0.085f * s, right);
            AddLimb(p, p.rightUpperLeg, p.rightLowerLeg, 0f, 0.085f * s, right);
            AddLimb(p, p.leftLowerLeg, p.leftFoot, 0.06f * s, 0.06f * s, right);
            AddLimb(p, p.rightLowerLeg, p.rightFoot, 0.06f * s, 0.06f * s, right);
        }

        private void AddLimb(Person p, Transform from, Transform to, float extend, float radius, Vector3 right)
        {
            if (from == null || to == null || p.boxCount >= p.boxes.Length) return;
            Vector3 d = to.position - from.position;
            float length = d.magnitude;
            if (length < 0.02f) return;
            Vector3 axis = d / length;
            float total = length + extend;
            AddBox(p, from.position + axis * (total * 0.5f), axis, right, radius, total * 0.5f, radius);
        }

        // One oriented box (X across, Y along "axisY", Z the other way across). Finds the face that looks most upward, and how much rain it catches.
        private void AddBox(Person p, Vector3 center, Vector3 axisY, Vector3 reference, float halfX, float halfY, float halfZ)
        {
            if (p.boxCount >= p.boxes.Length) return;
            Vector3 axisX = Vector3.ProjectOnPlane(reference, axisY);
            if (axisX.sqrMagnitude < 0.0001f) axisX = Vector3.ProjectOnPlane(Vector3.forward, axisY);
            if (axisX.sqrMagnitude < 0.0001f) axisX = Vector3.ProjectOnPlane(Vector3.right, axisY);
            axisX.Normalize();
            Vector3 axisZ = Vector3.Cross(axisX, axisY).normalized;

            Box box = new Box();
            box.center = center;
            box.axisX = axisX;
            box.axisY = axisY;
            box.axisZ = axisZ;
            box.halfX = halfX;
            box.halfY = halfY;
            box.halfZ = halfZ;

            // The six faces: the area of each times how much it looks up = the rain it catches. Keep the best one.
            float best = 0f;
            Vector3[] axes = { axisX, axisY, axisZ };
            float[] halves = { halfX, halfY, halfZ };
            for (int a = 0; a < 3; a++)
            {
                float up = Vector3.Dot(axes[a], Vector3.up);
                float sign = up >= 0f ? 1f : -1f;
                float looksUp = Mathf.Abs(up);
                int u = (a + 1) % 3, v = (a + 2) % 3;
                float area = 4f * halves[u] * halves[v];
                float caught = area * looksUp;
                if (caught > best)
                {
                    best = caught;
                    box.topNormal = axes[a] * sign;
                    box.topU = axes[u];
                    box.topV = axes[v];
                    box.topHalfU = halves[u];
                    box.topHalfV = halves[v];
                    box.topHalfN = halves[a];
                }
            }
            box.area = best;
            if (best < 0.0005f) return;

            p.boxes[p.boxCount++] = box;
            p.totalArea += best;
        }

        private static void MakeSkinWet(Animator animator, float smoothness)
        {
            Renderer[] renderers = animator.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer renderer = renderers[r];
                if (renderer == null || renderer is ParticleSystemRenderer) continue;
                Material[] materials = renderer.materials;   // this person's own copies, so nothing else turns wet
                for (int m = 0; m < materials.Length; m++)
                {
                    Material material = materials[m];
                    if (material == null) continue;
                    if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", Mathf.Max(material.GetFloat("_Smoothness"), smoothness));
                    else if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", Mathf.Max(material.GetFloat("_Glossiness"), smoothness));
                }
            }
        }

        // ---------------------------------------------------------------- one splash

        // "size" is 1 on the road and about 0.45 on a body. "brightness" is 0 to 1.
        private void Splash(Vector3 point, float size, bool onBody, float brightness)
        {
            size *= splashSize;
            // Droplets thrown up and out, and down again at once. They are put out so that they land back at the height they started.
            if (specks != null)
            {
                int count = onBody ? Random.Range(2, 5) : Random.Range(5, 9);
                for (int i = 0; i < count; i++)
                {
                    float up = Random.Range(0.9f, 2.4f) * Mathf.Sqrt(size);
                    float side = Random.Range(0.2f, 1.0f) * Mathf.Sqrt(size);
                    float around = Random.Range(0f, 6.2831853f);
                    ParticleSystem.EmitParams e = new ParticleSystem.EmitParams();
                    e.position = point + new Vector3(Random.Range(-0.03f, 0.03f), 0f, Random.Range(-0.03f, 0.03f)) * size;
                    e.velocity = new Vector3(Mathf.Cos(around) * side, up, Mathf.Sin(around) * side);
                    e.startLifetime = 2f * up / (9.81f * SpeckGravity) + 0.02f;
                    e.startSize = Random.Range(0.016f, 0.034f) * Mathf.Sqrt(size);
                    e.startColor = Tint(0.9f, 0.95f, 1f, 0.95f * brightness);
                    specks.Emit(e, 1);
                }
            }

            // The crown: a bowl of water with a jagged rim, standing on the point of impact.
            if (crowns != null && Random.value < (onBody ? 0.35f : 0.55f))
            {
                ParticleSystem.EmitParams e = new ParticleSystem.EmitParams();
                e.position = point;
                e.velocity = Vector3.zero;
                e.startLifetime = Random.Range(0.26f, 0.34f);
                float width = Random.Range(0.16f, 0.28f) * size;
                e.startSize3D = new Vector3(width, width, 1f);
                e.startColor = Tint(0.84f, 0.93f, 1f, 0.9f * brightness);
                crowns.Emit(e, 1);
            }

            // The thin ring that opens on the wet ground (not on skin: it would lie flat on a round arm).
            if (rings != null && !onBody && Random.value < 0.5f)
            {
                ParticleSystem.EmitParams e = new ParticleSystem.EmitParams();
                e.position = point;
                e.velocity = Vector3.zero;
                e.startLifetime = Random.Range(0.45f, 0.6f);
                e.startSize = Random.Range(0.14f, 0.26f) * size;
                e.startColor = Tint(0.82f, 0.92f, 1f, 0.6f * brightness);
                rings.Emit(e, 1);
            }

            // The rebound jet: a thin column with a round head (the pin shapes in the third still).
            if (jets != null && Random.value < (onBody ? 0.1f : 0.2f))
            {
                ParticleSystem.EmitParams e = new ParticleSystem.EmitParams();
                e.position = point;
                e.velocity = Vector3.zero;
                e.startLifetime = Random.Range(0.34f, 0.46f);
                e.startSize3D = new Vector3(Random.Range(0.05f, 0.08f) * size, Random.Range(0.2f, 0.32f) * size, 1f);
                e.startColor = Tint(0.84f, 0.93f, 1f, 0.85f * brightness);
                jets.Emit(e, 1);
            }

            // A faint puff of spray.
            if (mist != null && Random.value < (onBody ? 0.1f : 0.2f))
            {
                ParticleSystem.EmitParams e = new ParticleSystem.EmitParams();
                e.position = point + Vector3.up * 0.04f * size;
                e.velocity = Vector3.zero;
                e.startLifetime = Random.Range(0.4f, 0.55f);
                e.startSize = Random.Range(0.18f, 0.3f) * size;
                e.startColor = Tint(0.8f, 0.88f, 1f, 0.2f * brightness);
                mist.Emit(e, 1);
            }
        }

        // The specks fall with gravityModifier on their system; AlleyRain sets it to this.
        public const float SpeckGravity = 2.2f;

        private static Color32 Tint(float r, float g, float b, float a)
        {
            return new Color32((byte)Mathf.RoundToInt(Mathf.Clamp01(r) * 255f), (byte)Mathf.RoundToInt(Mathf.Clamp01(g) * 255f),
                               (byte)Mathf.RoundToInt(Mathf.Clamp01(b) * 255f), (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
        }

        // Dark away from the lamps, bright in their light.
        private float Brightness(Vector3 point)
        {
            float brightness = darkBrightness;
            for (int i = 0; i < lamps.Count; i++)
            {
                Light lamp = lamps[i];
                if (lamp == null || !lamp.enabled || !lamp.gameObject.activeInHierarchy || lamp.range < 0.1f) continue;
                float d = Vector3.Distance(lamp.transform.position, point);
                if (d >= lamp.range) continue;
                float near = 1f - d / lamp.range;
                brightness += near * near * Mathf.Clamp01(lamp.intensity / 6f) * (1f - darkBrightness) * 1.4f;
            }
            return Mathf.Min(1f, brightness);
        }
    }
}
