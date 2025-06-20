/**
 * Copyright (c) 2021 LG Electronics, Inc.
 *
 * This software contains code licensed as described in LICENSE.
 *
 */

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.Rendering.RenderGraphModule;
using System;
using System.Reflection;
using System.Linq;

namespace Simulator.Utilities
{
    public static class HDRenderPipelineHelper
    {
        // Cache reflection info for better performance
        private static Type s_HDRenderPipelineType;
        private static Type s_StencilUsageType;
        private static FieldInfo s_MSAASamplesField;
        private static FieldInfo s_IsDepthBufferCopyValidField;
        private static FieldInfo s_EnableRenderGraphField;
        private static FieldInfo s_SkyManagerField;
        private static FieldInfo s_ShaderVariablesGlobalCBField;
        private static FieldInfo s_CustomPassColorBufferField;
        private static FieldInfo s_CustomPassDepthBufferField;
        private static FieldInfo s_CurrentDebugDisplaySettingsField;
        private static MethodInfo s_GetCurrentSunLightMethod;
        private static MethodInfo s_RenderSkyMethod;
        private static int s_ShaderVariablesGlobalID;
        private static event Action<CommandBuffer, float> s_onRenderShadowMap;
        private static event Action<GBufferRenderData> s_onRenderGBuffer;
        // Cached stencil usage values
        private static int s_RequiresDeferredLighting;
        private static int s_SubsurfaceScattering;
        private static int s_TraceReflectionRay;

        // Cached reflection info for LightFeatureFlags
        private static Type s_LightFeatureFlagsType;
        private static int s_DirectionalLightFlag; // Value of LightFeatureFlags.Directional

        // Cached reflection info for HDShadowUtils
        private static Type s_HDShadowUtilsType;
        private static MethodInfo s_AsfloatMethod;

        static HDRenderPipelineHelper()
        {
            InitializeReflection();
        }

        private static void InitializeReflection()
        {
            s_HDRenderPipelineType = typeof(HDRenderPipeline);
            
            // Initialize stencil usage reflection
            InitializeStencilUsageReflection();
            
            // Initialize LightFeatureFlags reflection
            InitializeLightFeatureFlagsReflection();

            // Initialize HDShadowUtils reflection
            InitializeHDShadowUtilsReflection();

            // Get private fields
            s_MSAASamplesField = s_HDRenderPipelineType.GetField("m_MSAASamples", 
                BindingFlags.NonPublic | BindingFlags.Instance);
            s_IsDepthBufferCopyValidField = s_HDRenderPipelineType.GetField("m_IsDepthBufferCopyValid", 
                BindingFlags.NonPublic | BindingFlags.Instance);
            s_EnableRenderGraphField = s_HDRenderPipelineType.GetField("m_EnableRenderGraph", 
                BindingFlags.NonPublic | BindingFlags.Instance);
            s_SkyManagerField = s_HDRenderPipelineType.GetField("m_SkyManager", 
                BindingFlags.NonPublic | BindingFlags.Instance);
            s_ShaderVariablesGlobalCBField = s_HDRenderPipelineType.GetField("m_ShaderVariablesGlobalCB", 
                BindingFlags.NonPublic | BindingFlags.Instance);
            s_CustomPassColorBufferField = s_HDRenderPipelineType.GetField("m_CustomPassColorBuffer", 
                BindingFlags.NonPublic | BindingFlags.Instance);
            s_CustomPassDepthBufferField = s_HDRenderPipelineType.GetField("m_CustomPassDepthBuffer", 
                BindingFlags.NonPublic | BindingFlags.Instance);
            s_CurrentDebugDisplaySettingsField = s_HDRenderPipelineType.GetField("m_CurrentDebugDisplaySettings", 
                BindingFlags.NonPublic | BindingFlags.Instance);

            // Get private methods
            s_GetCurrentSunLightMethod = s_HDRenderPipelineType.GetMethod("GetCurrentSunLight", 
                BindingFlags.NonPublic | BindingFlags.Instance);
            s_RenderSkyMethod = s_HDRenderPipelineType.GetMethod("RenderSky", 
                BindingFlags.NonPublic | BindingFlags.Instance, null, 
                new Type[] { typeof(HDCamera), typeof(CommandBuffer) }, null);

            // Get HDShaderIDs._ShaderVariablesGlobal using reflection
            try
            {
                // Try to find HDShaderIDs type
                Type hdShaderIDsType = null;
                
                // Search in all loaded assemblies for HDShaderIDs
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    hdShaderIDsType = assembly.GetType("UnityEngine.Rendering.HighDefinition.HDShaderIDs");
                    if (hdShaderIDsType != null) break;
                }

                if (hdShaderIDsType != null)
                {
                    FieldInfo shaderVariablesGlobalField = hdShaderIDsType.GetField("_ShaderVariablesGlobal",
                        BindingFlags.Public | BindingFlags.Static);
                    
                    if (shaderVariablesGlobalField != null)
                    {
                        s_ShaderVariablesGlobalID = (int)shaderVariablesGlobalField.GetValue(null);
                    }
                    else
                    {
                        // Fallback: try to get it by name
                        s_ShaderVariablesGlobalID = Shader.PropertyToID("_ShaderVariablesGlobal");
                    }
                }
                else
                {
                    // Fallback: use Shader.PropertyToID
                    s_ShaderVariablesGlobalID = Shader.PropertyToID("_ShaderVariablesGlobal");
                }
            }
            catch
            {
                // Final fallback
                s_ShaderVariablesGlobalID = Shader.PropertyToID("_ShaderVariablesGlobal");
            }
        }

