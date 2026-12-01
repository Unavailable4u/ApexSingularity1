using UnityEngine;

namespace ApexSingularity.EditorTools
{
    /// <summary>
    /// Gives a Humanoid skeleton a simple visible body made of capsules, spheres and boxes.
    /// Why: if Char_Mannequin.fbx was downloaded from Mixamo without the mesh (skeleton only),
    /// the characters exist and animate but nothing is drawn, so the alley looks empty.
    /// Every block is a child of the bone it follows, so the shapes move with the animations.
    /// The builder only uses this when the model has no mesh at all. Once a real mesh is in the
    /// file, this code is skipped by itself.
    /// </summary>
    public static class MannequinBlockBody
    {
        /// <summary>Builds the blocks under the bones of "body". Returns false if the skeleton cannot be read.</summary>
        public static bool Add(GameObject body, Animator animator)
        {
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
            {
                Debug.LogWarning("[MannequinBlockBody] The mannequin has no Humanoid Avatar, so no blocks can be placed. Run Apex Singularity > Setup Mixamo Files.");
                return false;
            }

            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            Transform neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            if (hips == null || head == null)
            {
                Debug.LogWarning("[MannequinBlockBody] Could not find the Hips and Head bones.");
                return false;
            }
            if (neck == null) neck = head;

            // "unit" is the distance from hips to head, about 0.6 m on a person. All sizes are fractions
            // of it, so the blocks fit the skeleton whatever scale the file came in at.
            float unit = Vector3.Distance(hips.position, head.position);
            if (unit < 0.0001f) return false;

            Vector3 forward = body.transform.forward;
            Vector3 up = (head.position - neck.position);
            up = up.sqrMagnitude < 0.000001f ? Vector3.up : up.normalized;

            // Pelvis and torso.
            Block(PrimitiveType.Sphere, "Block_Pelvis", hips, hips.position, Quaternion.identity, new Vector3(0.52f, 0.40f, 0.36f) * unit);
            Limb("Block_Torso", hips, hips.position, neck.position, 0.60f * unit, 0.36f * unit);

            // Neck and head, with a small nose so you can see which way he faces.
            if (neck != head)
            {
                Limb("Block_Neck", neck, neck.position, head.position, 0.20f * unit, 0.20f * unit);
            }
            float headSize = 0.38f * unit;
            Vector3 headCentre = head.position + up * (headSize * 0.45f);
            Block(PrimitiveType.Sphere, "Block_Head", head, headCentre, Quaternion.identity, Vector3.one * headSize);
            Block(PrimitiveType.Cube, "Block_Nose", head, headCentre + forward * (headSize * 0.5f), Quaternion.LookRotation(forward, Vector3.up), new Vector3(0.07f, 0.07f, 0.10f) * unit);

            // Arms and legs, left side then right side.
            Side("Left", body, animator, unit,
                HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
                HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes);
            Side("Right", body, animator, unit,
                HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
                HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes);

            return true;
        }

