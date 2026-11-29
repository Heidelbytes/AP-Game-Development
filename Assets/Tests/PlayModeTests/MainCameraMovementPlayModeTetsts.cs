using UnityEngine;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

public class MainCameraMovementPlayModeTests : InputTestFixture
{
    private GameObject cameraGO;
    private MainCameraMovement cameraMovement;
    private Camera cameraComponent;
    private BoxCollider fieldBounds;

    private Keyboard keyboard;
    private Mouse mouse;

    private InputActionAsset inputAsset;
    private InputAction moveAction;
    private InputAction zoomAction;
    private InputAction rotateAction;

    private InputActionReference moveRef;
    private InputActionReference zoomRef;
    private InputActionReference rotateRef;

    [SetUp]
    public override void Setup()
    {
        base.Setup();

        keyboard = InputSystem.AddDevice<Keyboard>();
        mouse = InputSystem.AddDevice<Mouse>();

        inputAsset = ScriptableObject.CreateInstance<InputActionAsset>();
        var actionMap = inputAsset.AddActionMap("Player");

        moveAction = actionMap.AddAction("Move", type: InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");

        zoomAction = actionMap.AddAction("Zoom", binding: "<Mouse>/scroll/y", type: InputActionType.Value);

        rotateAction = actionMap.AddAction("Rotate", type: InputActionType.Value);
        rotateAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/q")
            .With("Positive", "<Keyboard>/e");

        moveRef = InputActionReference.Create(moveAction);
        zoomRef = InputActionReference.Create(zoomAction);
        rotateRef = InputActionReference.Create(rotateAction);

        var boundsGO = new GameObject("FieldBounds");
        fieldBounds = boundsGO.AddComponent<BoxCollider>();
        fieldBounds.size = new Vector3(120f, 1f, 120f);
        fieldBounds.center = Vector3.zero;

        cameraGO = new GameObject("MainCamera");
        cameraGO.SetActive(false);
        cameraComponent = cameraGO.AddComponent<Camera>();
        cameraMovement = cameraGO.AddComponent<MainCameraMovement>();

        SetPrivateField(cameraMovement, "cam", cameraComponent);
        SetPrivateField(cameraMovement, "fieldBounds", fieldBounds);
        SetPrivateField(cameraMovement, "moveAction", moveRef);
        SetPrivateField(cameraMovement, "zoomAction", zoomRef);
        SetPrivateField(cameraMovement, "rotateAction", rotateRef);

        cameraGO.SetActive(true);
    }

    [TearDown]
    public override void TearDown()
    {
        if (cameraGO != null) Object.DestroyImmediate(cameraGO);
        if (fieldBounds != null) Object.DestroyImmediate(fieldBounds.gameObject);

        if (moveRef != null) Object.DestroyImmediate(moveRef);
        if (zoomRef != null) Object.DestroyImmediate(zoomRef);
        if (rotateRef != null) Object.DestroyImmediate(rotateRef);
        if (inputAsset != null) Object.DestroyImmediate(inputAsset);

        base.TearDown();
    }

    private void SetPrivateField(object target, string fieldName, object value)
    {
        var field = target.GetType().GetField(
            fieldName,
            BindingFlags.NonPublic | BindingFlags.Instance
        );
        field?.SetValue(target, value);
    }

    private IEnumerator WaitFrames(int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            yield return null;
        }
    }

    // =====================================================================
    // CMS-1: Horizontal Movement
    // =====================================================================

    [UnityTest]
    [Category("CMS1")]
    public IEnumerator MoveForwardAndBackward_AlongZ()
    {
        yield return null;

        Vector3 start = cameraMovement.GetTargetPosition();
        Press(keyboard.wKey);
        yield return WaitFrames(5);
        Release(keyboard.wKey);
        yield return null;
        Assert.Greater(cameraMovement.GetTargetPosition().z, start.z);

        Vector3 afterForward = cameraMovement.GetTargetPosition();
        Press(keyboard.sKey);
        yield return WaitFrames(5);
        Release(keyboard.sKey);
        yield return null;
        Assert.Less(cameraMovement.GetTargetPosition().z, afterForward.z);
    }

