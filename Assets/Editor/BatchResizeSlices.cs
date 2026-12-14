using UnityEngine;
using UnityEditor;

public class BatchResizeSlices : EditorWindow
{
    private Vector2 targetSize = new Vector2(64, 64);

    [MenuItem("Tools/Batch Resize Slices")]
    public static void ShowWindow()
    {
        GetWindow<BatchResizeSlices>("Resize Slices");
    }

    private void OnGUI()
    {
        GUILayout.Label("Ubah Ukuran Semua Slice (Pertahankan Titik Tengah)", EditorStyles.boldLabel);
        targetSize = EditorGUILayout.Vector2Field("Ukuran Baru (W, H)", targetSize);

        if (GUILayout.Button("Terapkan ke Texture Terpilih"))
        {
            ResizeSelectedTexture();
        }
    }

    private void ResizeSelectedTexture()
    {
        Texture2D tex = Selection.activeObject as Texture2D;
        if (tex == null)
        {
            Debug.LogWarning("Pilih file gambar sprite sheet di jendela Project dulu!");
            return;
        }

        string path = AssetDatabase.GetAssetPath(tex);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;

        if (importer != null && importer.spriteImportMode == SpriteImportMode.Multiple)
        {
            SpriteMetaData[] metas = importer.spritesheet;
            for (int i = 0; i < metas.Length; i++)
            {
                Vector2 center = metas[i].rect.center;
                metas[i].rect = new Rect(
                    center.x - (targetSize.x / 2f),
                    center.y - (targetSize.y / 2f),
                    targetSize.x,
                    targetSize.y
                );
            }
            importer.spritesheet = metas;
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
            Debug.Log("Berhasil mengubah ukuran " + metas.Length + " slice!");
        }
    }
}