/**
 * Copyright (c) 2019-2021 LG Electronics, Inc.
 *
 * This software contains code licensed as described in LICENSE.
 */

using UnityEngine;

public class QuadcopterSMI : MonoBehaviour, IQuadDynamics
{
    private Rigidbody RB;
    private IAgentController Controller;

    public Transform BaseLink { get { return BaseLinkTransform; } }
    public Transform BaseLinkTransform;

    public Vector3 Velocity => RB.linearVelocity;
    public Vector3 AngularVelocity => RB.angularVelocity;

    // Control inputs
    public float RollInput { get; private set; } = 0f;
    public float YawInput { get; private set; } = 0f;
    public float ThrottleInput { get; private set; } = 0f;
    public float PitchInput { get; private set; } = 0f;
    
    public float AccellInput { get; set; } = 0f;
    public float SteerInput { get; set; } = 0f;

    // Vehicle state
    public bool HandBrake { get; private set; } = false;
    public float CurrentRPM { get; private set; } = 0f;
    public float CurrentGear { get; private set; } = 1f;
    public bool Reverse { get; private set; } = false;
    public float WheelAngle { get; } = 0f; // Not applicable for quadcopter
    public float Speed { get { return RB.linearVelocity.magnitude; } }
    public float MaxSteeringAngle { get; set; } = 0f; // Not applicable for quadcopter
    public IgnitionStatus CurrentIgnitionStatus { get; set; } = IgnitionStatus.On;

    [Header("Quadcopter Settings")]
    public float MaxThrust = 10000f;
    public float MaxTorque = 5f;
    public float DragCoefficient = 0.1f;
    public float AngularDragCoefficient = 0.1f;
    public Vector3 CenterOfMass = new Vector3(0f, 0f, 0f);

    [Header("Motor Settings")]
    public float IdleRPM = 1000f;
    public float MaxRPM = 8000f;
    public float RPMAcceleration = 500f;
    public float RPMDeceleration = 300f;

    private void Awake()
    {
        RB = GetComponent<Rigidbody>();
        Controller = GetComponent<IAgentController>();
        
        RB.centerOfMass = CenterOfMass;
        RB.useGravity = true;
        RB.linearDamping = DragCoefficient;
        RB.angularDamping = AngularDragCoefficient;
    }

    private void FixedUpdate()
    {
        if (CurrentIgnitionStatus != IgnitionStatus.On)
        {
            CurrentRPM = Mathf.MoveTowards(CurrentRPM, 0f, RPMDeceleration * Time.fixedDeltaTime);
            return;
        }

        GetInput();
        UpdateRPM();
        ApplyForces();
    }

    private void GetInput()
    {
        if (Controller != null)
        {
            RollInput = Controller.RollInput;
            YawInput = Controller.YawInput;
            ThrottleInput = Controller.ThrottleInput;
            PitchInput = Controller.AccelInput; // Using AccelInput for pitch control
            
        }
    }

    private void UpdateRPM()
    {
        float targetRPM = Mathf.Lerp(IdleRPM, MaxRPM, ThrottleInput);
        CurrentRPM = Mathf.MoveTowards(CurrentRPM, targetRPM, 
            (CurrentRPM < targetRPM ? RPMAcceleration : RPMDeceleration) * Time.fixedDeltaTime);
    }

    private void ApplyForces()
    {
        // if (CurrentIgnitionStatus != IgnitionStatus.On)
        // {
        //     return;
        // }

        // Calculate thrust force based on RPM
        float thrustPercent = Mathf.InverseLerp(IdleRPM, MaxRPM, CurrentRPM);
        Vector3 thrust = transform.up * (MaxThrust * thrustPercent);
        RB.AddForce(thrust);

        // Apply torques for control
        Vector3 torque = new Vector3(
            RollInput * MaxTorque,  // Roll around X axis
            YawInput * MaxTorque,   // Yaw around Y axis
            PitchInput * MaxTorque  // Pitch around Z axis
        );
        RB.AddRelativeTorque(torque);

        // Apply air resistance
        // RB.AddForce(-RB.velocity * DragCoefficient);
        // RB.AddTorque(-RB.angularVelocity * AngularDragCoefficient);
    }

    // IQuadDynamics interface implementation - vehicle-specific methods
    public bool GearboxShiftUp() => true;
    public bool GearboxShiftDown() => true;
    public bool ShiftFirstGear() => true;
    public bool ShiftReverse() => true;
    public bool ToggleReverse() => true;
    public bool ShiftReverseAutoGearBox() => true;
    
    public bool ToggleIgnition()
    {
        CurrentIgnitionStatus = CurrentIgnitionStatus == IgnitionStatus.On ? IgnitionStatus.Off : IgnitionStatus.On;
        return true;
    }

    public bool ToggleHandBrake()
    {
        HandBrake = !HandBrake;
        return true;
    }

    public bool SetHandBrake(bool state)
    {
        HandBrake = state;
        return true;
    }

    public bool ForceReset(Vector3 pos, Quaternion rot)
    {
        RB.MovePosition(pos);
        RB.MoveRotation(rot);
        RB.linearVelocity = Vector3.zero;
        RB.angularVelocity = Vector3.zero;
        
        CurrentRPM = 0f;
        RollInput = 0f;
        YawInput = 0f;
        ThrottleInput = 0f;
        PitchInput = 0f;
        
        return true;
    }
}