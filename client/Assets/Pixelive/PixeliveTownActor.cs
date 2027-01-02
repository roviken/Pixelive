using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pixelive
{
    // One queue per town. A snapshot may replace a request, never bake a sprite.
    public sealed class PixeliveTownQueue : IDisposable
    {
        internal readonly PixeliveTailorComposer Composer;
        private readonly LinkedList<PixeliveTownActor> waiting = new LinkedList<PixeliveTownActor>();
        private IEnumerator<int> job;
        private PixeliveTownActor active;

        public PixeliveTownQueue(PixeliveTailorComposer composer) => Composer = composer;
        public int Pending => waiting.Count + (active == null ? 0 : 1);

        internal void Request(PixeliveTownActor actor) => waiting.AddLast(actor);

        internal void Cancel(PixeliveTownActor actor)
        {
            waiting.Remove(actor);
            if (active != actor) return;
            job.Dispose();
            Composer.TrimTints();
            job = null;
            active = null;
        }

        public void Tick(double budgetMs = 2)
        {
            if (Pending == 0) return;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int slice = 0; slice < 24; slice++)
            {
                if (active == null)
                {
                    if (waiting.Count == 0) return;
                    active = waiting.First.Value;
                    waiting.RemoveFirst();
                    job = active.StartBake().GetEnumerator();
                }
                try
                {
                    if (!job.MoveNext())
                    {
                        Cancel(active);
                        return;
                    }
                }
                catch (UnityException ex)
                {
                    active.UseFallback();
                    Debug.LogWarning("Town pose unavailable: " + ex.Message);
                    Cancel(active);
                    return;
                }
                if (clock.Elapsed.TotalMilliseconds >= budgetMs) return;
            }
        }

        public void Dispose()
        {
            if (active != null) Cancel(active);
            waiting.Clear();
        }
    }

    public sealed class PixeliveTownActor : IDisposable
    {
        private readonly PixeliveTownQueue queue;
        private readonly SpriteRenderer body;
        private readonly PixeliveSpriteAnimator animator;
        private readonly SpriteRenderer marker;
        private PixeliveComposedLook look;
        private PixeliveTownStride stride;
        private PixeliveFacing facing = PixeliveFacing.SE;
        private PixeliveOutfitLoadout outfit;
        private string key, role, wardrobe;
        private PixeliveRoleVisualDescriptor fallbackVisual;
        private int phase = -1, axis;
        private bool disposed;
        public Vector2 LastLogicalPos { get; private set; }
        public void AcceptAuthoritative(Vector2 logical) => LastLogicalPos = logical;
        public bool IsMoving => phase >= 0;
        public float HeadHeight { get; private set; } = 0.88f;
        public float NameHeight(bool self) => HeadHeight + (self ? 0.25f : 0f);

        public PixeliveTownActor(PixeliveTownQueue queue, Vector2 spawn, SpriteRenderer body,
            PixeliveSpriteAnimator animator, SpriteRenderer marker)
        {
            this.queue = queue;
            this.body = body;
            this.animator = animator;
            this.marker = marker;
            LastLogicalPos = spawn;
        }

        public void Snapshot(Vector2 logical, PixelivePlazaConfig plaza, string roleId, string appearance,
            PixeliveRoleVisualDescriptor fallback)
        {
            if (disposed) return;
            var delta = logical - LastLogicalPos;
            LastLogicalPos = logical;
            var screen = plaza.Project(delta);
            phase = stride.Advance(delta.sqrMagnitude > 0.0001f, screen.magnitude);
            if (IsMoving)
            {
                facing = PixeliveCharacterAnimSpec.FromLogicalDelta(delta, facing);
                axis = Mathf.Abs(screen.x) < 0.0003f ? 2 : Mathf.Abs(screen.y) < 0.0003f ? 1 : 0;
            }
            var decoded = PixeliveAppearanceCatalog.ResolveNetworkOutfit(roleId, appearance);
            string next = PixeliveTailorComposer.TownKey(roleId, decoded, facing, axis);
            if (next != key)
            {
                queue.Cancel(this);
                fallbackVisual = fallback;
                string changingTo = PixeliveAppearanceCatalog.EncodeCompact(roleId, decoded);
                bool sameOutfit = role == roleId && wardrobe == changingTo;
                wardrobe = changingTo;
                key = next;
                outfit = decoded;
                role = roleId;
                var cached = queue.Composer.Cached(key);
                if (cached != null) look = queue.Composer.Retain(cached, look);
                else
                {
                    // Keep a valid dressed pose on a cold turn, never across an outfit change.
                    if (!sameOutfit || look == null) UseFallback();
                    queue.Request(this);
                }
            }
            if (look != null) Draw();
            else
            {
                animator.SetFacing(facing);
                animator.Play(IsMoving ? PixeliveAnimClip.Walk : PixeliveAnimClip.Idle);
                SetHeight(0.88f);
            }
        }

        public void External(Vector2 logical, bool moving, float height)
        {
            if (key != null)
            {
                queue.Cancel(this);
                queue.Composer.ReleaseTown(look);
                look = null;
                key = null;
                stride = default;
            }
            if (animator.enabled)
            {
                animator.enabled = false;
                animator.Initialize(null, null);
            }
            LastLogicalPos = logical;
            phase = moving ? 0 : -1;
            SetHeight(height);
        }

        internal void UseFallback()
        {
            queue.Composer.ReleaseTown(look);
            look = null;
            animator.Initialize(body, fallbackVisual.SheetFrames);
            animator.enabled = true;
            if (fallbackVisual.SheetFrames == null || fallbackVisual.SheetFrames.Length < 40)
                body.sprite = fallbackVisual.PlaceholderSprite;
            body.color = fallbackVisual.Tint;
            animator.SetFacing(facing);
            animator.Play(IsMoving ? PixeliveAnimClip.Walk : PixeliveAnimClip.Idle);
            SetHeight(0.88f);
        }

        internal IEnumerable<int> StartBake()
        {
            string requested = key;
            bool completed = false;
            foreach (var step in queue.Composer.Build(role, outfit, facing, PixeliveTailorComposer.TownPpu, axis, result =>
            {
                if (disposed || requested != key)
                {
                    queue.Composer.DiscardUnclaimed(result);
                    return;
                }
                completed = true;
                look = queue.Composer.Retain(result, look);
                Draw();
            })) yield return step;
            if (!completed && !disposed && requested == key) UseFallback();
        }

        private void Draw()
        {
            if (animator.enabled)
            {
                animator.enabled = false;
                animator.Initialize(null, null);
            }
            body.sprite = IsMoving ? look.Walk[phase] : look.Sprite;
            body.color = Color.white;
            SetHeight(look.HeadHeight);
        }

        private void SetHeight(float height)
        {
            HeadHeight = height;
            if (marker != null) marker.transform.localPosition = Vector3.up * height;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            queue.Cancel(this);
            queue.Composer.ReleaseTown(look);
            look = null;
        }
    }
}
