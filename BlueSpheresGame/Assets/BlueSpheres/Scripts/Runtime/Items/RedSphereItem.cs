using BlueSpheres.Core;

namespace BlueSpheres.Runtime.Items
{
    /// <summary>
    /// Hazard Red Sphere. Stepping on it ends the stage (Game Over).
    /// </summary>
    public sealed class RedSphereItem : StageItemBase
    {
        public override void Initialize(GridCoord coord, CellType type)
        {
            base.Initialize(coord, CellType.RedSphere);
        }
    }
}
