using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

public class MainCameraMovementPLayModeTestsOld : InputTestFixture
{
    private GameObject cameraGO;
    private MainCameraMovement cameraMovement;
    private Camera cameraComponent;
    private BoxCollider fieldBounds;

    private Keyboard keyboard;
    private Mouse mouse;

    private InputAction moveAction;
    private InputAction zoomAction;
    private InputAction rotateAction;

    [SetUp]
    public override void Setup()
    {
        base.Setup();

        keyboard = InputSystem.AddDevice<Keyboard>();
        mouse = InputSystem.AddDevice<Mouse>();

        cameraGO = new GameObject("TestCamera");
        cameraComponent = cameraGO.AddComponent<Camera>();
        cameraMovement = cameraGO.AddComponent<MainCameraMovement>();

        GameObject boundsGO = new GameObject("FieldBounds");
        fieldBounds = boundsGO.AddComponent<BoxCollider>();
        fieldBounds.size = new Vector3(100f, 1f, 100f);
        fieldBounds.center = Vector3.zero;

        var inputAsset = ScriptableObject.CreateInstance<InputActionAsset>();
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

        actionMap.Enable();

        SetPrivateField(cameraMovement, "cam", cameraComponent);
        SetPrivateField(cameraMovement, "fieldBounds", fieldBounds);
        SetPrivateField(cameraMovement, "moveAction", InputActionReference.Create(moveAction));
        SetPrivateField(cameraMovement, "zoomAction", InputActionReference.Create(zoomAction));
        SetPrivateField(cameraMovement, "rotateAction", InputActionReference.Create(rotateAction));
    }

    [TearDown]
    public override void TearDown()
    {
        if (cameraGO != null) Object.DestroyImmediate(cameraGO);
        if (fieldBounds != null) Object.DestroyImmediate(fieldBounds.gameObject);

        moveAction.Disable();
        zoomAction.Disable();
        rotateAction.Disable();

        base.TearDown();
    }

    private void SetPrivateField(object target, string fieldName, object value)
    {
        var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        field?.SetValue(target, value);
    }

    [UnityTest]
    public IEnumerator Test_Input_W_MovesForward()
    {
        yield return null;
        Vector3 initial = cameraMovement.GetTargetPosition();
        Press(keyboard.wKey);
        yield return new WaitForSeconds(0.2f);
        Release(keyboard.wKey);
        Assert.Greater(cameraMovement.GetTargetPosition().z, initial.z, "Pressing W should move the camera forward (Z+)");
    }

    [UnityTest]
    public IEnumerator Test_Input_S_MovesBackward()
    {
        yield return null;
        Vector3 initial = cameraMovement.GetTargetPosition();
        Press(keyboard.sKey);
        yield return new WaitForSeconds(0.2f);
        Release(keyboard.sKey);
        Assert.Less(cameraMovement.GetTargetPosition().z, initial.z, "Pressing S should move the camera backward (Z-)");
    }

    [UnityTest]
    public IEnumerator Test_Input_A_MovesLeft()
    {
        yield return null;
        Vector3 initial = cameraMovement.GetTargetPosition();
        Press(keyboard.aKey);
        yield return new WaitForSeconds(0.2f);
        Release(keyboard.aKey);
        Assert.Less(cameraMovement.GetTargetPosition().x, initial.x, "Pressing A should move the camera left (X-)");
    }

    [UnityTest]
    public IEnumerator Test_Input_D_MovesRight()
    {
        yield return null;
        Vector3 initial = cameraMovement.GetTargetPosition();
        Press(keyboard.dKey);
        yield return new WaitForSeconds(0.2f);
        Release(keyboard.dKey);
        Assert.Greater(cameraMovement.GetTargetPosition().x, initial.x, "Pressing D should move the camera right (X+)");
    }

    [UnityTest]
    public IEnumerator Test_Input_Scroll_ZoomsIn()
    {
        yield return null;
        float initialZoom = cameraMovement.GetCurrentZoom();
        Set(mouse.scroll.y, 120f);
        yield return new WaitForSeconds(0.1f);
        Set(mouse.scroll.y, 0f);
        Assert.Less(cameraMovement.GetTargetZoom(), initialZoom, "Scrolling up should decrease the target zoom value (Zoom In).");
    }

    [UnityTest]
    public IEnumerator Test_Input_E_RotatesRight()
    {
        yield return null;
        float initialYaw = cameraMovement.GetCurrentYaw();
        Press(keyboard.eKey);
        yield return new WaitForSeconds(0.2f);
        Release(keyboard.eKey);
        Assert.Greater(cameraMovement.GetTargetYaw(), initialYaw, "Pressing E should increase the target yaw angle.");
    }

