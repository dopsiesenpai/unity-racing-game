using UnityEngine;

// Shared settings for the imported R33 and the scene builder.
public static class R33Finish
{
    public static void Configure(Material m, string name)
    {
        Color emission;
        switch (name)
        {
            case "MidnightPearl":
                m.shader = Shader.Find("Universal Render Pipeline/Complex Lit");
                m.SetFloat("_ClearCoat", 1);
                m.SetFloat("_ClearCoatMask", .9f);
                m.SetFloat("_ClearCoatSmoothness", .94f);
                m.EnableKeyword("_CLEARCOAT");
                m.SetFloat("_Metallic", .4f);
                m.SetFloat("_Smoothness", .68f);
                emission = m.color.linear * .058f;
                break;
            case "Alloy":
                m.SetFloat("_Smoothness", .79f);
                emission = m.color.linear * .058f;
                break;
            case "Rubber":
                m.SetFloat("_Metallic", 0);
                m.SetFloat("_Smoothness", .29f);
                emission = new Color(.003f,.0035f,.004f);
                break;
            case "Tint":
                m.SetFloat("_Smoothness", .95f);
                emission = new Color(.003f,.007f,.014f);
                break;
            case "Projector": emission = new Color(5,6,7); break;
            case "BrakeLens": emission = new Color(1.8f,.008f,.003f); break;
            default: return;
        }
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", emission);
    }
}

