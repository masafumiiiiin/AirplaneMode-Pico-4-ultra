using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Hands;

namespace AirplaneMode.Tickets
{
    [DisallowMultipleComponent]
    public sealed class TicketTearInteract : MonoBehaviour
    {
        public TicketPrintController printer;
        public BoxCollider stubCollider;
        // The small coupon stays whole. A diagonal crease folds the released flap
        // rigidly in 3D while the seam opens from top to bottom.
        public MeshFilter attachedStub;
        public Renderer attachedRenderer;
        [Range(.25f, 3f)] public float maximumTearPerSecond = 1.5f;
        [Range(.02f, .08f)] public float handGrabRadius = .04f;
        [Range(.05f, .2f)] public float pullDistanceMetres = .11f;
        [Range(.1f, 1f)] public float stubDissolveSeconds = .42f;
        [Range(0f, 110f)] public float maximumFoldDegrees = 80f;
        public float Progress { get; private set; }
        public bool IsTearing => mouseHeld || leftHeld || rightHeld;

        const float SmallCentreX = .063f;
        const float SmallWidth = .054f;
        const float TicketHeight = .07848f;
        readonly List<XRHandSubsystem> hands = new();
        Mesh smallMesh;
        bool mouseHeld, leftHeld, rightHeld;
        Vector3 mouseStart, leftStart, rightStart;
        float mouseBase, leftBase, rightBase;
        Coroutine dissolve;
        GameObject dissolveFx;
        Mesh dissolveMesh;
        Material dissolveMaterial;

        void Awake() => ResetTear();

        void OnDestroy()
        {
            ClearDissolveFx();
            if (smallMesh == null) return;
            if (Application.isPlaying) Destroy(smallMesh);
            else DestroyImmediate(smallMesh);
        }

        void EnsureMesh()
        {
            if (smallMesh != null) return;
            smallMesh = new Mesh { name = "TicketSmallCouponRuntime" };
            smallMesh.MarkDynamic();
        }

