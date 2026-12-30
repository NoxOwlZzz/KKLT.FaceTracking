using System.Collections.Generic;
using BepInEx;
using UnityEngine;

namespace KKLT.FaceTracking
{
    [BepInPlugin("NightOwlZzz.KKLT.FaceTracking", "KKLT Face Tracking", "0.2.2")]
#if KKS
    [BepInProcess("KoikatsuSunshine.exe")]
#else
    [BepInProcess("Koikatu.exe")]
#endif
    [BepInProcess("CharaStudio.exe")]
    public sealed class FaceTrackingPlugin : BaseUnityPlugin
    {
        private const int FrontSlot = 1;
        private readonly Dictionary<ChaControl, TrackedHead> bound = new Dictionary<ChaControl, TrackedHead>();
        private readonly List<ChaControl> expired = new List<ChaControl>();
        private float nextScan;

        private void OnEnable()
        {
            nextScan = 0;
            Camera.onPreCull += BeforeCamera;
        }

        private void OnDisable()
        {
            Camera.onPreCull -= BeforeCamera;
            ClearFrames();
        }

        private void ClearFrames()
        {
            foreach (TrackedHead head in bound.Values) head.Release();
            bound.Clear();
            expired.Clear();
        }

        private static Transform RootOf(ChaControl cha)
        {
            GameObject root = cha.objHeadBone;
            return root ? root.transform : null;
        }

        private static ChaCustomHairComponent FrontOf(ChaControl cha)
        {
            var parts = cha.cusHairCmp;
            return parts != null && parts.Length > FrontSlot ? parts[FrontSlot] : null;
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 0.2f;
            if (!Manager.Character.IsInstance())
            {
                ClearFrames();
                return;
            }

#if KKS
            var all = Manager.Character.dictEntryChara;
#else
            var all = Manager.Character.Instance.dictEntryChara;
#endif
            if (all == null)
            {
                ClearFrames();
                return;
            }

            expired.Clear();
            foreach (var item in bound)
            {
                ChaControl cha = item.Key;
                if (!cha || !all.ContainsValue(cha))
                {
                    item.Value.Release();
                    expired.Add(cha);
                }
            }
            foreach (ChaControl cha in expired) bound.Remove(cha);
            expired.Clear();

            foreach (ChaControl cha in all.Values)
            {
                if (!cha) continue;
                TrackedHead head;
                if (!bound.TryGetValue(cha, out head))
                {
                    head = new TrackedHead();
                    bound.Add(cha, head);
                }
                var front = FrontOf(cha);
                head.Refresh(cha.rendFace, RootOf(cha), front ? front.transform : null,
                             front ? front.rendHair : null, cha.objAccessory);
            }
        }

        private void BeforeCamera(Camera camera)
        {
            foreach (var item in bound)
            {
                ChaControl cha = item.Key;
                if (!cha) { item.Value.Release(); continue; }
                var front = FrontOf(cha);
                item.Value.Apply(cha.rendFace, RootOf(cha), front ? front.transform : null,
                                 front ? front.rendHair : null, cha.objAccessory);
            }
        }
    }
}
