using UnityEngine;

namespace KKLT.FaceTracking
{
    internal sealed class HeadFrame
    {
        private static readonly int Forward = Shader.PropertyToID("_KKLTHeadForward");
        private static readonly int Left = Shader.PropertyToID("_KKLTHeadLeft");
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        internal readonly Renderer Target;
        internal readonly Transform Root;
        internal readonly Transform Bone;
        internal readonly GameObject Accessory;
        private readonly bool hair;
        private Vector4 savedForward;
        private Vector4 previousForward;
        private Vector4 previousLeft;
        private bool written;

        private HeadFrame(Renderer target, Transform root, Transform bone, bool hair, GameObject accessory)
        {
            Target = target;
            Root = root;
            Bone = bone;
            Accessory = accessory;
            this.hair = hair;
        }

        internal static bool Supports(Renderer face)
        {
            if (!face) return false;
            foreach (Material mat in face.sharedMaterials)
            {
                if (!mat || !mat.shader) continue;
                string name = mat.shader.name;
                if ((name == "KKLT/Skin" || name == "KKLT/SkinTess") &&
                    mat.HasProperty(Forward) && mat.HasProperty(Left)) return true;
            }
            return false;
        }

        private static void FindBone(Transform node, ref Transform found, ref bool ambiguous)
        {
            if (ambiguous) return;
            if (node.name == "cf_J_FaceBase")
            {
                if (found) ambiguous = true;
                found = node;
                return;
            }
            for (int i = 0; i < node.childCount; ++i)
                FindBone(node.GetChild(i), ref found, ref ambiguous);
        }

        internal static HeadFrame Bind(Renderer face, Transform root)
        {
            return Supports(face) ? Create(face, root, false, null) : null;
        }

        internal static HeadFrame Create(Renderer target, Transform root, bool hair, GameObject accessory)
        {
            if (!root || !target || !target.transform.IsChildOf(accessory ? accessory.transform : root)) return null;
            Transform bone = root.Find("cf_J_N_FaceRoot/cf_J_FaceRoot/cf_J_FaceBase");
            if (!bone)
            {
                bool ambiguous = false;
                FindBone(root, ref bone, ref ambiguous);
                if (ambiguous || !bone) return null;
            }
            return new HeadFrame(target, root, bone, hair, accessory);
        }

        internal bool Matches(Renderer target, Transform root)
        {
            if (!target || !root || !Bone || Target != target || Root != root || !Bone.IsChildOf(root)) return false;
            // A slot can be parented outside the head. A destroyed slot must never become native hair.
            return ReferenceEquals(Accessory, null) ? target.transform.IsChildOf(root)
                : Accessory && target.transform.IsChildOf(Accessory.transform);
        }

        private static Vector4 Axis(Vector3 direction)
        {
            return new Vector4(direction.x, direction.y, direction.z, 1f);
        }

        internal void Apply()
        {
            if (!Matches(Target, Root) || !Bone.gameObject.activeInHierarchy || !Target.enabled ||
                (hair && !Target.gameObject.activeInHierarchy))
            {
                Release();
                return;
            }

            Target.GetPropertyBlock(block);
            Vector4 forward = Axis(Bone.forward);
            Vector4 left = hair ? Vector4.zero : Axis(-Bone.right);
            Vector4 current = block.GetVector(Forward);
            if (written && current.Equals(forward) && (hair || block.GetVector(Left).Equals(left)))
                return;

            if (hair && (!written || !current.Equals(previousForward))) savedForward = current;
            block.SetVector(Forward, forward);
            if (!hair) block.SetVector(Left, left);
            Target.SetPropertyBlock(block);
            previousForward = forward;
            previousLeft = left;
            written = true;
        }

        internal void Release()
        {
            if (!written) return;
            written = false;
            if (!Target) return;

            Target.GetPropertyBlock(block);
            bool ownForward = block.GetVector(Forward).Equals(previousForward);
            bool ownLeft = !hair && block.GetVector(Left).Equals(previousLeft);
            if (ownForward) block.SetVector(Forward, hair ? savedForward : Vector4.zero);
            if (ownLeft) block.SetVector(Left, Vector4.zero);
            if (ownForward || ownLeft) Target.SetPropertyBlock(block);
        }
    }
}
