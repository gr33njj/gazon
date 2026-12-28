using Gazon.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Gazon.World
{
    /// <summary>
    /// Вне смены (пауза, меню, карточки, вечер) мир стоит, поэтому под интерфейсом лежит его снимок, а сам зал не рисуется:
    /// иначе на паузе слабая видеокарта загружена на 73–98%. Раз в секунду снимок обновляется — вдруг сменили графику или язык.
    /// </summary>
    public class StillFrame : MonoBehaviour
    {
        private const float RefreshEvery = 1f;
        // Камеру не выключаем совсем: Camera.main не находит выключенную, а она нужна DayLight. Рисует пустой уголок под снимком.
        private static readonly Rect Corner = new Rect(0f, 0f, 0.02f, 0.02f), Full = new Rect(0f, 0f, 1f, 1f);

        private Camera view;
        private UniversalAdditionalCameraData viewData;
        private int cullingMask;
        private GameObject cover;
        private RawImage image;
        private RenderTexture picture;
        private GameState shownState;
        private int retakes;
        private float nextShot;

        private void LateUpdate()
        {
            var state = GameManager.Instance.State;
            if (state == GameState.Play)
            {
                if (picture != null) Unfreeze();
                return;
            }
            if (view == null && !FindCamera()) return;

            bool resized = picture != null && (picture.width != Screen.width || picture.height != Screen.height);
            // Удалённое в этом кадре исчезает только к следующему, поэтому после смены экрана снимаем дважды.
            if (picture == null || resized || state != shownState) retakes = 2;
            shownState = state;
            if (retakes <= 0 && Time.unscaledTime < nextShot) return;
            retakes--;
            nextShot = Time.unscaledTime + RefreshEvery;
            Shoot(resized);
        }

        private bool FindCamera()
        {
            view = Camera.main;
            if (view == null) return false;
            viewData = view.GetComponent<UniversalAdditionalCameraData>();
            cullingMask = view.cullingMask;
            return true;
        }

        private void Shoot(bool resized)
        {
            if (resized) DropPicture();
            if (picture == null)
            {
                // Без альфа-канала: иначе снимок мог бы просвечивать.
                var format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float)
                    ? RenderTextureFormat.RGB111110Float : RenderTextureFormat.Default;
                picture = new RenderTexture(Screen.width, Screen.height, 24, format);
            }
            if (cover == null) CreateCover();

            DrawWorld(true);
            view.targetTexture = picture;
            view.Render();
            view.targetTexture = null;
            DrawWorld(false);

            image.texture = picture;
            cover.SetActive(true);
        }

        private void Unfreeze()
        {
            DrawWorld(true);
            image.texture = null;
            cover.SetActive(false);
            DropPicture();
        }

        private void DrawWorld(bool on)
        {
            view.cullingMask = on ? cullingMask : 0;
            view.rect = on ? Full : Corner;
            viewData.renderPostProcessing = on;
            viewData.renderShadows = on;
        }

        private void DropPicture()
        {
            picture.Release();
            Destroy(picture);
            picture = null;
        }

        private void CreateCover()
        {
            cover = new GameObject("StillFrame");
            var canvas = cover.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -1; // под интерфейсом
            var rect = new GameObject("Picture", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(cover.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
        }

        private void OnDestroy()
        {
            if (picture != null) DropPicture();
        }
    }
}
