
using UnityEngine;
using System.Collections.Generic;
using Simulator;
using Simulator.Api;
public class FlightController : AgentController
{
    
    private IVehicleDynamics Dynamics;
    private VehicleActions Actions;
    private IAgentController Controller;
    private List<IVehicleFlightInputs> Inputs = new List<IVehicleFlightInputs>();

    private Vector3 InitialPosition;
    private Quaternion InitialRotation;
    private Vector3 LastRBPosition;
    private Vector3 SimpleVelocity;
    private Vector3 SimpleAcceleration;

    public override Vector3 Velocity => SimpleVelocity;
    public override Vector3 Acceleration => SimpleAcceleration;

    private float TurnSignalTriggerThreshold = 0.2f;
    private float TurnSignalOffThreshold = 0.1f;
    private bool ResetTurnIndicator = false;

    // api do not remove
    private bool Sticky = false;
    private float StickyYaw;
    private float StickyThrottle;
    private float StickyRoll;
    private float StickyPitch;
    public void Update()
    {
        UpdateInput();
        UpdateLights();
    }

    public void FixedUpdate()
    {
        
        //vehicle model
        UpdateInputAPI();

        if (Time.fixedDeltaTime > 0)
        {
            var previousVelocity = SimpleVelocity;
            var position = transform.position;
            SimpleVelocity = (position - LastRBPosition) / Time.fixedDeltaTime;
            SimpleAcceleration = SimpleVelocity - previousVelocity;
            LastRBPosition = position;
        }
    }

    public override void Init()
    {
        Dynamics = GetComponent<IVehicleDynamics>();
        Actions = GetComponent<VehicleActions>();
        Controller = GetComponent<IAgentController>();
        Inputs.AddRange(GetComponentsInChildren<IVehicleFlightInputs>());
        InitialPosition = transform.position;
        InitialRotation = transform.rotation;
    }

    private void UpdateInput()
    {
        if (Sticky)
        {
            return;
        }

        RollInput = YawInput = PitchInput = ThrottleInput = 0f;

        // get all inputs
        foreach (var input in Inputs)
        {
            RollInput += input.RollInput;
            YawInput += input.YawInput;
            ThrottleInput += input.ThrottleInput;
            PitchInput += input.PitchInput;
        }

        // clamp if over
        RollInput = Mathf.Clamp(RollInput, -1f, 1f);
        YawInput = Mathf.Clamp(YawInput, -1f, 1f);
        PitchInput = Mathf.Clamp(PitchInput, -1f, 1f);
        ThrottleInput = Mathf.Clamp01(ThrottleInput); // TODO use for all input types just wheel now
    }

    private void UpdateInputAPI()
    {
        if (!Sticky)
        {
            
            RollInput = YawInput = PitchInput = ThrottleInput = 0f;

            // get all inputs
            // foreach (var input in Inputs)
            // {
            RollInput += StickyRoll;
            YawInput += StickyYaw;
            ThrottleInput += StickyThrottle;
            PitchInput += StickyPitch;
            // }

            // clamp if over
            RollInput = Mathf.Clamp(RollInput, -1f, 1f);
            YawInput = Mathf.Clamp(YawInput, -1f, 1f);
            PitchInput = Mathf.Clamp(PitchInput, -1f, 1f);
            ThrottleInput = Mathf.Clamp01(ThrottleInput); // TODO use for all input types just wheel now
        }

        RollInput = StickyRoll;
        YawInput = StickyYaw;
        ThrottleInput = StickyThrottle;
        PitchInput = StickyPitch;
    }

    private void UpdateLights()
    {
        // if (Actions == null)
        // {
        //     return;
        // }
        //
        // // brakes
        // if (AccelInput < 0 || BrakeInput > 0)
        // {
        //     Actions.BrakeLights = true;
        // }
        // else
        // {
        //     Actions.BrakeLights = false;
        // }
        //
        // // reverse
        // Actions.ReverseLights = Dynamics.Reverse;
        //
        // // turn indicator reset on turn
        // if (Actions.LeftTurnSignal)
        // {
        //     if (ResetTurnIndicator)
        //     {
        //         if (SteerInput > -TurnSignalOffThreshold)
        //         {
        //             Actions.LeftTurnSignal = ResetTurnIndicator = false;
        //         }
        //
        //     }
        //     else
        //     {
        //         if (SteerInput < -TurnSignalTriggerThreshold)
        //         {
        //             ResetTurnIndicator = true;
        //         }
        //     }
        // }
        //
        // if (Actions.RightTurnSignal)
        // {
        //     if (ResetTurnIndicator)
        //     {
        //         if (SteerInput < TurnSignalOffThreshold)
        //         {
        //             Actions.RightTurnSignal = ResetTurnIndicator = false;
        //         }
        //     }
        //     else
        //     {
        //         if (SteerInput > TurnSignalTriggerThreshold)
        //         {
        //             ResetTurnIndicator = true;
        //         }
        //     }
        // }
    }

    public override void ResetPosition()
    {
        if (Dynamics == null)
        {
            return;
        }
        Dynamics.ForceReset(InitialPosition, InitialRotation);
    }

    public override void ResetSavedPosition(Vector3 pos, Quaternion rot)
    {
        if (Dynamics == null)
        {
            return;
        }

        Dynamics.ForceReset(pos, rot);
    }

    // api
    public override void ApplyControl(bool sticky, float steering, float acceleration)
    {
    // ApplyFlightControl();
    }

    public  void ApplyFlightControl(bool sticky, float yaw, float roll,float pitch,float throttle)
    {
        this.Sticky = sticky;
        StickyYaw = yaw;
        StickyThrottle = throttle;
        StickyRoll = roll;
        StickyPitch = pitch;
    }

    public void ResetStickyControl()
    {
        Sticky = false;
    }

    void OnCollisionEnter(Collision collision)
    {
        int layerMask = LayerMask.GetMask("Obstacle", "Agent", "Pedestrian", "NPC");
        int layer = collision.gameObject.layer;
        string otherLayer = LayerMask.LayerToName(layer);
        var otherRB = collision.gameObject.GetComponent<IAgentController>();
        var otherVel = otherRB != null ? otherRB.Velocity : Vector3.zero;
        if ((layerMask & (1 << layer)) != 0)
        {
            ApiManager.Instance?.AddCollision(gameObject, collision.gameObject, collision);
            SimulatorManager.Instance.AnalysisManager.IncrementEgoCollision(Controller.GTID, transform.position, Dynamics.Velocity, otherVel, otherLayer);
        }
    }

    private void OnTriggerEnter(Collider collision)
    {
        int layerMask = LayerMask.GetMask("Obstacle", "Agent", "Pedestrian", "NPC");
        int layer = collision.gameObject.layer;
        string otherLayer = LayerMask.LayerToName(layer);
        var otherRB = collision.gameObject.GetComponent<IAgentController>();
        var otherVel = otherRB != null ? otherRB.Velocity : Vector3.zero;
        if ((layerMask & (1 << layer)) != 0)
        {
            ApiManager.Instance?.AddCollision(gameObject, collision.gameObject);
            SimulatorManager.Instance.AnalysisManager.IncrementEgoCollision(Controller.GTID, transform.position, Dynamics.Velocity, otherVel, otherLayer);
        }
    }
}
