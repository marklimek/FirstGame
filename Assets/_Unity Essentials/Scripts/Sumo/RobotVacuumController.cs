using UnityEngine;
using UnityEngine.InputSystem;

public class RobotVacuumController : MonoBehaviour
{
    [Header("Player Settings")]
    [Tooltip("Player 1 or 2")]
    public int playerIndex = 1;

    [Header("Movement Physics")]
    public float moveForce = 150f; // Significantly increased to easily overcome friction and drag
    public float rotationSpeed = 15f;
    public float maxVelocity = 7f;
    public float linearDrag = 2.0f;
    public float angularDrag = 5f;
    public float mass = 3f;

    [Header("Sumo Pushing Physics")]
    [Tooltip("Continuous force multiplier applied when pushing the other player")]
    public float continuousPushMultiplier = 1.5f;

    private Rigidbody rb;
    private Vector2 inputDirection;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.mass = mass;
            rb.linearDamping = linearDrag;
            rb.angularDamping = angularDrag;
            // Freeze X and Z rotations to prevent tipping over
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        // Apply a highly-controlled Physics Material for sumo wrestling grip
        var colliders = GetComponentsInChildren<Collider>();
        PhysicsMaterial sumoMat = new PhysicsMaterial("SumoPhysicsMaterial")
        {
            dynamicFriction = 0.4f, // Moderate friction for smooth movement and solid grip
            staticFriction = 0.4f,
            frictionCombine = PhysicsMaterialCombine.Average,
            bounciness = 0f, // Completely non-bouncy for realistic push dynamics
            bounceCombine = PhysicsMaterialCombine.Minimum
        };

        foreach (var col in colliders)
        {
            col.sharedMaterial = sumoMat;
        }
    }

    void Update()
    {
        ReadInputs();
    }

    void FixedUpdate()
    {
        if (rb == null) return;

        Vector3 moveDir = new Vector3(inputDirection.x, 0f, inputDirection.y);

        if (moveDir.magnitude > 0.05f)
        {
            // Normalize to prevent faster diagonal movement
            moveDir = moveDir.normalized;

            // Apply movement force
            rb.AddForce(moveDir * moveForce, ForceMode.Force);

            // Smoothly rotate towards the movement direction
            Quaternion targetRotation = Quaternion.LookRotation(moveDir);
            rb.MoveRotation(Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime));
        }

        // Limit the velocity on the horizontal plane
        Vector3 flatVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
        if (flatVelocity.magnitude > maxVelocity)
        {
            Vector3 limitedVel = flatVelocity.normalized * maxVelocity;
            rb.linearVelocity = new Vector3(limitedVel.x, rb.linearVelocity.y, limitedVel.z);
        }
    }

    private void ReadInputs()
    {
        float horizontal = 0f;
        float vertical = 0f;

        if (playerIndex == 1)
        {
            // Keyboard (WASD)
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed) vertical += 1f;
                if (keyboard.sKey.isPressed) vertical -= 1f;
                if (keyboard.aKey.isPressed) horizontal -= 1f;
                if (keyboard.dKey.isPressed) horizontal += 1f;
            }

            // Gamepad 1
            if (Gamepad.all.Count > 0)
            {
                var gamepad = Gamepad.all[0];
                Vector2 stick = gamepad.leftStick.ReadValue();
                if (stick.magnitude > 0.15f)
                {
                    horizontal = stick.x;
                    vertical = stick.y;
                }
            }
        }
        else if (playerIndex == 2)
        {
            // Keyboard (Arrows)
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.upArrowKey.isPressed) vertical += 1f;
                if (keyboard.downArrowKey.isPressed) vertical -= 1f;
                if (keyboard.leftArrowKey.isPressed) horizontal -= 1f;
                if (keyboard.rightArrowKey.isPressed) horizontal += 1f;
            }

            // Gamepad 2 (or Gamepad 1 Right Stick if only 1 gamepad is connected)
            if (Gamepad.all.Count > 0)
            {
                if (Gamepad.all.Count > 1)
                {
                    var gamepad = Gamepad.all[1];
                    Vector2 stick = gamepad.leftStick.ReadValue();
                    if (stick.magnitude > 0.15f)
                    {
                        horizontal = stick.x;
                        vertical = stick.y;
                    }
                }
                else
                {
                    var gamepad = Gamepad.all[0];
                    Vector2 stick = gamepad.rightStick.ReadValue();
                    if (stick.magnitude > 0.15f)
                    {
                        horizontal = stick.x;
                        vertical = stick.y;
                    }
                }
            }
        }

        inputDirection = new Vector2(horizontal, vertical);
    }

    private void OnCollisionStay(Collision collision)
    {
        // Detect continuous contact with the other player
        RobotVacuumController otherPlayer = collision.gameObject.GetComponentInParent<RobotVacuumController>();
        if (otherPlayer != null)
        {
            Rigidbody otherRb = otherPlayer.GetComponent<Rigidbody>();
            if (otherRb != null)
            {
                Vector3 moveDir = new Vector3(inputDirection.x, 0f, inputDirection.y);
                if (moveDir.magnitude > 0.05f)
                {
                    moveDir.Normalize();

                    // Calculate direction from our root to the other player's root (much more robust)
                    Vector3 toOther = (otherRb.transform.position - rb.transform.position);
                    toOther.y = 0f; // Keep on flat plane
                    toOther.Normalize();

                    // Check if we are actively steering towards them
                    float dot = Vector3.Dot(moveDir, toOther);
                    if (dot > 0.2f) // Moving generally in their direction
                    {
                        // Apply a continuous sumo push force
                        float pushForce = moveForce * continuousPushMultiplier * dot;
                        otherRb.AddForce(toOther * pushForce, ForceMode.Force);
                    }
                }
            }
        }
    }
}