        private static void Side(string side, GameObject body, Animator animator, float unit,
            HumanBodyBones shoulderId, HumanBodyBones upperArmId, HumanBodyBones lowerArmId, HumanBodyBones handId,
            HumanBodyBones upperLegId, HumanBodyBones lowerLegId, HumanBodyBones footId, HumanBodyBones toesId)
        {
            Transform shoulder = animator.GetBoneTransform(shoulderId);
            Transform upperArm = animator.GetBoneTransform(upperArmId);
            Transform lowerArm = animator.GetBoneTransform(lowerArmId);
            Transform hand = animator.GetBoneTransform(handId);
            Transform upperLeg = animator.GetBoneTransform(upperLegId);
            Transform lowerLeg = animator.GetBoneTransform(lowerLegId);
            Transform foot = animator.GetBoneTransform(footId);
            Transform toes = animator.GetBoneTransform(toesId);

            // Arm: collarbone, upper arm, forearm, hand.
            if (shoulder != null && upperArm != null)
            {
                Limb("Block_" + side + "Collar", shoulder, shoulder.position, upperArm.position, 0.17f * unit, 0.17f * unit);
            }
            if (upperArm != null && lowerArm != null)
            {
                Limb("Block_" + side + "UpperArm", upperArm, upperArm.position, lowerArm.position, 0.17f * unit, 0.17f * unit);
            }
            if (lowerArm != null && hand != null)
            {
                Limb("Block_" + side + "ForeArm", lowerArm, lowerArm.position, hand.position, 0.14f * unit, 0.14f * unit);
                // The hand continues in the same direction as the forearm.
                Vector3 along = (hand.position - lowerArm.position).normalized;
                Limb("Block_" + side + "Hand", hand, hand.position, hand.position + along * (0.30f * unit), 0.13f * unit, 0.13f * unit);
            }

            // Leg: thigh, shin, foot.
            if (upperLeg != null && lowerLeg != null)
            {
                Limb("Block_" + side + "Thigh", upperLeg, upperLeg.position, lowerLeg.position, 0.27f * unit, 0.27f * unit);
            }
            if (lowerLeg != null && foot != null)
            {
                Limb("Block_" + side + "Shin", lowerLeg, lowerLeg.position, foot.position, 0.20f * unit, 0.20f * unit);
            }
            if (foot != null)
            {
                // The foot is a flat box pointing the way the toes point (kept level with the ground).
                Vector3 toward = toes != null ? toes.position - foot.position : body.transform.forward * (0.25f * unit);
                toward.y = 0f;
                if (toward.sqrMagnitude < 0.000001f) toward = body.transform.forward;
                float toeLength = toward.magnitude;
                toward = toward.normalized;
                float boxLength = toeLength + 0.20f * unit;
                Vector3 centre = foot.position + toward * (toeLength * 0.5f + 0.04f * unit) - Vector3.up * (0.05f * unit);
                Block(PrimitiveType.Cube, "Block_" + side + "Foot", foot, centre, Quaternion.LookRotation(toward, Vector3.up), new Vector3(0.20f * unit, 0.16f * unit, boxLength));
            }
        }

        // A capsule stretched between two points (rounded ends, so joints meet smoothly).
        private static void Limb(string name, Transform bone, Vector3 from, Vector3 to, float width, float depth)
        {
            Vector3 axis = to - from;
            float length = axis.magnitude;
            if (length < 0.0001f) return;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, axis / length);
            // A Unity capsule is 2 units tall, so a Y scale of length / 2 makes it exactly "length" long.
            Block(PrimitiveType.Capsule, name, bone, (from + to) * 0.5f, rotation, new Vector3(width, length * 0.5f, depth));
        }

        // One shape, placed in the world, then made a child of the bone so it follows the animation.
        // "worldSize" is the size the shape should have in the scene.
        private static void Block(PrimitiveType type, string name, Transform bone, Vector3 worldPosition, Quaternion worldRotation, Vector3 worldSize)
        {
            GameObject block = GameObject.CreatePrimitive(type);
            block.name = name;
            // No colliders: the characters have their own, and loose ones would shove the player around.
            UnityEngine.Object.DestroyImmediate(block.GetComponent<Collider>());

            block.transform.SetParent(bone, true);
            block.transform.position = worldPosition;
            block.transform.rotation = worldRotation;

            // The bone may be scaled (some files come in at 0.01 or 100), so divide that out.
            Vector3 parentScale = bone.lossyScale;
            block.transform.localScale = new Vector3(
                worldSize.x / SafeScale(parentScale.x),
                worldSize.y / SafeScale(parentScale.y),
                worldSize.z / SafeScale(parentScale.z));
        }

        private static float SafeScale(float value)
        {
            return Mathf.Abs(value) < 0.00001f ? 1f : value;
        }
    }
}
