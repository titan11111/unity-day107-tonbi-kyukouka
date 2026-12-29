using UnityEditor;

namespace Tonbi.EditorTools
{
    /// <summary>Import rules for the Blender made models and icons of Day107.</summary>
    public class TonbiModelImport : AssetPostprocessor
    {
        public override uint GetVersion() { return 2; }
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Resources/Models/D107_")) return;
            var m = (ModelImporter)assetImporter;
            m.isReadable = true;                                   // needed to merge grass and resize the fish
            m.importAnimation = false;
            // the cute people are skinned: without a Generic rig Unity drops the bone weights
            m.animationType = assetPath.StartsWith("Assets/Resources/Models/D107_Cute_") ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
        }
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Models/D107_Icon") && !assetPath.EndsWith("D107_FishShadow.png")) return;
            var t = (TextureImporter)assetImporter;
            t.alphaIsTransparency = true; t.mipmapEnabled = true; t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        }
    }
}
