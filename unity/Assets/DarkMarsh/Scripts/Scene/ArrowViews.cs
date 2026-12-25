using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DarkMarsh
{
    /// <summary>Shows every loose arrow, with a faint streak behind the ones in the air.</summary>
    public sealed class ArrowViews
    {
        sealed class View { public Transform Root; public TrailRenderer Streak; }

        readonly Dictionary<Arrow, View> shown = new Dictionary<Arrow, View>();
        readonly Stack<View> spare = new Stack<View>();
        readonly List<Arrow> gone = new List<Arrow>();
        readonly ArrowModel model = new ArrowModel();
        readonly Material streak = Materials.SeeThrough("Arrow streak", Texture2D.whiteTexture, new Color(0.75f, 0.7f, 0.58f, 0.3f), 25, true);
        readonly Transform parent;
        RigView sharedArrow;

        public ArrowViews(Transform parent) => this.parent = parent;

        View Make()
        {
            var rigView = new RigView(model, parent, sharedArrow);
            sharedArrow ??= rigView;
            var view = new View { Root = rigView.Root };
            var tail = new GameObject("Streak");
            tail.transform.SetParent(view.Root, false);
            view.Streak = tail.AddComponent<TrailRenderer>();
            view.Streak.sharedMaterial = streak;
            view.Streak.time = 0.16f;
            view.Streak.minVertexDistance = 0.2f;
            view.Streak.widthCurve = AnimationCurve.Linear(0f, 0.03f, 1f, 0f);
            view.Streak.shadowCastingMode = ShadowCastingMode.Off;
            return view;
        }

        public void Tick(List<Arrow> arrows)
        {
            foreach (KeyValuePair<Arrow, View> pair in shown)
            {
                if (arrows.Contains(pair.Key)) continue;
                pair.Value.Root.gameObject.SetActive(false);
                spare.Push(pair.Value);
                gone.Add(pair.Key);
            }
            foreach (Arrow arrow in gone) shown.Remove(arrow);
            gone.Clear();
            foreach (Arrow arrow in arrows)
            {
                bool fresh = !shown.TryGetValue(arrow, out View view);
                if (fresh)
                {
                    shown[arrow] = view = spare.Count > 0 ? spare.Pop() : Make();
                    view.Root.gameObject.SetActive(true);
                }
                // A stuck arrow has sunk in a little.
                view.Root.SetPositionAndRotation(arrow.Tip - arrow.Direction * (ArrowModel.Length - (arrow.Flying ? 0f : 0.14f)), Quaternion.LookRotation(arrow.Direction));
                if (fresh) view.Streak.Clear();
                view.Streak.emitting = arrow.Flying;
            }
        }
    }
}
