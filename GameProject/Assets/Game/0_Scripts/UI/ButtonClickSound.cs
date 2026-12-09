using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

//모든 UGUI 버튼 호버·클릭 시 버튼음 재생 (GAMEMASTER 하위에서 씬을 넘나듦)
[DefaultExecutionOrder(-2000)]   //EventSystem(-1000)보다 먼저 — 창을 닫는 버튼의 onClick이 UI를 바꾸기 전에 뗀 위치를 판정
public class ButtonClickSound : Singleton<ButtonClickSound>
{
    private const int ClickSoundId = 3005;   //버튼 클릭음
    private const int HoverSoundId = 3007;   //버튼 호버음
    private const float FullScreenRatio = 0.8f;   //화면 가로·세로 이 비율 이상 덮는 버튼(Dim/배경 막)은 호버음 제외

    private readonly List<RaycastResult> raycastResults = new();
    private Button pressedButton;   //누른 시점에 포인터 아래 있던 버튼
    private Button hoveredButton;   //현재 포인터 아래 있는 버튼
    private Vector3 lastMousePosition;

    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;
    }

    private void Update()
    {
        if (Instance != this) return;

        UpdateHover();

        if (Input.GetMouseButtonDown(0)) pressedButton = FindButtonUnderPointer();

        if (Input.GetMouseButtonUp(0))
        {
            //Button의 onClick과 같은 조건: 누른 버튼 위에서 뗐을 때
            if (pressedButton != null && pressedButton.interactable && pressedButton == FindButtonUnderPointer())
            {
                SoundSystem.Instance.PlaySound(ClickSoundId);
            }
            pressedButton = null;
        }
    }

    //마우스가 움직인 프레임에만 판정 — 새 버튼 위로 들어오면 호버음
    private void UpdateHover()
    {
        if (Input.mousePosition == lastMousePosition) return;
        lastMousePosition = Input.mousePosition;

        Button button = FindButtonUnderPointer();
        if (button == hoveredButton) return;
        Debug.Log($"[HoverDiag] hit={(raycastResults.Count > 0 ? raycastResults[0].gameObject.name : "none")} button={(button != null ? button.name : "null")} interactable={(button != null && button.interactable)} excluded={(button != null && IsHoverSoundExcluded(button))}");   //TEMP 진단

        hoveredButton = button;
        if (button != null && button.interactable && !IsHoverSoundExcluded(button))
        {
            SoundSystem.Instance.PlaySound(HoverSoundId);
        }
    }

    private bool IsHoverSoundExcluded(Button button)
    {
        if (button.GetComponentInParent<GrowthNodeSlotUI>() != null) return true;   //공용 트리 노드는 자체 호버음

        Canvas canvas = button.GetComponentInParent<Canvas>();
        if (canvas == null) return false;

        canvas = canvas.rootCanvas;
        Rect rect = RectTransformUtility.PixelAdjustRect((RectTransform)button.transform, canvas);
        float scale = canvas.scaleFactor;
        return rect.width * scale >= Screen.width * FullScreenRatio && rect.height * scale >= Screen.height * FullScreenRatio;
    }

    private Button FindButtonUnderPointer()
    {
        if (EventSystem.current == null) return null;

        PointerEventData pointer = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
        EventSystem.current.RaycastAll(pointer, raycastResults);
        if (raycastResults.Count == 0) return null;

        return raycastResults[0].gameObject.GetComponentInParent<Button>();   //최상단만 확인 — 다른 UI가 가리면 클릭되지 않음
    }
}
