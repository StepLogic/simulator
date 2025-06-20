/**
 * Copyright (c) 2019-2021 LG Electronics, Inc.
 *
 * This software contains code licensed as described in LICENSE.
 *
 */

using UnityEngine;

public enum Arm { Off, On };

public interface IQuadDynamics:IVehicleDynamics
{
    Vector3 Velocity { get; }
    Vector3 AngularVelocity { get; }
    Transform BaseLink { get; }

    float RollInput { get; }
    float YawInput { get; }
    float ThrottleInput { get; }
    float PitchInput { get; }
    
    bool HandBrake { get; }
    float CurrentRPM { get; }
    float CurrentGear { get; }
    bool Reverse { get; }
    float WheelAngle { get; }
    float Speed { get; }
    float MaxSteeringAngle { get; set; }

    IgnitionStatus CurrentIgnitionStatus { get; set; }

    bool GearboxShiftUp();

    bool GearboxShiftDown();

    bool ShiftFirstGear();

    bool ShiftReverse();

    bool ToggleReverse();

    bool ShiftReverseAutoGearBox();

    bool ToggleIgnition();

    bool ToggleHandBrake();

    bool SetHandBrake(bool state);

    bool ForceReset(Vector3 pos, Quaternion rot);
}
