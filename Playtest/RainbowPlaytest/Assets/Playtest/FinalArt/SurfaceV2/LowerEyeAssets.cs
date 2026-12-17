using UnityEngine;
using Rainbow.Playtest.V3Art;

// Keep all references to the archived eye in the build without modifying the scene or the original art.
public sealed class LowerEyeAssets : ScriptableObject {
 public Shader surface;
 public Texture2D font;
 public TextAsset characters, dictionary;
 public GameObject city;
}
