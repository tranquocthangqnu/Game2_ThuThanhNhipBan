using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game2.Gameplay
{
    [Serializable]
    public struct NamedSprite
    {
        public string key;
        public Sprite sprite;
    }

    [CreateAssetMenu(fileName = "Game2SpriteCatalog", menuName = "Game2/Sprite Catalog")]
    public class Game2SpriteCatalog : ScriptableObject
    {
        public List<NamedSprite> sprites = new List<NamedSprite>();
        private Dictionary<string, Sprite> _lookup;

        public Sprite Get(string key)
        {
            if (_lookup == null || _lookup.Count != sprites.Count)
            {
                _lookup = new Dictionary<string, Sprite>(sprites.Count);
                for (int i = 0; i < sprites.Count; i++)
                {
                    if (!string.IsNullOrEmpty(sprites[i].key) && sprites[i].sprite != null)
                        _lookup[sprites[i].key] = sprites[i].sprite;
                }
            }
            return _lookup.TryGetValue(key, out var s) ? s : null;
        }

        public Sprite[] GetSequence(string prefix, int count)
        {
            var arr = new Sprite[count];
            for (int i = 0; i < count; i++)
                arr[i] = Get($"{prefix}_{i + 1:00}");
            return arr;
        }
    }
}
