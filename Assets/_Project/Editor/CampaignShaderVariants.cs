using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

// The Windows campaign uses one forward renderer. Exclude code paths belonging
// to VR, DOTS, deferred rendering and renderer features it does not enable.
public sealed class CampaignShaderVariants : IPreprocessShaders
{
    public int callbackOrder=>100;
    static readonly HashSet<string> Unused=new HashSet<string> {
        "STEREO_INSTANCING_ON","STEREO_MULTIVIEW_ON","UNITY_SINGLE_PASS_STEREO",
        "DOTS_INSTANCING_ON","DEBUG_DISPLAY","_FORWARD_PLUS","_CLUSTER_LIGHT_LOOP",
        "_LIGHT_LAYERS","_LIGHT_COOKIES","_ADDITIONAL_LIGHT_SHADOWS","_ADDITIONAL_LIGHTS",
        "_DBUFFER_MRT1","_DBUFFER_MRT2","_DBUFFER_MRT3","_DECAL_LAYERS"
    };
    public void OnProcessShader(Shader shader,ShaderSnippetData snippet,IList<ShaderCompilerData> variants)
    {
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.StandaloneWindows64)return;
        if(!(GraphicsSettings.defaultRenderPipeline&&GraphicsSettings.defaultRenderPipeline.name.Contains("Campaign")))return;
        if(snippet.passName.Contains("GBuffer")||snippet.passName.Contains("Deferred")){variants.Clear();return;}
        for(int i=variants.Count-1;i>=0;i--) {
            foreach(var keyword in variants[i].shaderKeywordSet.GetShaderKeywords())if(Unused.Contains(keyword.name)){variants.RemoveAt(i);break;}
        }
    }
}