        private static void InitializeStencilUsageReflection()
        {
            try
            {
                // Search for StencilUsage enum in all loaded assemblies
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    s_StencilUsageType = assembly.GetType("UnityEngine.Rendering.HighDefinition.StencilUsage");
                    if (s_StencilUsageType != null) break;
                }

                if (s_StencilUsageType != null && s_StencilUsageType.IsEnum)
                {
                    // Get enum values using reflection
                    s_RequiresDeferredLighting = (int)Enum.Parse(s_StencilUsageType, "RequiresDeferredLighting");
                    s_SubsurfaceScattering = (int)Enum.Parse(s_StencilUsageType, "SubsurfaceScattering");
                    s_TraceReflectionRay = (int)Enum.Parse(s_StencilUsageType, "TraceReflectionRay");
                }
                else
                {
                    // Fallback values based on typical HDRP stencil usage patterns
                    Debug.LogWarning("StencilUsage enum not found, using fallback values");
                    s_RequiresDeferredLighting = 1;
                    s_SubsurfaceScattering = 2;
                    s_TraceReflectionRay = 4;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to initialize StencilUsage reflection: {ex.Message}. Using fallback values.");
                // Fallback values
                s_RequiresDeferredLighting = 1;
                s_SubsurfaceScattering = 2;
                s_TraceReflectionRay = 4;
            }
        }

        private static void InitializeLightFeatureFlagsReflection()
        {
            try
            {
                // Search for LightFeatureFlags enum in all loaded assemblies
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    s_LightFeatureFlagsType = assembly.GetType("UnityEngine.Rendering.HighDefinition.LightFeatureFlags");
                    if (s_LightFeatureFlagsType != null) break;
                }

                if (s_LightFeatureFlagsType != null && s_LightFeatureFlagsType.IsEnum)
                {
                    s_DirectionalLightFlag = (int)Enum.Parse(s_LightFeatureFlagsType, "Directional");
                }
                else
                {
                    Debug.LogWarning("LightFeatureFlags enum not found, using fallback value for Directional.");
                    // Fallback value for Directional, based on common HDRP internal values
                    s_DirectionalLightFlag = 1; 
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to initialize LightFeatureFlags reflection: {ex.Message}. Using fallback value for Directional.");
                s_DirectionalLightFlag = 1;
            }
        }

        private static void InitializeHDShadowUtilsReflection()
        {
            try
            {
                // Search for HDShadowUtils type in all loaded assemblies
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    s_HDShadowUtilsType = assembly.GetType("UnityEngine.Rendering.HighDefinition.HDShadowUtils");
                    if (s_HDShadowUtilsType != null) break;
                }

                if (s_HDShadowUtilsType != null)
                {
                    // Get the static Asfloat method that takes a uint
                    s_AsfloatMethod = s_HDShadowUtilsType.GetMethod("Asfloat", 
                        BindingFlags.Public | BindingFlags.Static, null, new Type[] { typeof(uint) }, null);
                }
                else
                {
                    Debug.LogWarning("HDShadowUtils type not found. Cannot use Asfloat method.");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to initialize HDShadowUtils reflection: {ex.Message}.");
            }
        }

