using ClimbTo100.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.UI;

namespace ClimbTo100.UI
{
    public enum UIName
    {
        CharacterSelect,
        TowerFloor
    }

    public sealed class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [SerializeField] private RectTransform uiRoot;
        [SerializeField] private UIName startScreen = UIName.CharacterSelect;

        private GameObject currentScreen;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            EnsureCanvas();
            EnsureEventSystem();
        }

        private void Start()
        {
            Open(startScreen);
        }

        public void Open(UIName uiName)
        {
            CloseCurrent();

            var prefab = Resources.Load<GameObject>("UI/" + uiName);
            if (prefab == null)
            {
                Debug.LogError("UI prefab not found: Resources/UI/" + uiName);
                return;
            }

            currentScreen = Instantiate(prefab, uiRoot);
            var rect = currentScreen.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = Vector2.zero;
            }
        }

        public void CloseCurrent()
        {
            if (uiRoot == null)
            {
                return;
            }

            for (var i = uiRoot.childCount - 1; i >= 0; i--)
            {
                var child = uiRoot.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }

            currentScreen = null;
        }

        public void BackToCharacterSelect()
        {
            RunState.ResetRun();
            Open(UIName.CharacterSelect);
        }

        private void EnsureCanvas()
        {
            if (uiRoot != null)
            {
                return;
            }

            var canvasObject = new GameObject("UIRoot", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 1f;

            uiRoot = canvasObject.GetComponent<RectTransform>();
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

#if ENABLE_INPUT_SYSTEM
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
#else
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif
        }
    }
}
