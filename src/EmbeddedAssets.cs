using System.IO;
using System.Reflection;
using UnityEngine;

namespace RandomBullshitGo
{
    // Icons from assets/, built into the DLL.
    internal static class EmbeddedAssets
    {
        internal static Sprite LoadSprite(string name)
        {
            using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("RandomBullshitGo.assets." + name);
            if (stream == null)
            {
                RandomBullshitGoPlugin.Log.LogError($"Missing embedded icon {name}");
                return null;
            }
            var bytes = new byte[stream.Length];
            stream.Read(bytes, 0, bytes.Length);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(bytes);
            texture.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        }
    }
}
