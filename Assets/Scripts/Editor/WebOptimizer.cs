using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.WebGL;
using UnityEngine;

namespace SansadSurfers.EditorTools
{
    public static class WebOptimizer
    {
        [MenuItem("Tools/Apply Web Release Settings")]
        public static string ApplyWebReleaseSettings()
        {
            var web = NamedBuildTarget.WebGL;

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
            PlayerSettings.WebGL.wasm2023 = false;
            PlayerSettings.WebGL.template = "PROJECT:SansadRail";

            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(web, ManagedStrippingLevel.Medium);
            PlayerSettings.SetIl2CppCodeGeneration(web, Il2CppCodeGeneration.OptimizeSize);

            PlayerSettings.productName = "Sansad Surfers";
            PlayerSettings.companyName = "SansadParodyWorks";
            PlayerSettings.runInBackground = true;
            Application.targetFrameRate = -1;

            UserBuildSettings.codeOptimization = WasmCodeOptimization.RuntimeSpeed;

            AssetDatabase.SaveAssets();

            string summary =
                $"compressionFormat={PlayerSettings.WebGL.compressionFormat}, " +
                $"decompressionFallback={PlayerSettings.WebGL.decompressionFallback}, " +
                $"stripEngineCode={PlayerSettings.stripEngineCode}, " +
                $"managedStrippingLevel={PlayerSettings.GetManagedStrippingLevel(web)}, " +
                $"il2cppCodeGeneration={PlayerSettings.GetIl2CppCodeGeneration(web)}, " +
                $"exceptionSupport={PlayerSettings.WebGL.exceptionSupport}, " +
                $"template={PlayerSettings.WebGL.template}, " +
                $"codeOptimization={UserBuildSettings.codeOptimization}";
            Debug.Log("[WebOptimizer] " + summary);
            return summary;
        }
    }
}
