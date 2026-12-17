using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CharacterData))]
internal sealed class CharacterDataEditor : Editor
{
    private Editor spriteEditor;

    private Sprite PreviewSprite => ((CharacterData)target).PreviewSprite;

    public override bool HasPreviewGUI() => PreviewSprite != null;

    public override void OnPreviewGUI(Rect rect, GUIStyle background)
    {
        Sprite sprite = PreviewSprite;
        if (sprite == null) return;

        CreateCachedEditor(sprite, null, ref spriteEditor);
        spriteEditor.OnPreviewGUI(rect, background);
    }

    private void OnDisable()
    {
        if (spriteEditor != null) DestroyImmediate(spriteEditor);
    }
}