    [UnityTest]
    [Category("CMS1")]
    public IEnumerator MoveLeftAndRight_AlongX()
    {
        yield return null;

        Vector3 start = cameraMovement.GetTargetPosition();
        Press(keyboard.dKey);
        yield return WaitFrames(5);
        Release(keyboard.dKey);
        yield return null;
        Assert.Greater(cameraMovement.GetTargetPosition().x, start.x);

        Vector3 afterRight = cameraMovement.GetTargetPosition();
        Press(keyboard.aKey);
        yield return WaitFrames(5);
        Release(keyboard.aKey);
        yield return null;
        Assert.Less(cameraMovement.GetTargetPosition().x, afterRight.x);
    }

    [UnityTest]
    [Category("CMS1")]
    public IEnumerator MoveRelativeToHorizontalYaw()
    {
        yield return null;

        cameraMovement.SetTargetYaw(90f);
        cameraMovement.SetCurrentYaw(90f);
        yield return null;

        Vector3 start = cameraMovement.GetTargetPosition();
        Press(keyboard.wKey);
        yield return WaitFrames(5);
        Release(keyboard.wKey);
        yield return null;

        Vector3 delta = cameraMovement.GetTargetPosition() - start;
        Assert.Greater(delta.x, 0.1f);
        Assert.Less(Mathf.Abs(delta.z), 0.001f);
    }


    // =====================================================================
    // CMS-2: Zoom
    // =====================================================================

    [UnityTest]
    [Category("CMS2")]
    public IEnumerator ZoomInAndOut_UpdatesTargetZoom_UpdatesCurrentZoom()
    {
        yield return null;
        SetPrivateField(cameraMovement, "minZoom", 5f);
        SetPrivateField(cameraMovement, "maxZoom", 30f);
        SetPrivateField(cameraMovement, "zoomSpeed", 400f);

        float initialTarget = cameraMovement.GetTargetZoom();

        Set(mouse.scroll.y, 120f);
        yield return WaitFrames(5);
        Set(mouse.scroll.y, 0f);
        yield return WaitFrames(5);
        Assert.Less(cameraMovement.GetTargetZoom(), initialTarget);
        Assert.Less(cameraMovement.GetCurrentZoom(), initialTarget);
        Assert.AreEqual(cameraMovement.GetCurrentZoom(), cameraComponent.orthographicSize, 0.01f);

        float afterZoomInTarget = cameraMovement.GetTargetZoom();
        Set(mouse.scroll.y, -120f);
        yield return WaitFrames(5);
        Set(mouse.scroll.y, 0f);
        yield return WaitFrames(5);
        Assert.Greater(cameraMovement.GetTargetZoom(), afterZoomInTarget);
        Assert.Greater(cameraMovement.GetCurrentZoom(), afterZoomInTarget);
        Assert.AreEqual(cameraMovement.GetCurrentZoom(), cameraComponent.orthographicSize, 0.01f);
    }

    [UnityTest]
    [Category("CMS2")]
    public IEnumerator Zoom_RespectsMinAndMaxLimits()
    {
        yield return null;
        SetPrivateField(cameraMovement, "minZoom", 6f);
        SetPrivateField(cameraMovement, "maxZoom", 24f);
        SetPrivateField(cameraMovement, "zoomSpeed", 2000f);
        
        Set(mouse.scroll.y, -120f);
        yield return WaitFrames(15);
        Set(mouse.scroll.y, 0f);
        yield return null;
        Assert.LessOrEqual(cameraMovement.GetTargetZoom(), 24.001f);

  
        Set(mouse.scroll.y, 120f);
        yield return WaitFrames(15);
        Set(mouse.scroll.y, 0f);
        yield return null;
        Assert.GreaterOrEqual(cameraMovement.GetTargetZoom(), 5.999f);
    }

    // =====================================================================
    // CMS-3: Horizontal Rotation
    // =====================================================================

    [UnityTest]
    [Category("CMS3")]
    public IEnumerator RotateLeftAndRight()
    {
        yield return null;
        SetPrivateField(cameraMovement, "rotationSpeed", 360f);

        cameraMovement.SetTargetYaw(2f);
        cameraMovement.SetCurrentYaw(2f);
        Press(keyboard.qKey);
        yield return WaitFrames(5);
        Release(keyboard.qKey);
        yield return null;

        float yawAfterLeft = cameraMovement.GetTargetYaw();
        Assert.GreaterOrEqual(yawAfterLeft, 0f);
        Assert.Less(yawAfterLeft, 360f);
        Assert.Greater(yawAfterLeft, 250f);

        cameraMovement.SetTargetYaw(358f);
        cameraMovement.SetCurrentYaw(358f);
        Press(keyboard.eKey);
        yield return WaitFrames(5);
        Release(keyboard.eKey);
        yield return null;

        float yawAfterRight = cameraMovement.GetTargetYaw();
        Assert.GreaterOrEqual(yawAfterRight, 0f);
        Assert.Less(yawAfterRight, 360f);
        Assert.Less(yawAfterRight, 110f);
    }

