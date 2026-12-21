using System.Collections.Generic;
using System.Linq;
using TurnBasedStrategyFramework.Common.Controllers;
using TurnBasedStrategyFramework.Common.Controllers.GridStates;
using TurnBasedStrategyFramework.Unity.Controllers;
using TurnBasedStrategyFramework.Unity.Units;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using XenoSteel.Combat;

public class SRPGCameraController : MonoBehaviour
{
    [Header("移動・ズーム速度")]
    public float dragSpeed = 1.5f;
    public float zoomSpeed = 5.0f;
    public float smoothTime = 0.15f;

    [Header("マップの移動限界 (X / Z)")]
    public float minX = 0f;
    public float maxX = 32f;
    public float minZ = 0f;
    public float maxZ = 32f;

    [Header("高さ制限 (Y)")]
    public float minY = 1.0f;
    public float maxY = 20.0f;

    [Header("味方ターン開始時の中央寄せ")]
    [SerializeField] private UnityGridController gridController;
    [SerializeField] private GameObject fullMapPanel;
    [SerializeField] private bool centerOnTurn = true;
    [SerializeField, Min(0.01f), Tooltip("中央寄せの最大速度（ワールド単位/秒）")]
    private float centerSpeed = 30f;
    [SerializeField, Tooltip("機体の原点から注視点までの高さ")]
    private float focusHeight = 1.2f;

    private Vector3 dragOrigin;
    private Vector3 targetPosition;
    private Vector3 currentVelocity;
    private bool dragging;
    private bool centering;
    private Unit focusUnit;
    private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();

    private void OnEnable()
    {
        dragging = false;
        StopMotion();
        // GridController.Startで初回のTurnStartedが発火する前に購読する。
        if (gridController != null)
            gridController.TurnStarted += OnTurnStarted;
        else
            targetPosition.y = Mathf.Clamp(targetPosition.y, minY, maxY);
    }

    private void OnDisable()
    {
        if (gridController != null)
            gridController.TurnStarted -= OnTurnStarted;
    }

    private void StopMotion()
    {
        targetPosition = transform.position;
        currentVelocity = Vector3.zero;
        focusUnit = null;
        centering = false;
    }

    private void OnTurnStarted(TurnTransitionParams turn)
    {
        dragging = false;
        StopMotion();
        var context = turn.TurnContext;
        if (!centerOnTurn || context.CurrentPlayer?.PlayerNumber != 0)
            return;

        var unit = context.PlayableUnits?.Invoke()?.FirstOrDefault() as Unit;
        if (unit == null || unit.PlayerNumber != 0 || unit.Health <= 0 || !unit.gameObject.activeInHierarchy)
            return;

        // ターン開始時の注視点から視線を逆にたどり、カメラの高さにある交点を一度だけ求める。
        Vector3 focus = unit.transform.position + Vector3.up * focusHeight;
        Vector3 forward = transform.forward;
        if (forward.y >= -0.001f || focus.y >= transform.position.y)
            return;

        float distance = (focus.y - transform.position.y) / forward.y;
        targetPosition = focus - forward * distance;
        targetPosition.y = transform.position.y;
        focusUnit = unit;
        centering = true;
    }

    private void LateUpdate()
    {
        if (gridController != null && gridController.GridState is SkillExecutionState or GridStateGameEnded)
        {
            dragging = false;
            StopMotion();
            return;
        }

        if (centering && (!centerOnTurn || gridController == null || focusUnit == null ||
            focusUnit.Health <= 0 || !focusUnit.gameObject.activeInHierarchy))
            StopMotion();

        if (fullMapPanel != null && fullMapPanel.activeInHierarchy)
        {
            dragging = false;
            return;
        }

        ReadManualInput(Input.mousePosition);

        float speed = centering ? Mathf.Max(0.01f, centerSpeed) : Mathf.Infinity;
        transform.position = Vector3.SmoothDamp(transform.position, targetPosition,
            ref currentVelocity, smoothTime, speed);
        if (centering && (transform.position - targetPosition).sqrMagnitude < 0.000001f)
        {
            transform.position = targetPosition;
            StopMotion();
        }
    }

    private void ReadManualInput(Vector3 mousePosition)
    {
        if (Input.GetMouseButtonDown(0))
        {
            dragging = !PointerOverUI(mousePosition);
            dragOrigin = mousePosition;
        }
        if (!Input.GetMouseButton(0))
            dragging = false;

        Vector3 mouseDelta = dragging ? mousePosition - dragOrigin : Vector3.zero;
        dragOrigin = mousePosition;
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) <= 0.01f || PointerOverUI(mousePosition))
            scroll = 0f;

        if (mouseDelta != Vector3.zero || scroll != 0f)
            ApplyManualMovement(mouseDelta, scroll);
    }

    private void ApplyManualMovement(Vector3 mouseDelta, float scroll)
    {
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
        Vector3 delta = -(right * mouseDelta.x + forward * mouseDelta.y) * (dragSpeed * 0.01f);
        delta += transform.forward * (scroll * zoomSpeed);

        if (centering)
            StopMotion();

        // 自動移動で範囲外に出た軸は、手動操作でさらに外へ進めず、内側へは段差なく戻せる。
        targetPosition.x = ClampManual(targetPosition.x, delta.x, minX, maxX);
        targetPosition.z = ClampManual(targetPosition.z, delta.z, minZ, maxZ);
        targetPosition.y = ClampManual(targetPosition.y, delta.y, minY, maxY);
    }

    private static float ClampManual(float value, float delta, float min, float max)
    {
        return Mathf.Clamp(value + delta, Mathf.Min(min, value), Mathf.Max(max, value));
    }

    private bool PointerOverUI(Vector2 mousePosition)
    {
        var events = EventSystem.current;
        if (events == null)
            return false;

        // 盤面のPhysicsRaycasterもEventSystemに登録されているので、UIだけを区別する。
        var pointer = new PointerEventData(events) { position = mousePosition };
        events.RaycastAll(pointer, pointerHits);
        return pointerHits.Count > 0 && pointerHits[0].module is GraphicRaycaster;
    }
}