        public struct GBufferRenderData
        {
            public RenderGraphContext context;
            public HDCamera camera;
            public RenderTargetIdentifier[] gBuffer;
            public RTHandle depthBuffer;
            public RTHandle customPassColorBuffer;
            public RTHandle customPassDepthBuffer;
        }

        public static float UnlitShadowsFilter
        {
            get
            {
                // Temporarily disable punctual and area light shadows due to artifacts (probably shadow bias)
                const uint exponent = 0b10000000;
                const uint mantissa = 0x007FFFFF;

                uint finalFlag = 0x00000000;
                // Use the reflected value for Directional
                finalFlag |= (uint)s_DirectionalLightFlag; 
                finalFlag &= mantissa;
                finalFlag |= exponent;

                if (s_AsfloatMethod != null)
                {
                    // Invoke the Asfloat method using reflection
                    // The first argument is 'null' because it's a static method
                    return (float)s_AsfloatMethod.Invoke(null, new object[] { finalFlag });
                }
                else
                {
                    // Fallback if Asfloat method couldn't be found
                    Debug.LogError("HDShadowUtils.Asfloat method not available via reflection. Returning 0.0f.");
                    return 0.0f; // Or another appropriate fallback value
                }
            }
        }

        private static HDRenderPipeline GetHDRP()
        {
            return RenderPipelineManager.currentPipeline as HDRenderPipeline;
        }

        /// <summary>
        /// Stencil ref that should be used when rendering geometry to GBuffer.
        /// </summary>
        public static int StencilRefGBuffer => s_RequiresDeferredLighting;

        /// <summary>
        /// Stencil write mask that should be used when rendering geometry to GBuffer.
        /// </summary>
        public static int StencilWriteMaskGBuffer =>
            s_RequiresDeferredLighting | s_SubsurfaceScattering | s_TraceReflectionRay;

        // public static event Action<CommandBuffer, float> OnRenderShadowMap
        // {
        //     add => GetHDRP().OnRenderShadowMap += value;
        //     remove => GetHDRP().OnRenderShadowMap -= value;
        // }
        /// <summary>
        /// Event called after GBuffer pass in Shader Graph is done.
        /// </summary>
        // public static event Action<GBufferRenderData> OnRenderGBuffer
        // {
        //     add => GetHDRP().OnRenderGBuffer += value;
        //     remove => GetHDRP().OnRenderGBuffer -= value;
        // }
        // Modified events: these are now events owned by HDRenderPipelineHelper
        public static event Action<CommandBuffer, float> OnRenderShadowMap
        {
            add => s_onRenderShadowMap += value;    // Correct: adding to our internal delegate
            remove => s_onRenderShadowMap -= value; // Correct: removing from our internal delegate
        }

        /// <summary>
        /// Event called after GBuffer pass in Shader Graph is done.
        /// </summary>
        public static event Action<GBufferRenderData> OnRenderGBuffer
        {
            add => s_onRenderGBuffer += value;      // Correct: adding to our internal delegate
            remove => s_onRenderGBuffer -= value;   // Correct: removing from our internal delegate
        }

