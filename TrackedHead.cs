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

        private static bool BelongsTo(Renderer target, Transform owner, Renderer[] front)
        {
            return target && owner && front != null && Array.IndexOf(front, target) >= 0 &&
                   target.transform.IsChildOf(owner);
        }

        internal void Refresh(Renderer skin, Transform root, Transform owner, Renderer[] front)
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
                if (frame.Matches(frame.Target, root) && BelongsTo(frame.Target, owner, front) &&
                    UsesFade(frame.Target)) continue;
                frame.Release();
                hair.RemoveAt(i);
            }

            if (!root || !owner || front == null) return;
            foreach (Renderer target in front)
            {
                if (!target || !target.transform.IsChildOf(owner)) continue;
                bool tracked = false;
                foreach (HeadFrame frame in hair)
                    if (frame.Target == target) { tracked = true; break; }
                if (tracked || !UsesFade(target)) continue;
                HeadFrame next = HeadFrame.Create(target, root, true);
                if (next != null) hair.Add(next);
            }
        }

        internal void Apply(Renderer skin, Transform root, Transform owner, Renderer[] front)
        {
            if (face != null)
            {
                if (face.Matches(skin, root)) face.Apply();
                else face.Release();
            }
            foreach (HeadFrame frame in hair)
            {
                if (frame.Root == root && BelongsTo(frame.Target, owner, front)) frame.Apply();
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