        void RestoreSmallCoupon()
        {
            if (attachedStub == null)
            {
                var appearance = GetComponent<AirplaneMode.PassportV4.PrintedPassportTicketAppearance>();
                if (appearance?.face == null) return;
                var go = new GameObject("TicketSmallFace", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(SmallCentreX, 0, 0);
                go.transform.localRotation = appearance.face.transform.localRotation;
                go.transform.localScale = new Vector3(SmallWidth, TicketHeight, 1);
                attachedStub = go.GetComponent<MeshFilter>();
                attachedRenderer = go.GetComponent<MeshRenderer>();
                attachedRenderer.sharedMaterial = appearance.face.sharedMaterial;
            }
            attachedStub.sharedMesh = smallMesh;
            attachedRenderer = attachedStub.GetComponent<Renderer>();
            var printed = GetComponent<AirplaneMode.PassportV4.PrintedPassportTicketAppearance>();
            if (printed != null) printed.attachedStubFace = attachedRenderer;
        }

        public void ResetTear()
        {
            EnsureMesh();
            if (dissolve != null) { StopCoroutine(dissolve); dissolve = null; }
            ClearDissolveFx();
            RestoreSmallCoupon();
            Progress = 0;
            mouseHeld = leftHeld = rightHeld = false;
            if (stubCollider != null) stubCollider.enabled = true;
            if (attachedRenderer != null) attachedRenderer.enabled = true;
            Rebuild();
        }

        public void MarkComplete()
        {
            Progress = 1;
            mouseHeld = leftHeld = rightHeld = false;
            if (stubCollider != null) stubCollider.enabled = false;
            if (attachedRenderer != null) attachedRenderer.enabled = false;
        }

        public void PlayStubDissolve()
        {
            EnsureMesh();
            Progress = 1;
            Rebuild();
            if (attachedStub == null || attachedRenderer == null) { MarkComplete(); return; }
            dissolveFx = new GameObject("TicketStubDissolveFx", typeof(MeshFilter), typeof(MeshRenderer));
            dissolveFx.transform.SetParent(transform, false);
            dissolveFx.transform.SetLocalPositionAndRotation(attachedStub.transform.localPosition,
                attachedStub.transform.localRotation);
            dissolveFx.transform.localScale = attachedStub.transform.localScale;
            dissolveMesh = Instantiate(smallMesh);
            dissolveFx.GetComponent<MeshFilter>().sharedMesh = dissolveMesh;
            var source = attachedRenderer.sharedMaterial;
            bool usesTicketSurface = source != null && source.HasProperty("_DissolveAmount");
            dissolveMaterial = usesTicketSurface ? new Material(source)
                : new Material(Shader.Find("AirplaneMode/Ticket Stub Dissolve"));
            if (source != null && !usesTicketSurface)
            {
                if (source.HasProperty("_BaseMap"))
                    dissolveMaterial.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
                if (source.HasProperty("_BackMap"))
                {
                    dissolveMaterial.SetTexture("_BackMap", source.GetTexture("_BackMap"));
                    dissolveMaterial.SetFloat("_HasBackMap", source.GetFloat("_HasBackMap"));
                }
                if (source.HasProperty("_BaseColor"))
                    dissolveMaterial.SetColor("_BaseColor", source.GetColor("_BaseColor"));
                if (source.HasProperty("_AlphaMask"))
                    dissolveMaterial.SetTexture("_AlphaMask", source.GetTexture("_AlphaMask"));
                if (source.HasProperty("_Opacity"))
                    dissolveMaterial.SetFloat("_Opacity", source.GetFloat("_Opacity"));
            }
            dissolveFx.GetComponent<MeshRenderer>().sharedMaterial = dissolveMaterial;
            MarkComplete();
            dissolve = StartCoroutine(DissolveSmallCoupon());
        }

        IEnumerator DissolveSmallCoupon()
        {
            for (float elapsed = 0; elapsed < stubDissolveSeconds; elapsed += Time.deltaTime)
            {
                dissolveMaterial.SetFloat("_DissolveAmount", Mathf.Clamp01(elapsed / stubDissolveSeconds));
                yield return null;
            }
            ClearDissolveFx();
            if (attachedStub != null) Destroy(attachedStub.gameObject);
            attachedStub = null;
            attachedRenderer = null;
            dissolve = null;
        }

        void ClearDissolveFx()
        {
            if (Application.isPlaying)
            {
                if (dissolveFx != null) Destroy(dissolveFx);
                if (dissolveMesh != null) Destroy(dissolveMesh);
                if (dissolveMaterial != null) Destroy(dissolveMaterial);
            }
            else
            {
                if (dissolveFx != null) DestroyImmediate(dissolveFx);
                if (dissolveMesh != null) DestroyImmediate(dissolveMesh);
                if (dissolveMaterial != null) DestroyImmediate(dissolveMaterial);
            }
            dissolveFx = null;
            dissolveMesh = null;
            dissolveMaterial = null;
        }

        void Update()
        {
            if (printer == null || !printer.issued || printer.printing || printer.scanned ||
                !printer.IsCurrent() || stubCollider == null) return;
            ProcessMouse();
            if (hands.Count == 0 || !hands[0].running)
            {
                hands.Clear();
                SubsystemManager.GetSubsystems(hands);
            }
            if (hands.Count > 0 && hands[0].running)
            {
                ProcessHand(hands[0].leftHand, ref leftHeld, ref leftStart, ref leftBase);
                ProcessHand(hands[0].rightHand, ref rightHeld, ref rightStart, ref rightBase);
            }
        }

        public bool IsOnStub(Vector3 world) => stubCollider != null && stubCollider.enabled &&
            Vector3.Distance(world, stubCollider.ClosestPoint(world)) <= handGrabRadius;

        void ProcessMouse()
        {
            var mouse = Mouse.current;
            var camera = Camera.main;
            if (mouse == null || camera == null) return;
            if (mouse.leftButton.wasPressedThisFrame)
            {
                var ray = camera.ScreenPointToRay(mouse.position.ReadValue());
                if (Physics.Raycast(ray, out var hit, 4f) && hit.collider == stubCollider)
                {
                    mouseHeld = true;
                    printer.NotifyTicketGrabbed();
                    mouseStart = transform.InverseTransformPoint(hit.point);
                    mouseBase = Progress;
                }
            }
            if (mouseHeld && mouse.leftButton.isPressed)
            {
                var ray = camera.ScreenPointToRay(mouse.position.ReadValue());
                var plane = new Plane(transform.up, transform.position);
                if (plane.Raycast(ray, out var distance)) Advance(ray.GetPoint(distance), mouseStart, mouseBase);
            }
            if (mouse.leftButton.wasReleasedThisFrame) mouseHeld = false;
        }

        void ProcessHand(XRHand hand, ref bool held, ref Vector3 start, ref float baseline)
        {
            if (!hand.isTracked) { held = false; return; }
            var index = hand.GetJoint(XRHandJointID.IndexTip);
            var thumb = hand.GetJoint(XRHandJointID.ThumbTip);
            if (!index.TryGetPose(out var indexPose) || !thumb.TryGetPose(out var thumbPose))
            { held = false; return; }
            var point = (indexPose.position + thumbPose.position) * .5f;
            bool pinching = Vector3.Distance(indexPose.position, thumbPose.position) < .028f;
            if (!held && pinching && IsOnStub(point))
            {
                held = true;
                printer.NotifyTicketGrabbed();
                start = transform.InverseTransformPoint(point);
                baseline = Progress;
            }
            if (!pinching) held = false;
            if (held) Advance(point, start, baseline);
        }

        void Advance(Vector3 point, Vector3 start, float baseline)
        {
            var delta = transform.InverseTransformPoint(point) - start;
            float pull = Mathf.Max(delta.x, Mathf.Abs(delta.z));
            float desired = Mathf.Clamp01(baseline + pull / pullDistanceMetres);
            float next = Mathf.MoveTowards(Progress, Mathf.Max(Progress, desired),
                maximumTearPerSecond * Time.deltaTime);
            if (next <= Progress) return;
            Progress = next;
            Rebuild();
            if (Progress >= .999f) printer.CompleteTear();
        }

        public void SetPreviewProgress(float progress)
        {
            EnsureMesh();
            RestoreSmallCoupon();
            Progress = Mathf.Clamp01(progress);
            Rebuild();
            if (Progress >= 1f) MarkComplete();
            else if (attachedRenderer != null) attachedRenderer.enabled = true;
        }

        void Rebuild()
        {
            if (smallMesh == null) return;
            // The rectangle is divided exactly along the current fold line.
            // Both polygons are rigid, so UV and surface lengths do not stretch.
            // The seam is the coupon's left edge, from y=1 down to y=0.
            float tearY = 1f - Mathf.Clamp01(Progress);
            Vector3 bottomLeft = Point(0f, 0f);
            Vector3 bottomRight = Point(1f, 0f);
            Vector3 topRight = Point(1f, 1f);
            Vector3 creaseLeft = Point(0f, tearY);
            Vector3 topLeft = Point(0f, 1f);
            Vector3 physicalCreaseLeft = new Vector3(creaseLeft.x * SmallWidth,
                creaseLeft.y * TicketHeight, 0f);
            Vector3 physicalCreaseRight = new Vector3(topRight.x * SmallWidth,
                topRight.y * TicketHeight, 0f);
            Vector3 physicalTopLeft = new Vector3(topLeft.x * SmallWidth,
                topLeft.y * TicketHeight, 0f);
            Vector3 axis = (physicalCreaseRight - physicalCreaseLeft).normalized;
            float angle = Mathf.SmoothStep(0f, maximumFoldDegrees, Progress);
            Vector3 foldedPhysicalTopLeft = physicalCreaseLeft +
                Quaternion.AngleAxis(angle, axis) * (physicalTopLeft - physicalCreaseLeft);
            Vector3 foldedTopLeft = new Vector3(foldedPhysicalTopLeft.x / SmallWidth,
                foldedPhysicalTopLeft.y / TicketHeight, foldedPhysicalTopLeft.z);
            var vertices = new[] { bottomLeft, bottomRight, topRight, creaseLeft,
                creaseLeft, topRight, foldedTopLeft };
            var couponUv = new[] {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(0f, tearY), new Vector2(0f, tearY),
                new Vector2(1f, 1f), new Vector2(0f, 1f)
            };
            var uv = new Vector2[couponUv.Length];
            for (int i = 0; i < uv.Length; i++)
                uv[i] = new Vector2(.7f + .3f * couponUv[i].x, couponUv[i].y);
            var triangles = new[] { 0, 2, 1, 0, 3, 2, 4, 6, 5 };
            smallMesh.Clear();
            smallMesh.vertices = vertices;
            smallMesh.uv = uv;
            smallMesh.uv2 = couponUv;
            smallMesh.triangles = triangles;
            smallMesh.RecalculateNormals();
            smallMesh.RecalculateBounds();
        }

        static Vector3 Point(float u, float v) => new Vector3(u - .5f, v - .5f, 0f);
    }
}