        /// <summary>
        /// Gets the default camera frame settings from the HDRenderPipeline.
        /// </summary>
        public static FrameSettings GetDefaultCameraFrameSettings(HDRenderPipeline hdrp)
        {
            // Get the HDRP asset from GraphicsSettings
            var hdrpAsset = GraphicsSettings.defaultRenderPipeline as HDRenderPipelineAsset;
            if (hdrpAsset == null)
                throw new InvalidOperationException("HDRenderPipelineAsset not found in GraphicsSettings");

            try
            {
                // Try newer HDRP API first
                var renderPipelineSettings = hdrpAsset.currentPlatformRenderPipelineSettings;
                
                // Try to get cameraFrameSettings using reflection to handle different HDRP versions
                Type settingsType = renderPipelineSettings.GetType();
                
                // Try direct property access first
                PropertyInfo cameraFrameSettingsProperty = settingsType.GetProperty("cameraFrameSettings", 
                    BindingFlags.Public | BindingFlags.Instance);
                if (cameraFrameSettingsProperty != null)
                {
                    return (FrameSettings)cameraFrameSettingsProperty.GetValue(renderPipelineSettings);
                }
                
                // Try field access
                FieldInfo cameraFrameSettingsField = settingsType.GetField("cameraFrameSettings", 
                    BindingFlags.Public | BindingFlags.Instance);
                if (cameraFrameSettingsField != null)
                {
                    return (FrameSettings)cameraFrameSettingsField.GetValue(renderPipelineSettings);
                }
                
                // Try other possible property names for different HDRP versions
                string[] possibleNames = { 
                    "defaultCameraFrameSettings", 
                    "cameraSettings", 
                    "frameSettings",
                    "defaultFrameSettings"
                };
                
                foreach (string propName in possibleNames)
                {
                    PropertyInfo prop = settingsType.GetProperty(propName, BindingFlags.Public | BindingFlags.Instance);
                    if (prop != null && prop.PropertyType == typeof(FrameSettings))
                    {
                        return (FrameSettings)prop.GetValue(renderPipelineSettings);
                    }
                    
                    FieldInfo field = settingsType.GetField(propName, BindingFlags.Public | BindingFlags.Instance);
                    if (field != null && field.FieldType == typeof(FrameSettings))
                    {
                        return (FrameSettings)field.GetValue(renderPipelineSettings);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to get camera frame settings from render pipeline settings: {ex.Message}");
            }

            // Fallback: Try to get default frame settings directly from the asset
            try
            {
                // Try to access defaultFrameSettings from the asset itself
                Type assetType = hdrpAsset.GetType();
                PropertyInfo defaultFrameSettingsProperty = assetType.GetProperty("defaultFrameSettings", 
                    BindingFlags.Public | BindingFlags.Instance);
                if (defaultFrameSettingsProperty != null)
                {
                    return (FrameSettings)defaultFrameSettingsProperty.GetValue(hdrpAsset);
                }
                
                FieldInfo defaultFrameSettingsField = assetType.GetField("defaultFrameSettings", 
                    BindingFlags.Public | BindingFlags.Instance);
                if (defaultFrameSettingsField != null)
                {
                    return (FrameSettings)defaultFrameSettingsField.GetValue(hdrpAsset);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to get default frame settings from asset: {ex.Message}");
            }

            // Final fallback: Create a default FrameSettings
            Debug.LogWarning("Could not retrieve frame settings from HDRP asset, using default constructor");
            return new FrameSettings();
        }

        /// <summary>
        /// Gets MSAA samples currently used by the render pipeline.
        /// </summary>
        public static MSAASamples GetMSAASamples(HDRenderPipeline hdrp)
        {
            if (s_MSAASamplesField == null)
                throw new InvalidOperationException("m_MSAASamples field not found");

            return (MSAASamples)s_MSAASamplesField.GetValue(hdrp);
        }

        /// <summary>
        /// Marks current copy of depth buffer as invalid.
        /// </summary>
        public static void InvalidateDepthBufferCopy(HDRenderPipeline hdrp)
        {
            if (s_IsDepthBufferCopyValidField == null)
                throw new InvalidOperationException("m_IsDepthBufferCopyValid field not found");

            s_IsDepthBufferCopyValidField.SetValue(hdrp, false);
        }

        /// <summary>
        /// Queues sky render for given camera.
        /// </summary>
        public static void ForceRenderSky(HDRenderPipeline hdrp, HDCamera camera, CommandBuffer cmd, RTHandle colorBuffer, RTHandle depthBuffer)
        {
            if (s_EnableRenderGraphField == null || s_SkyManagerField == null)
                throw new InvalidOperationException("Required fields not found");

            bool enableRenderGraph = (bool)s_EnableRenderGraphField.GetValue(hdrp);
            
            if (enableRenderGraph)
            {
                object skyManager = s_SkyManagerField.GetValue(hdrp);
                object currentSunLight = s_GetCurrentSunLightMethod?.Invoke(hdrp, null);
                object debugDisplaySettings = s_CurrentDebugDisplaySettingsField?.GetValue(hdrp);

                // Call SkyManager.RenderSky using reflection
                Type skyManagerType = skyManager.GetType();
                MethodInfo renderSkyMethod = skyManagerType.GetMethod("RenderSky", 
                    BindingFlags.Public | BindingFlags.Instance);
                
                if (renderSkyMethod != null)
                {
                    renderSkyMethod.Invoke(skyManager, new object[] 
                    { 
                        camera, currentSunLight, colorBuffer, depthBuffer, debugDisplaySettings, cmd 
                    });
                }
            }
            else
            {
                s_RenderSkyMethod?.Invoke(hdrp, new object[] { camera, cmd });
            }
        }

        /// <summary>
        /// Updates parameters in global shader variables CBuffer for cubemap rendering.
        /// </summary>
        public static void SetupGlobalParamsForCubemap(HDRenderPipeline hdrp, CommandBuffer cmd, HDCamera hdCamera, int cubemapSize, out Matrix4x4 proj)
        {
            if (s_ShaderVariablesGlobalCBField == null)
                throw new InvalidOperationException("m_ShaderVariablesGlobalCB field not found");

            object shaderVariablesGlobalCB = s_ShaderVariablesGlobalCBField.GetValue(hdrp);
            SetupGlobalParamsForCubemapInternal(hdrp, cmd, hdCamera, cubemapSize, shaderVariablesGlobalCB, out proj);
        }

        private static void SetupGlobalParamsForCubemapInternal(HDRenderPipeline hdrp, CommandBuffer cmd, HDCamera hdCamera, int cubemapSize, object cb, out Matrix4x4 proj)
        {
            var gpuView = hdCamera.camera.worldToCameraMatrix;
            if (ShaderConfig.s_CameraRelativeRendering != 0)
                gpuView.SetColumn(3, new Vector4(0, 0, 0, 1));
            var cubeProj = Matrix4x4.Perspective(90.0f, 1.0f, hdCamera.camera.nearClipPlane, hdCamera.camera.farClipPlane);
            proj = cubeProj;
            var gpuProj = GL.GetGPUProjectionMatrix(cubeProj, false);
            var vp = gpuProj * gpuView;

            // Use reflection to set fields on ShaderVariablesGlobal
            Type cbType = cb.GetType();
            SetField(cbType, cb, "_ViewMatrix", gpuView);
            SetField(cbType, cb, "_InvViewMatrix", gpuView.inverse);
            SetField(cbType, cb, "_ProjMatrix", gpuProj);
            SetField(cbType, cb, "_InvProjMatrix", gpuProj.inverse);
            SetField(cbType, cb, "_ViewProjMatrix", vp);
            SetField(cbType, cb, "_InvViewProjMatrix", vp.inverse);
            SetField(cbType, cb, "_CameraViewProjMatrix", vp);
            SetField(cbType, cb, "_ScreenSize", new Vector4(cubemapSize, cubemapSize, 1f / cubemapSize, 1f / cubemapSize));

            object shaderVariablesGlobalCB = s_ShaderVariablesGlobalCBField.GetValue(hdrp);
            PushGlobalConstantBuffer(cmd, shaderVariablesGlobalCB, s_ShaderVariablesGlobalID);
        }

        // Helper method to push constant buffer using reflection
        private static void PushGlobalConstantBuffer(CommandBuffer cmd, object constantBuffer, int shaderId)
        {
            // Use reflection to call the generic PushGlobal method
            Type constantBufferType = constantBuffer.GetType();
            
            // Be more specific about which PushGlobal overload we want
            Type[] parameterTypes = { typeof(CommandBuffer), constantBufferType, typeof(int) };
            MethodInfo pushGlobalMethod = typeof(ConstantBuffer).GetMethod("PushGlobal", 
                BindingFlags.Public | BindingFlags.Static, null, parameterTypes, null);
            
            if (pushGlobalMethod != null)
            {
                // Make generic method with the actual constant buffer type
                MethodInfo genericMethod = pushGlobalMethod.MakeGenericMethod(constantBufferType);
                genericMethod.Invoke(null, new object[] { cmd, constantBuffer, shaderId });
            }
            else
            {
                // Fallback: try to find any PushGlobal method that matches our signature
                var methods = typeof(ConstantBuffer).GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .Where(m => m.Name == "PushGlobal" && m.IsGenericMethodDefinition);
                
                foreach (var method in methods)
                {
                    try
                    {
                        var parameters = method.GetParameters();
                        if (parameters.Length == 3 && 
                            parameters[0].ParameterType == typeof(CommandBuffer) &&
                            parameters[2].ParameterType == typeof(int))
                        {
                            MethodInfo genericMethod = method.MakeGenericMethod(constantBufferType);
                            genericMethod.Invoke(null, new object[] { cmd, constantBuffer, shaderId });
                            return;
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"Failed to invoke PushGlobal method: {ex.Message}");
                        continue;
                    }
                }
                
                Debug.LogError("Could not find suitable PushGlobal method overload");
            }
        }

        /// <summary>
        /// Updates shader variables in ShaderVariablesGlobal CBuffer.
        /// </summary>
        public static void UpdateShaderVariablesForCamera(HDRenderPipeline hdrp, CommandBuffer cmd, HDCamera camera)
        {
            if (s_ShaderVariablesGlobalCBField == null)
                throw new InvalidOperationException("m_ShaderVariablesGlobalCB field not found");

            object shaderVariablesGlobalCB = s_ShaderVariablesGlobalCBField.GetValue(hdrp);
            
            // Call camera.UpdateShaderVariablesGlobalCB using reflection
            MethodInfo updateMethod = typeof(HDCamera).GetMethod("UpdateShaderVariablesGlobalCB", 
                BindingFlags.Public | BindingFlags.Instance);
            
            if (updateMethod != null)
            {
                updateMethod.Invoke(camera, new object[] { shaderVariablesGlobalCB });
            }

            PushGlobalConstantBuffer(cmd, shaderVariablesGlobalCB, s_ShaderVariablesGlobalID);
        }

        /// <summary>
        /// Returns view and projection matrices currently set in global CBuffer.
        /// </summary>
        public static void GetGlobalShaderMatrices(HDRenderPipeline hdrp, out Matrix4x4 view, out Matrix4x4 proj)
        {
            if (s_ShaderVariablesGlobalCBField == null)
                throw new InvalidOperationException("m_ShaderVariablesGlobalCB field not found");

            object shaderVariablesGlobalCB = s_ShaderVariablesGlobalCBField.GetValue(hdrp);
            Type cbType = shaderVariablesGlobalCB.GetType();

            view = GetField<Matrix4x4>(cbType, shaderVariablesGlobalCB, "_ViewMatrix");
            proj = GetField<Matrix4x4>(cbType, shaderVariablesGlobalCB, "_ProjMatrix");
        }

        /// <summary>
        /// Invokes shadow map render event.
        /// </summary>
        public static void InvokeShadowMapRender(CommandBuffer cmd, float worldTexelSize)
        {
            s_onRenderShadowMap?.Invoke(cmd, worldTexelSize); // Correct: invoking our internal delegate
        }
        /// <summary>
        /// Invokes GBuffer render event.
        /// </summary>
        public static void InvokeGBufferRender(HDRenderPipeline hdrp, RenderGraphContext context, HDCamera camera, RenderTargetIdentifier[] gBuffer, RTHandle depthBuffer)
        {
            if (s_onRenderGBuffer == null) // Check our internal backing field
                return;

            RTHandle customPassColorBuffer = null;
            RTHandle customPassDepthBuffer = null;

            // Get custom pass buffers using reflection
            if (s_CustomPassColorBufferField != null)
            {
                var colorBufferObj = s_CustomPassColorBufferField.GetValue(hdrp);
                if (colorBufferObj != null)
                {
                    // Assuming it's a BufferedRTHandleSystem.RTHandle or similar
                    PropertyInfo valueProperty = colorBufferObj.GetType().GetProperty("Value");
                    customPassColorBuffer = valueProperty?.GetValue(colorBufferObj) as RTHandle;
                }
            }

            if (s_CustomPassDepthBufferField != null)
            {
                var depthBufferObj = s_CustomPassDepthBufferField.GetValue(hdrp);
                if (depthBufferObj != null)
                {
                    PropertyInfo valueProperty = depthBufferObj.GetType().GetProperty("Value");
                    customPassDepthBuffer = valueProperty?.GetValue(depthBufferObj) as RTHandle;
                }
            }

            var data = new GBufferRenderData
            {
                context = context,
                camera = camera,
                gBuffer = gBuffer,
                depthBuffer = depthBuffer,
                customPassColorBuffer = customPassColorBuffer,
                customPassDepthBuffer = customPassDepthBuffer
            };

            // OnRenderGBuffer.Invoke(data);
            s_onRenderGBuffer.Invoke(data); // Correct: invoking our internal backing field
        }

        // Helper methods for reflection
        private static void SetField(Type type, object obj, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Public | BindingFlags.Instance);
            field?.SetValue(obj, value);
        }

        private static T GetField<T>(Type type, object obj, string fieldName)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Public | BindingFlags.Instance);
            if (field != null)
                return (T)field.GetValue(obj);
            return default(T);
        }
    }
}