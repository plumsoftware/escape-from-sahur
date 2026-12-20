using UnityEngine;

namespace NightHunt
{
    public sealed class ManorData : ScriptableObject
    {
        public Catalog catalog;
        [HideInInspector] public string importedHash;
    }
}
