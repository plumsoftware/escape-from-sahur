using UnityEngine;

namespace EscapeFromSahur
{
    public sealed class ManorData : ScriptableObject
    {
        public Catalog catalog;
        public Texture2D art;
        [HideInInspector] public string importedHash;
    }
}
