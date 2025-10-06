using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

public class MaskMapCreator : EditorWindow
{
    DropdownField materialTypeField;
    DropdownField roughnessTypeField;
    ObjectField metalTextureField;
    ObjectField ambientOcclusionTextureField;
    ObjectField opacityOrDetailTextureField;
    ObjectField roughnessOrSmoothnessTextureField;
    List<string> fileTypes;
    DropdownField fileTypeField;
    TextField texturePathField;
    Button createButton;

    [MenuItem("Window/MaskMapCreator")]
    public static void ShowExample()
    {
        MaskMapCreator wnd = GetWindow<MaskMapCreator>();
        wnd.titleContent = new GUIContent("Mask Map Creator");
    }

    public void CreateGUI()
    {
        List<string> materialTypes = new() { "Lit", "Decal" };
        materialTypeField = new("Material Type", materialTypes, 0);
        materialTypeField.RegisterValueChangedCallback(evnt => MaterialTypeChanged(materialTypes.IndexOf(evnt.newValue)));
        rootVisualElement.Add(materialTypeField);

        List<string> roughnessTypes = new() { "Roughness", "Smoothness" };
        roughnessTypeField = new("Roughness Type", roughnessTypes, 0);
        roughnessTypeField.RegisterValueChangedCallback(evnt => RoughnessTypeChanged(roughnessTypes.IndexOf(evnt.newValue)));
        rootVisualElement.Add(roughnessTypeField);

        metalTextureField = new("Metal");
        metalTextureField.objectType = typeof(Texture2D);
        metalTextureField.RegisterValueChangedCallback(evnt => TextureChanged((Texture2D)evnt.newValue));
        rootVisualElement.Add(metalTextureField);

        ambientOcclusionTextureField = new("Ambient Occlusion");
        ambientOcclusionTextureField.objectType = typeof(Texture2D);
        ambientOcclusionTextureField.RegisterValueChangedCallback(evnt => TextureChanged((Texture2D)evnt.newValue));
        rootVisualElement.Add(ambientOcclusionTextureField);

        opacityOrDetailTextureField = new("Opacity");
        opacityOrDetailTextureField.objectType = typeof(Texture2D);
        opacityOrDetailTextureField.RegisterValueChangedCallback(evnt => TextureChanged((Texture2D)evnt.newValue));
        rootVisualElement.Add(opacityOrDetailTextureField);

        roughnessOrSmoothnessTextureField = new("Smoothness");
        roughnessOrSmoothnessTextureField.objectType = typeof(Texture2D);
        roughnessOrSmoothnessTextureField.RegisterValueChangedCallback(evnt => TextureChanged((Texture2D)evnt.newValue));
        rootVisualElement.Add(roughnessOrSmoothnessTextureField);

        fileTypes = new() { "exr", "jpg", "png", "tga" };
        fileTypeField = new("File Type", fileTypes, 0);
        rootVisualElement.Add(fileTypeField);

        texturePathField = new();
        texturePathField.label = "Texture Path";
        rootVisualElement.Add(texturePathField);

        createButton = new(() => CreateMaskMapTexture(roughnessTypes.IndexOf(roughnessTypeField.value) == 0));
        createButton.text = "Create";
        rootVisualElement.Add(createButton);

        MaterialTypeChanged(0);
        RoughnessTypeChanged(0);
    }

    private void MaterialTypeChanged(int materialId)
    {
        if (materialId == 0)
        {
            opacityOrDetailTextureField.label = "Detail";
        }
        else
        {
            opacityOrDetailTextureField.label = "Opacity";
        }
    }

    private void RoughnessTypeChanged(int typeId)
    {
        if (typeId == 0)
        {
            roughnessOrSmoothnessTextureField.label = "Roughness";
        }
        else
        {
            roughnessOrSmoothnessTextureField.label = "Smoothness";
        }
    }

    private void TextureChanged(Texture2D texture)
    {
        if (string.IsNullOrEmpty(texturePathField.value))
        {
            texturePathField.value = Path.ChangeExtension(AssetDatabase.GetAssetPath(texture), null);
        }
    }

    private void EnableTextureReading(Texture2D texture)
    {
        if (texture == null || texture.isReadable) return;

        string path = AssetDatabase.GetAssetPath(texture);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.isReadable = true;
        AssetDatabase.ImportAsset(path);
    }

    private void CreateMaskMapTexture(bool roughnessMode)
    {
        Texture2D metal = (Texture2D)metalTextureField.value;
        EnableTextureReading(metal);
        Color[] metalPixels = metal != null ? metal.GetPixels() : null;
        Texture2D ambientOcclusion = (Texture2D)ambientOcclusionTextureField.value;
        EnableTextureReading(ambientOcclusion);
        Color[] ambientOcclusionPixels = ambientOcclusion != null ? ambientOcclusion.GetPixels() : null;
        Texture2D opacityOrDetail = (Texture2D)opacityOrDetailTextureField.value;
        EnableTextureReading(opacityOrDetail);
        Color[] opacityOrDetailPixels = opacityOrDetail != null ? opacityOrDetail.GetPixels() : null;
        Texture2D roughnessOrSmoothness = (Texture2D)roughnessOrSmoothnessTextureField.value;
        EnableTextureReading(roughnessOrSmoothness);
        Color[] roughnessOrSmoothnessPixels = roughnessOrSmoothness != null ? roughnessOrSmoothness.GetPixels() : null;
        Texture2D mapTexture = new(
            metal != null ? metal.width : ambientOcclusion != null ? ambientOcclusion.width : opacityOrDetail != null ? opacityOrDetail.width : roughnessOrSmoothness != null ? roughnessOrSmoothness.width : 0,
            metal != null ? metal.height : ambientOcclusion != null ? ambientOcclusion.height : opacityOrDetail != null ? opacityOrDetail.height : roughnessOrSmoothness != null ? roughnessOrSmoothness.height : 0
        );
        Color[] pixels = new Color[mapTexture.width * mapTexture.height];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = new Color(
                metal != null ? metalPixels[i].r : 0.0f,
                ambientOcclusion != null ? ambientOcclusionPixels[i].r : 0.0f,
                opacityOrDetail != null ? opacityOrDetailPixels[i].r : 0.0f,
                roughnessOrSmoothness != null ? (roughnessMode ? 1.0f - roughnessOrSmoothnessPixels[i].r : roughnessOrSmoothnessPixels[i].r) : 0.0f
            );
        }
        mapTexture.SetPixels(0, 0, mapTexture.width, mapTexture.height, pixels);
        byte[] textureBytes;
        switch (fileTypes.IndexOf(fileTypeField.value))
        {
            case 0: textureBytes = ImageConversion.EncodeToEXR(mapTexture); break;
            case 1: textureBytes = ImageConversion.EncodeToJPG(mapTexture); break;
            case 2: textureBytes = ImageConversion.EncodeToPNG(mapTexture); break;
            default: textureBytes = ImageConversion.EncodeToTGA(mapTexture); break;
        }
        DestroyImmediate(mapTexture);
        string path = Path.ChangeExtension(texturePathField.value, "." + fileTypeField.value);
        File.WriteAllBytes(path, textureBytes);
        AssetDatabase.ImportAsset(path);
    }
}