    [UnityTest]
    [Category("CMS3")]
    public IEnumerator Rotation_KeepsTargetPositionAnchoredAsFocusPoint()
    {
        yield return null;
        SetPrivateField(cameraMovement, "rotationSpeed", 120f);

        Vector3 focusBefore = new Vector3(10f, fieldBounds.bounds.min.y, -5f);
        cameraMovement.SetTargetPosition(focusBefore);
        yield return null;

        Press(keyboard.eKey);
        yield return WaitFrames(8);
        Release(keyboard.eKey);
        yield return WaitFrames(5);

        Vector3 focusAfter = cameraMovement.GetTargetPosition();
        Assert.AreEqual(focusBefore.x, focusAfter.x, 0.01f);
        Assert.AreEqual(focusBefore.z, focusAfter.z, 0.01f);
        Assert.AreNotEqual(cameraGO.transform.position, focusAfter);
    }

    // =====================================================================
    // CMS-4: Boundary Protection
    // =====================================================================

    private void AssertProjectedGroundCornersWithinBounds(float tolerance = 0.05f)
    {
        Bounds bounds = fieldBounds.bounds;
        Vector3 pos = cameraMovement.GetTargetPosition();
        float zoom = cameraMovement.GetCurrentZoom();
        float yaw = cameraMovement.GetCurrentYaw();
        float pitchValue = 55f;

        float aspect = (float)Screen.width / Screen.height;
        if (Screen.height <= 0 || float.IsNaN(aspect) || aspect <= 0f)
        {
            aspect = 16f / 9f;
        }

        float halfHeight = zoom;
        float halfWidth = zoom * aspect;

        Quaternion yawRotation = Quaternion.Euler(0f, yaw, 0f);
        Vector3 cameraRight = yawRotation * Vector3.right;
        Vector3 cameraForward = yawRotation * Vector3.forward;

        float pitchRadians = pitchValue * Mathf.Deg2Rad;
        float sinPitch = Mathf.Max(Mathf.Sin(pitchRadians), 0.001f);
        float forwardProjection = halfHeight * Mathf.Cos(pitchRadians) / sinPitch;
        float rightProjection = halfWidth;

        Vector3 topLeft = pos + cameraForward * forwardProjection + cameraRight * rightProjection;
        Vector3 topRight = pos + cameraForward * forwardProjection - cameraRight * rightProjection;
        Vector3 bottomLeft = pos - cameraForward * forwardProjection + cameraRight * rightProjection;
        Vector3 bottomRight = pos - cameraForward * forwardProjection - cameraRight * rightProjection;

        float minX = Mathf.Min(topLeft.x, topRight.x, bottomLeft.x, bottomRight.x);
        float maxX = Mathf.Max(topLeft.x, topRight.x, bottomLeft.x, bottomRight.x);
        float minZ = Mathf.Min(topLeft.z, topRight.z, bottomLeft.z, bottomRight.z);
        float maxZ = Mathf.Max(topLeft.z, topRight.z, bottomLeft.z, bottomRight.z);

        Assert.GreaterOrEqual(minX, bounds.min.x - tolerance, $"minX ({minX}) außerhalb bounds.min.x ({bounds.min.x})");
        Assert.LessOrEqual(maxX, bounds.max.x + tolerance, $"maxX ({maxX}) außerhalb bounds.max.x ({bounds.max.x})");
        Assert.GreaterOrEqual(minZ, bounds.min.z - tolerance, $"minZ ({minZ}) außerhalb bounds.min.z ({bounds.min.z})");
        Assert.LessOrEqual(maxZ, bounds.max.z + tolerance, $"maxZ ({maxZ}) außerhalb bounds.max.z ({bounds.max.z})");
        Assert.AreEqual(bounds.min.y, pos.y, 0.001f);
    }

