using System.Collections.Generic;
using GC26.Lines.View;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace GC26.Lines.UI
{
    /// <summary>
    /// What is behind every pop-up (GDD → Screens): the screen, blurred, under the dark dim. All pop-ups share this one
    /// background, so when one follows another ("Time's up!", then game over) it simply stays, without a flicker.
    /// Tutorials, hints and short messages don't use it: there the board must stay sharp.
    ///
    /// The blur is a still picture: when a pop-up opens, the camera draws the screen once without the pop-ups, the
    /// picture is made small (about 125 pixels wide), and there each pixel is mixed with its neighbours many times,
    /// which gives a smooth, round (Gaussian) blur. Making it tiny and large again instead left square blocks. It costs one extra picture per pop-up,
    /// nothing per frame, and needs no shader of its own. It is taken at the end of the frame (LateUpdate), after
    /// Pause and Settings have hidden the mushrooms in Timed mode: a blurred board must not give free thinking time.
    /// </summary>
    public sealed class PopupBackdrop : MonoBehaviour
    {
        /// <summary>How strong the blur is, in units (the prototype's blur(1.6cqw)).</summary>
        public const float BlurUnits = 1.6f;
        // Copying a picture half a pixel aside mixes each 2 x 2 pixels. Doing it n times blurs by √n / 2 pixels, so 16
        // times (plus the little that resizing adds) is 2 pixels: the small picture's pixels are half the blur's size.
        const int MixTimes = 16;
        const float BlurInPixels = 2f;
        // The pop-ups' canvas is on Unity's own "UI" layer (everything else is on Default), so the camera can leave it out.
        const int PopupLayer = 5;

        readonly List<PopupMotion> open = new List<PopupMotion>();
        Camera view;
        CanvasGroup group;
        RawImage blur;
        Image dim;
        RenderTexture picture;
        float unit = 10f;
        bool stale;

        /// <summary>A pop-up is open (the background is shown, or fading in).</summary>
        public bool IsShown => open.Count > 0;
        public float Alpha => group.alpha;
        /// <summary>The blurred picture is there (tests).</summary>
        public bool HasPicture => blur.enabled && picture != null && picture.IsCreated();
        /// <summary>How many times the screen was drawn for the blur: once per pop-up, not every frame (tests).</summary>
        public int Captures { get; private set; }
        public RenderTexture Picture => picture;

        /// <summary>Adds the background to the pop-ups' canvas object; create it before the pop-ups, so it is behind them.</summary>
        public static PopupBackdrop Create(GameObject popupCanvas, Camera camera)
        {
            var backdrop = popupCanvas.AddComponent<PopupBackdrop>();
            backdrop.Build(camera);
            return backdrop;
        }

        void Build(Camera camera)
        {
            view = camera;
            gameObject.layer = PopupLayer;
            var root = NewRect("Backdrop", transform);
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = group.interactable = false; // each pop-up catches the taps itself
            blur = NewRect("Blur", root).gameObject.AddComponent<RawImage>();
            dim = NewRect("Dim", root).gameObject.AddComponent<Image>();
            dim.color = Palette.Dim;
            blur.raycastTarget = dim.raycastTarget = false;
            blur.enabled = dim.enabled = false;
        }

        public void ApplyLayout(float unitPixels)
        {
            unit = unitPixels;
            Refresh();
        }

        /// <summary>Something behind the open pop-up changed (the language, the screen's size): blur it again.</summary>
        public void Refresh() { if (IsShown) stale = true; }

        /// <summary><paramref name="popup"/> is opening: the background fades in, or stays if it is there already.</summary>
        public void Show(PopupMotion popup)
        {
            if (!open.Contains(popup)) open.Add(popup);
            stale = true;
            dim.enabled = true;
            Tween.Kill(group);
            float from = group.alpha;
            Tween.To(group, PopupMotion.OpenSeconds, p => group.alpha = Mathf.Lerp(from, 1f, p), Ease.OutQuad);
        }

        /// <summary><paramref name="popup"/> is closing: the background fades out when it was the last one.</summary>
        public void Hide(PopupMotion popup)
        {
            if (!open.Remove(popup) || IsShown) return;
            stale = false;
            Tween.Kill(group);
            float from = group.alpha;
            Tween.To(group, PopupMotion.CloseSeconds, p => group.alpha = from * (1f - p), Ease.InQuad)
                .OnComplete(() => { if (!IsShown && this != null) blur.enabled = dim.enabled = false; });
        }

        void LateUpdate()
        {
            if (!IsShown) return;
            if (stale || (blur.enabled && !picture.IsCreated())) Capture(); // a phone may drop the picture in the background
        }

        /// <summary>Draws the screen without the pop-ups and blurs it (the game does this by itself in LateUpdate).</summary>
        public void Capture()
        {
            stale = false;
            if (view == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return; // no graphics: only the dim
            int width = view.pixelWidth, height = view.pixelHeight;
            if (width < 16 || height < 16) return;

            // A format without transparency: the screen's own see-through parts must not let the sharp screen show.
            var format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float)
                ? RenderTextureFormat.RGB111110Float : RenderTextureFormat.ARGB32;
            var active = RenderTexture.active;
            var scene = RenderTexture.GetTemporary(width, height, 24, format);

            Canvas.ForceUpdateCanvases(); // this frame's changes too
            var target = view.targetTexture;
            int mask = view.cullingMask;
            view.cullingMask = mask & ~(1 << PopupLayer);
            view.targetTexture = scene;
            view.Render();
            view.targetTexture = target;
            view.cullingMask = mask;

            // Smaller by halves, so every part of the screen counts, then the mixing: half a pixel one way, then back,
            // so the picture doesn't drift.
            float pixel = Mathf.Max(1f, BlurUnits * unit / BlurInPixels);
            int w = Mathf.Max(2, Mathf.RoundToInt(width / pixel)), h = Mathf.Max(2, Mathf.RoundToInt(height / pixel));
            int steps = 0;
            while (w << (steps + 1) < width) steps++;
            var current = scene;
            for (int k = steps; k >= 0; k--) current = Copy(current, w << k, h << k, format, Vector2.zero);
            var half = new Vector2(0.5f / w, 0.5f / h);
            for (int k = 0; k < MixTimes; k++) current = Copy(current, w, h, format, k % 2 == 0 ? half : -half);

            if (picture == null || picture.width != w || picture.height != h)
            {
                DropPicture();
                picture = new RenderTexture(w, h, 0, format) { name = "Pop-up blur", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            }
            Graphics.Blit(current, picture);
            RenderTexture.ReleaseTemporary(current);
            RenderTexture.active = active;
            blur.texture = picture;
            blur.enabled = true;
            Captures++;
        }

        // A copy of another size, or moved aside by offset (in parts of the picture); from is given back.
        static RenderTexture Copy(RenderTexture from, int width, int height, RenderTextureFormat format, Vector2 offset)
        {
            var to = RenderTexture.GetTemporary(width, height, 0, format);
            from.filterMode = to.filterMode = FilterMode.Bilinear;
            from.wrapMode = to.wrapMode = TextureWrapMode.Clamp;
            Graphics.Blit(from, to, Vector2.one, offset);
            RenderTexture.ReleaseTemporary(from);
            return to;
        }

        void DropPicture()
        {
            if (picture == null) return;
            picture.Release();
            if (Application.isPlaying) Destroy(picture);
            else DestroyImmediate(picture);
            picture = null;
        }

        void OnDestroy() => DropPicture();

        static RectTransform NewRect(string name, Transform parent)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }
    }
}
