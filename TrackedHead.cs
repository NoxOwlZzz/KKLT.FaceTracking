using System;
using System.Collections.Generic;
using UnityEngine;

namespace KKLT.FaceTracking
{
    internal sealed class TrackedHead
    {
        private static readonly int Fade = Shader.PropertyToID("_HairFrontAngularFade");
        private static readonly int Forward = Shader.PropertyToID("_KKLTHeadForward");
        private readonly List<HeadFrame> hair = new List<HeadFrame>();
        private readonly List<Renderer> parts = new List<Renderer>();
        private HeadFrame face;

        private static bool UsesFade(Renderer target)
        {
            foreach (Material mat in target.sharedMaterials)
            {
                if (mat && mat.shader && mat.shader.name == "KKLT/HairFront" &&
                    mat.HasProperty(Forward) && mat.HasProperty(Fade) && mat.GetFloat(Fade) >= 0.5f)
                    return true;
            }
            return false;
        }

        private static bool BelongsTo(HeadFrame frame, Transform owner, Renderer[] front, GameObject[] accessories)
        {
            if (!ReferenceEquals(frame.Accessory, null))
                return frame.Accessory && accessories != null && Array.IndexOf(accessories, frame.Accessory) >= 0;
            Renderer target = frame.Target;
            return target && owner && front != null && Array.IndexOf(front, target) >= 0 &&
                   target.transform.IsChildOf(owner);
        }

        private void Track(Renderer target, Transform root, GameObject accessory)
        {
            foreach (HeadFrame frame in hair)
                if (frame.Target == target) return;
            if (!UsesFade(target)) return;
            HeadFrame next = HeadFrame.Create(target, root, true, accessory);
            if (next != null) hair.Add(next);
        }

        internal void Refresh(Renderer skin, Transform root, Transform owner, Renderer[] front, GameObject[] accessories)
        {
            if (face != null && (!face.Matches(skin, root) || !HeadFrame.Supports(skin)))
            {
                face.Release();
                face = null;
            }
            if (face == null) face = HeadFrame.Bind(skin, root);

            for (int i = hair.Count - 1; i >= 0; --i)
            {
                HeadFrame frame = hair[i];
                if (frame.Matches(frame.Target, root) && BelongsTo(frame, owner, front, accessories) &&
                    UsesFade(frame.Target)) continue;
                frame.Release();
                hair.RemoveAt(i);
            }

            if (!root) return;
            if (owner && front != null)
                foreach (Renderer target in front)
                    if (target && target.transform.IsChildOf(owner)) Track(target, root, null);
            if (accessories == null) return;
            foreach (GameObject slot in accessories)
            {
                if (!slot) continue;
                slot.GetComponentsInChildren<Renderer>(true, parts);
                foreach (Renderer target in parts)
                    if (target) Track(target, root, slot);
                parts.Clear();
            }
        }

        internal void Apply(Renderer skin, Transform root, Transform owner, Renderer[] front, GameObject[] accessories)
        {
            if (face != null)
            {
                if (face.Matches(skin, root)) face.Apply();
                else face.Release();
            }
            foreach (HeadFrame frame in hair)
            {
                if (frame.Root == root && BelongsTo(frame, owner, front, accessories)) frame.Apply();
                else frame.Release();
            }
        }

        internal void Release()
        {
            if (face != null) face.Release();
            foreach (HeadFrame frame in hair) frame.Release();
        }
    }
}
