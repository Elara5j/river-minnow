using UnityEngine;

/// <summary>内置管线下的水下后期：水波扭曲、暗角、冷调分级、颗粒。</summary>
[RequireComponent(typeof(Camera))]
public class UnderwaterPostFX : MonoBehaviour
{
    public Material fxMaterial;
    public float wave = 0.0022f;
    public float vignette = 0.55f;

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (fxMaterial == null)
        {
            Graphics.Blit(src, dst);
            return;
        }
        fxMaterial.SetFloat("_Wave", wave);
        fxMaterial.SetFloat("_Vignette", vignette);
        Graphics.Blit(src, dst, fxMaterial);
    }
}
