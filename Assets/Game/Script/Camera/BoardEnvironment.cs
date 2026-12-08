using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CarJam
{
    // Decoration lives outside LevelLoader's gameplay roots and never adds colliders.
    [DefaultExecutionOrder(0)]
    [DisallowMultipleComponent]
    public sealed class BoardEnvironment : MonoBehaviour
    {
        [SerializeField] private LevelLoader levelLoader;
        [SerializeField] private GridManager gridManager;
        [SerializeField] private Mesh slabMesh, foliageMesh, trunkMesh, grassMesh;
        [SerializeField] private Material lawn, earth, foliage, bark, grass;
        private readonly List<Mesh> ownedMeshes = new List<Mesh>();
        private LevelData builtLevel;
        private GameObject generated;
        public int TriangleCount { get; private set; }
        public int RendererCount => ownedMeshes.Count;
        public Bounds WorldBounds { get; private set; }

        private void Start() => RebuildIfNeeded();
        private void LateUpdate() => RebuildIfNeeded();
        private void RebuildIfNeeded()
        {
            if (levelLoader == null || gridManager == null || gridManager.GridRoot == null) return;
            LevelData level = levelLoader.LoadedLevel;
            if (level == null || level == builtLevel) return;
            ClearGenerated();
            builtLevel = level;
            if (slabMesh == null || foliageMesh == null || trunkMesh == null || grassMesh == null ||
                lawn == null || earth == null || foliage == null || bark == null || grass == null) return;
            generated = new GameObject("GeneratedBoardGarden");
            generated.transform.SetParent(transform, false);
            Transform grid = gridManager.GridRoot;
            generated.transform.SetPositionAndRotation(grid.position, grid.rotation);
            generated.transform.localScale = grid.lossyScale;
            float cell = gridManager.CellSize;
            float half = level.size * cell * .5f;
            float islandWidth = 2f * half + 1.35f * cell;
            AddGroup("LawnIsland", lawn, new List<CombineInstance> {
                Part(slabMesh, new Vector3(0,-.10f*cell,0), new Vector3(islandWidth/.96f, .15f*cell/.15f, islandWidth/.96f)) });
            AddGroup("SoftEarthEdge", earth, new List<CombineInstance> {
                Part(slabMesh, new Vector3(0,-.235f*cell,0), new Vector3((islandWidth-.08f*cell)/.96f, .16f*cell/.15f, (islandWidth-.08f*cell)/.96f)) });
            var crowns = new List<CombineInstance>();
            var trunks = new List<CombineInstance>();
            var blades = new List<CombineInstance>();
            // Tall trees stay on the far edge / outside the board's left-right silhouette.
            Vector2[] trees = {
                new Vector2(-half-.37f*cell, half-.12f*cell),
                new Vector2(half+.37f*cell, half-.23f*cell),
                new Vector2(-half*.40f, half+.38f*cell),
                new Vector2(half*.47f, half+.38f*cell)
            };
            for (int i=0; i<trees.Length; i++)
            {
                Vector3 p = new Vector3(trees[i].x, -.02f*cell, trees[i].y);
                float height = (.63f + (i%2)*.10f)*cell;
                trunks.Add(Part(trunkMesh,p+Vector3.up*(height*.4f),new Vector3(.075f*cell,height*.8f,.075f*cell)));
                crowns.Add(Part(foliageMesh,p+Vector3.up*height,new Vector3(.48f,.52f,.47f)*cell,i*31f));
                crowns.Add(Part(foliageMesh,p+new Vector3(-.13f,.43f,.03f)*cell,new Vector3(.36f,.36f,.36f)*cell,i*47f));
                crowns.Add(Part(foliageMesh,p+new Vector3(.13f,.46f,-.01f)*cell,new Vector3(.34f,.35f,.34f)*cell,i*61f));
            }
            for (int i=0; i<6; i++)
            {
                float x=(i%2==0?-1:1)*(half+.37f*cell);
                float z=Mathf.Lerp(-half*.5f,half-.2f*cell,(i/2)/2f);
                crowns.Add(Part(foliageMesh,new Vector3(x,.075f*cell,z),new Vector3(.29f,.22f,.30f)*cell,i*39f));
            }
            for (int i=0; i<18; i++)
            {
                float t=(i/4+.5f)/5f;
                float along=Mathf.Lerp(-half,half,t);
                Vector3 p;
                switch(i%4)
                {
                    case 0:p=new Vector3(along,0,-half-.34f*cell);break;
                    case 1:p=new Vector3(along,0,half+.36f*cell);break;
                    case 2:p=new Vector3(-half-.37f*cell,0,along);break;
                    default:p=new Vector3(half+.38f*cell,0,along);break;
                }
                blades.Add(Part(grassMesh,p,Vector3.one*cell,i*137f));
            }
            AddGroup("TreeAndBushCanopies",foliage,crowns);
            AddGroup("TreeTrunks",bark,trunks);
            AddGroup("GrassTufts",grass,blades);
            var worldBounds=new Bounds(grid.position,Vector3.zero);
            // Use the baked mesh bounds immediately, including on the first frame after construction.
            foreach (Mesh mesh in ownedMeshes)
                for(int i=0;i<8;i++)
                    worldBounds.Encapsulate(generated.transform.TransformPoint(mesh.bounds.center+Vector3.Scale(mesh.bounds.extents,
                        new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));
            WorldBounds=worldBounds;
        }

        private static CombineInstance Part(Mesh mesh,Vector3 position,Vector3 scale,float yaw=0f) =>
            new CombineInstance { mesh=mesh, transform=Matrix4x4.TRS(position,Quaternion.Euler(0,yaw,0),scale) };

        private void AddGroup(string name,Material material,List<CombineInstance> parts)
        {
            var mesh=new Mesh { name=name };
            mesh.CombineMeshes(parts.ToArray(),true,true);
            mesh.RecalculateBounds();
            ownedMeshes.Add(mesh);
            TriangleCount+=mesh.triangles.Length/3;
            var child=new GameObject(name);
            child.transform.SetParent(generated.transform,false);
            child.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=name=="TreeAndBushCanopies"||name=="TreeTrunks"?ShadowCastingMode.On:ShadowCastingMode.Off;
        }
        private void ClearGenerated()
        {
            if(generated!=null) { generated.SetActive(false);Destroy(generated);generated=null; }
            foreach(Mesh mesh in ownedMeshes)if(mesh!=null)Destroy(mesh);
            ownedMeshes.Clear();TriangleCount=0;
        }
        private void OnDestroy() => ClearGenerated();
    }
}
