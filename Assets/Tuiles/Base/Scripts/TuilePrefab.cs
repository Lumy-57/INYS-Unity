using UnityEngine;
using UnityEngine.Tilemaps;

namespace INYS.Tuiles
{
    /// <summary>
    /// Tuile de la Tilemap des niveaux : chaque case peinte pose un prefab 3D, centré sur la case.
    /// L'icône (reprise de tiles.png du projet Godot) ne sert qu'à reconnaître la tuile dans la
    /// palette et dans l'éditeur ; désactiver le TilemapRenderer du niveau pour ne voir que la 3D.
    /// </summary>
    [CreateAssetMenu(menuName = "INYS/Tuile prefab", fileName = "Tuile")]
    public class TuilePrefab : TileBase
    {
        [Tooltip("Icône 2D affichée dans la palette")]
        public Sprite icone;

        [Tooltip("Prefab 3D posé au centre de chaque case peinte")]
        public GameObject prefab;

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            tileData.sprite = icone;
            tileData.color = Color.white;
            tileData.transform = Matrix4x4.identity;
            tileData.gameObject = prefab;
            tileData.flags = TileFlags.LockTransform | TileFlags.LockColor;
            tileData.colliderType = Tile.ColliderType.None;
        }
    }
}