    [UnityTest]
    [Category("CMS4")]
    public IEnumerator MovementNearBoundary1()
    {
        yield return null;
        SetPrivateField(cameraMovement, "moveSpeed", 5000f);

        Press(keyboard.dKey);
        Press(keyboard.wKey);
        yield return WaitFrames(8);
        Release(keyboard.dKey);
        Release(keyboard.wKey);
        yield return null;

        AssertProjectedGroundCornersWithinBounds();
    }

    [UnityTest]
    [Category("CMS4")]
    public IEnumerator MovementNearBoundary2()
    {
        yield return null;
        SetPrivateField(cameraMovement, "moveSpeed", 5000f);

        Press(keyboard.aKey);
        Press(keyboard.sKey);
        yield return WaitFrames(8);
        Release(keyboard.aKey);
        Release(keyboard.sKey);
        yield return null;

        AssertProjectedGroundCornersWithinBounds();
    }

    [UnityTest]
    [Category("CMS4")]
    public IEnumerator ZoomOutNearBoundary() {
        yield return null;
        Bounds b = fieldBounds.bounds;
        float maxZoom = 30f;
        SetPrivateField(cameraMovement, "maxZoom", maxZoom);
        float minZoom = 5f;
        SetPrivateField(cameraMovement, "minZoom", minZoom);

        cameraMovement.SetTargetZoom(minZoom);
        cameraMovement.SetCurrentZoom(minZoom);
        cameraMovement.SetTargetPosition(new Vector3(b.max.x - 1f, b.min.y, b.max.z - 1f));
        yield return null;

        SetPrivateField(cameraMovement, "zoomSpeed", 2000f);
        Set(mouse.scroll.y, -120f);
        yield return WaitFrames(12);
        Set(mouse.scroll.y, 0f);
        yield return WaitFrames(20);

        Assert.LessOrEqual(cameraMovement.GetCurrentZoom(), maxZoom + 0.05f);
        AssertProjectedGroundCornersWithinBounds();
    }

    [UnityTest]
    [Category("CMS4")]
    public IEnumerator ZoomInNearBoundary()
    {
        yield return null;
        Bounds b = fieldBounds.bounds;
        float maxZoom = 30f;
        SetPrivateField(cameraMovement, "maxZoom", maxZoom);
        float minZoom = 5f;
        SetPrivateField(cameraMovement, "minZoom", minZoom);

        cameraMovement.SetTargetZoom(maxZoom);
        cameraMovement.SetCurrentZoom(maxZoom);
        cameraMovement.SetTargetPosition(new Vector3(b.max.x - 2f, b.min.y, b.max.z - 2f));
        yield return null;

        SetPrivateField(cameraMovement, "zoomSpeed", 2000f);
        Set(mouse.scroll.y, 120f);
        yield return WaitFrames(12);
        Set(mouse.scroll.y, 0f);
        yield return WaitFrames(20);

        Assert.GreaterOrEqual(cameraMovement.GetCurrentZoom(), minZoom - 0.05f);
        AssertProjectedGroundCornersWithinBounds();
    }

    [UnityTest]
    [Category("CMS4")]
    public IEnumerator RotationNearBoundary()
    {
        yield return null;
        Bounds b = fieldBounds.bounds;

        cameraMovement.SetTargetPosition(new Vector3(b.max.x - 2f, b.min.y, b.max.z - 2f));
        yield return null;

        SetPrivateField(cameraMovement, "rotationSpeed", 180f);
        Press(keyboard.eKey);
        for (int i = 0; i < 15; i++)
        {
            AssertProjectedGroundCornersWithinBounds();
            yield return null;
        }
        Release(keyboard.eKey);

        for (int i = 0; i < 20; i++)
        {
            AssertProjectedGroundCornersWithinBounds();
            yield return null;
        }

        cameraMovement.SetTargetPosition(new Vector3(b.min.x + 2f, b.min.y, b.min.z + 2f));
        yield return null;

        Press(keyboard.qKey);
        for (int i = 0; i < 15; i++)
        {
            AssertProjectedGroundCornersWithinBounds();
            yield return null;
        }
        Release(keyboard.qKey);

        for (int i = 0; i < 20; i++)
        {
            AssertProjectedGroundCornersWithinBounds();
            yield return null;
        }
    }
}
