// /**
//  * Copyright (c) 2021 LG Electronics, Inc.
//  *
//  * This software contains code licensed as described in LICENSE.
//  *
//  */
//
// using System.Collections.Generic;
// using UnityEngine;
// using UnityEngine.Rendering.HighDefinition;
//
// /// <summary>
// /// The AgentZoneController class is responsible for managing and modifying
// /// the rendering layer mask of light layers for the associated GameObject and its children.
// /// It enables pushing and popping of light layer masks, as well as setting a specified light mask.
// /// </summary>
// public class AgentZoneController : MonoBehaviour
// {
//     /// <summary>
//     /// Represents the default lighting layer used for rendering purposes.
//     /// This variable holds the rendering layer mask indicating which light layer
//     /// is applied to the objects managed by the <see cref="AgentZoneController"/>.
//     /// </summary>
//     private RenderingLayerMask BornLightLayer = RenderingLayerMask.LightLayerDefault; //LightLayerEnum.LightLayer7;
//
//     /// <summary>
//     /// Represents the currently active light layer mask in the agent zone controller.
//     /// This variable stores a reference to the active <see cref="LightLayerTrigger"/> object,
//     /// which determines the rendering layer mask applied to child renderers.
//     /// It is used to dynamically control and update the light layer mask state.
//     /// </summary>
//     private LightLayerTrigger CurrentLightMask = null;
//
//     /// <summary>
//     /// A stack used to manage the rendering layer masks in the context of lighting and rendering settings.
//     /// </summary>
//     /// <remarks>
//     /// This stack is used to track active light layer triggers in a hierarchical manner.
//     /// It provides support for pushing and popping light layer triggers, enabling
//     /// dynamic control over rendering layer masks for associated renderers within the hierarchy.
//     /// </remarks>
//     private Stack<LightLayerTrigger> RenderMaskStack  = new Stack<LightLayerTrigger>();
//
//     /// <summary>
//     /// Initializes the AgentZoneController by setting up the initial light layer mask
//     /// and determining the appropriate light mask based on the agent's position.
//     /// This method is called when the script instance is being loaded.
//     /// </summary>
//     /// <remarks>
//     /// - Sets the initial light layer mask to the default.
//     /// - Finds all `LightLayerTrigger` components in the scene.
//     /// - Checks if the agent's current position is within any trigger's collider.
//     /// - Adjusts the light layer mask accordingly for the detected triggers.
//     /// </remarks>
//     private void Awake()
//     {
//         SetLightLayerMask(null);
//         
//         var triggers = FindObjectsOfType<LightLayerTrigger>();
//         foreach (var trigger in triggers)
//         {
//             var boxCollider = trigger.GetComponent<BoxCollider>();
//             if (boxCollider == null)
//                 continue;
//
//             if (IsPointWithinCollider(transform.position, boxCollider))
//             {
//                 PushLightLayerMask();
//                 SetLightLayerMask(trigger);
//             }
//         }
//     }
//
//     /// <summary>
//     /// Determines if a given point in world space resides within the bounds of a specified box collider.
//     /// </summary>
//     /// <param name="worldPoint">The point in world space to check against the collider.</param>
//     /// <param name="boxCollider">The box collider to test for containment of the point.</param>
//     /// <returns>Returns true if the point is within the box collider's boundaries in world space; otherwise, returns false.</returns>
//     private bool IsPointWithinCollider(Vector3 worldPoint, BoxCollider boxCollider)
//     {
//         var point = boxCollider.transform.InverseTransformPoint(worldPoint) - boxCollider.center;
//         var size = boxCollider.size;
//         var halfX = size.x * 0.5f;
//         var halfY = size.y * 0.5f;
//         var halfZ = size.z * 0.5f;
//         return point.x < halfX && point.x > -halfX && 
//                point.y < halfY && point.y > -halfY && 
//                point.z < halfZ && point.z > -halfZ;
//     }
//
//     /// <summary>
//     /// Pushes the current light layer mask, represented by the active LightLayerTrigger, onto the stack.
//     /// This method prevents redundant entries by checking if the current light mask already exists within the stack.
//     /// Use this method to save the current light mask state before applying a new mask, ensuring it can be restored later.
//     /// </summary>
//     public void PushLightLayerMask()
//     {
//         if (RenderMaskStack.Contains(CurrentLightMask))
//             return;
//
//         RenderMaskStack.Push(CurrentLightMask);
//     }
//
//     /// <summary>
//     /// Pops the top <see cref="LightLayerTrigger"/> from the rendering light mask stack
//     /// and updates the current light layer mask to reflect the new top of the stack.
//     /// </summary>
//     /// <remarks>
//     /// If the stack is empty, invoking this method will throw an exception. Ensure that
//     /// the stack is not empty by using <see cref="PushLightLayerMask"/> before calling this method.
//     /// This updates the rendering layer masks for all child <see cref="Renderer"/> components.
//     /// </remarks>
//     public void PopLightLayerMask()
//     {
//         SetLightLayerMask(RenderMaskStack.Pop());
//     }
//
//     /// <summary>
//     /// Sets the light layer mask to be used for rendering objects within the game object hierarchy.
//     /// Updates the rendering layers for all child renderers based on the specified trigger.
//     /// </summary>
//     /// <param name="trigger">
//     /// The LightLayerTrigger object that determines the new light layer mask.
//     /// If null, the default light layer is used.
//     /// </param>
//     public void SetLightLayerMask(LightLayerTrigger trigger)
//     {
//         var renderLightMask = trigger != null ? trigger.LightLayer : RenderingLayerMask.LightLayerDefault;
//         // Light layer is stored in the first 8 bit of the rendering layer mask.
//         Component[] renderers = GetComponentsInChildren<Renderer>();
//         foreach (Renderer r in renderers)
//         {
//             r.renderingLayerMask = (r.renderingLayerMask & 0xFFFFFF00) | (byte)renderLightMask;
//         }
//
//         CurrentLightMask = trigger;
//     }
// }
