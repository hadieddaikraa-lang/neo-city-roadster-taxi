using System.Collections.Generic;
using UnityEngine;

namespace NeonKouba
{
    /// <summary>
    /// Persistent container holding combined spatial-chunk Mesh assets for Neon Kouba.
    /// </summary>
    public sealed class CityMeshContainer : ScriptableObject
    {
        public List<Mesh> meshes = new List<Mesh>();
    }
}
