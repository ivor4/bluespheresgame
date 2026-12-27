using BlueSpheres.Core;

namespace BlueSpheres.Runtime.Items
{
    /// <summary>
    /// Collectible Blue Sphere. Stepping on it decrements remaining blue spheres and converts it into a Red Sphere.
    /// </summary>
    public sealed class BlueSphereItem : StageItemBase
    {
        public override void Initialize(GridCoord coord, CellType type)
        {
            base.Initialize(coord, CellType.BlueSphere);
        }
    }
}
