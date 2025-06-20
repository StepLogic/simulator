/**
 * Copyright (c) 2019 LG Electronics, Inc.
 *
 * This software contains code licensed as described in LICENSE.
 *
 */



public interface IVehicleFlightInputs:IVehicleInputs
{
    float RollInput { get; }
    float YawInput { get; }
    float ThrottleInput { get; }
    float PitchInput { get; }
}