    [UnityTest]
    public IEnumerator Test_Input_Q_RotatesLeft()
    {
        yield return null;
        cameraMovement.SetCurrentYaw(180f);
        cameraMovement.SetTargetYaw(180f);
        Press(keyboard.qKey);
        yield return new WaitForSeconds(0.2f);
        Release(keyboard.qKey);
        Assert.Less(cameraMovement.GetTargetYaw(), 180f, "Pressing Q should decrease the target yaw angle.");
    }

    [UnityTest]
    public IEnumerator Test_Boundary_ClampX_Maximum()
    {
        yield return null;
        SetPrivateField(cameraMovement, "moveSpeed", 5000f);
        Press(keyboard.dKey);
        yield return new WaitForSeconds(0.3f);
        Release(keyboard.dKey);

        Vector3 targetPos = cameraMovement.GetTargetPosition();
        Bounds bounds = fieldBounds.bounds;
        Assert.LessOrEqual(targetPos.x, bounds.max.x, "The camera target must not exceed the maximum X boundary.");
    }

    [UnityTest]
    public IEnumerator Test_Boundary_ClampX_Minimum()
    {
        yield return null;
        SetPrivateField(cameraMovement, "moveSpeed", 5000f);
        Press(keyboard.aKey);
        yield return new WaitForSeconds(0.3f);
        Release(keyboard.aKey);

        Vector3 targetPos = cameraMovement.GetTargetPosition();
        Bounds bounds = fieldBounds.bounds;
        Assert.GreaterOrEqual(targetPos.x, bounds.min.x, "The camera target must not violate the minimum X boundary.");
    }

    [UnityTest]
    public IEnumerator Test_Boundary_ClampZ_Maximum()
    {
        yield return null;
        SetPrivateField(cameraMovement, "moveSpeed", 5000f);
        Press(keyboard.wKey);
        yield return new WaitForSeconds(0.3f);
        Release(keyboard.wKey);

        Vector3 targetPos = cameraMovement.GetTargetPosition();
        Bounds bounds = fieldBounds.bounds;
        Assert.LessOrEqual(targetPos.z, bounds.max.z, "The camera target must not exceed the maximum Z boundary.");
    }

    [UnityTest]
    public IEnumerator Test_Boundary_ClampZ_Minimum()
    {
        yield return null;
        SetPrivateField(cameraMovement, "moveSpeed", 5000f);
        Press(keyboard.sKey);
        yield return new WaitForSeconds(0.3f);
        Release(keyboard.sKey);

        Vector3 targetPos = cameraMovement.GetTargetPosition();
        Bounds bounds = fieldBounds.bounds;
        Assert.GreaterOrEqual(targetPos.z, bounds.min.z, "The camera target must not violate the minimum Z boundary.");
    }

    [UnityTest]
    public IEnumerator Test_Boundary_CornerClamp_StaysInBounds()
    {
        yield return null;
        SetPrivateField(cameraMovement, "moveSpeed", 5000f);
        Press(keyboard.wKey);
        Press(keyboard.dKey);
        yield return new WaitForSeconds(0.3f);
        Release(keyboard.wKey);
        Release(keyboard.dKey);

        Vector3 targetPos = cameraMovement.GetTargetPosition();
        Bounds bounds = fieldBounds.bounds;
        Assert.LessOrEqual(targetPos.x, bounds.max.x, "Corner test failed: X boundary exceeded!");
        Assert.LessOrEqual(targetPos.z, bounds.max.z, "Corner test failed: Z boundary exceeded!");
    }

    [UnityTest]
    public IEnumerator Test_Boundary_RotationInCorner_StaysInBounds()
    {
        yield return null;
        SetPrivateField(cameraMovement, "moveSpeed", 5000f);

        Press(keyboard.wKey);
        Press(keyboard.dKey);
        yield return new WaitForSeconds(0.3f);
        Release(keyboard.wKey);
        Release(keyboard.dKey);

        Bounds bounds = fieldBounds.bounds;
        Press(keyboard.eKey);

        float testDuration = 1.0f;
        float elapsed = 0f;

        while (elapsed < testDuration)
        {
            Vector3 currentTarget = cameraMovement.GetTargetPosition();
            Assert.LessOrEqual(currentTarget.x, bounds.max.x, $"Corner rotation test failed at X! Current Yaw: {cameraMovement.GetCurrentYaw()}");
            Assert.LessOrEqual(currentTarget.z, bounds.max.z, $"Corner rotation test failed at Z! Current Yaw: {cameraMovement.GetCurrentYaw()}");

            yield return null;
            elapsed += Time.deltaTime;
        }

        Release(keyboard.eKey);
    }
}

