#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using CarJam;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static CarJamEditor.CarJamVehicleArtSetup;

namespace CarJamEditor
{
    public static class CarJamPastelArtSetup
    {
        const string Prefabs="Assets/Game/Art/Prefabs/";
        static readonly Color Mint=new Color32(227,243,237,255);
        static Material baseMaterial,roadMaterial,curbMaterial,markMaterial,wallMaterial,roofMaterial,glassMaterial,trimMaterial,rockMaterial;
        static Mesh baseMesh,houseMesh,roofMesh,rockMesh;

        [MenuItem("CarJam/Apply Pastel Cartoon Art")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before rebuilding art.");
            ApplyModelsOnly();
            CarJamTypographySetup.Apply();
            CarJamUiRefresh.Apply();
            StyleScene("Assets/Game/Scenes/MainGame.unity");
            StyleScene("Assets/Game/Scenes/HomeScreen.unity");
            AssetDatabase.SaveAssets();
        }

        [MenuItem("CarJam/Polish/Rebuild Models Only")]
        public static void ApplyModelsOnly()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before rebuilding art.");
            CarJamVehicleArtSetup.Apply();
            baseMaterial=Material("PastelTile",new Color32(102,196,112,255),.12f);
            roadMaterial=Material("PastelRoad",new Color32(61,102,140,255),.12f);
            curbMaterial=Material("PastelCurb",new Color32(252,250,232,255),.1f);
            markMaterial=Material("PastelRoadMark",new Color32(255,239,174,255),0f,true);
            wallMaterial=Material("PastelHouseWall",new Color32(255,232,176,255),.18f);
            roofMaterial=Material("PastelHouseRoof",new Color32(250,106,75,255),.2f);
            glassMaterial=Material("PastelHouseWindow",new Color32(42,130,174,255),.35f);
            trimMaterial=Material("PastelHouseTrim",new Color32(255,253,240,255),.18f);
            rockMaterial=Material("PastelRock",new Color32(119,109,157,255),.08f);
            baseMesh=SaveMesh(RoundedSlab(.96f,.15f,.96f,.075f),"PastelTileBase");
            houseMesh=SaveMesh(BeveledBox(.86f,.72f,.76f,.045f),"PastelHouseBody");
            roofMesh=SaveMesh(HouseRoof(),"PastelHouseRoof");
            rockMesh=SaveMesh(Boulder(),"PastelBoulder");
            foreach(string shape in new[]{"I","L","T","+"})
            {
                BuildTile(Prefabs+"Tile_"+shape+".prefab");
                BuildTile(Prefabs+"Tile_Home_"+shape+".prefab");
                BuildTile(Prefabs+"Tile_Rock_"+shape+".prefab");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[CarJam][Art] Vivid vehicle, rounded road tiles, house and boulders updated without rebuilding UI/tutorial.");
        }

        static void BuildTile(string path)
        {
            GameObject root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                RoadTile tile=root.GetComponent<RoadTile>();
                HomeGoal home=root.GetComponentInChildren<HomeGoal>(true);
                RockObstacle rock=root.GetComponentInChildren<RockObstacle>(true);
                for(int i=root.transform.childCount-1;i>=0;i--)
                {
                    Transform child=root.transform.GetChild(i);
                    if(home!=null&&child==home.transform||rock!=null&&child==rock.transform)continue;
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
                root.transform.localPosition=Vector3.zero;root.transform.localRotation=Quaternion.identity;root.transform.localScale=Vector3.one;
                Transform visuals=Empty("TileVisuals",root.transform,Vector3.zero);
                MeshPart("RoundedBase",visuals,baseMesh,baseMaterial,Vector3.zero);
                var tileFeedback=root.GetComponent<TileVisualFeedback>();
                if(tileFeedback==null)tileFeedback=root.AddComponent<TileVisualFeedback>();
                var presentation=new SerializedObject(tileFeedback);
                presentation.FindProperty("art").objectReferenceValue=visuals;
                presentation.ApplyModifiedPropertiesWithoutUndo();
                string key=tile.Type.ToString();
                Mesh road=SaveMesh(RoadSurface(tile.Type,.215f,.084f),"PastelRoad_"+key);
                Mesh curb=SaveMesh(RoadSurface(tile.Type,.249f,.080f),"PastelCurb_"+key);
                Mesh marks=SaveMesh(RoadMarks(tile.Type),"PastelMarks_"+key);
                MeshPart("Curb",visuals,curb,curbMaterial,Vector3.zero);
                MeshPart("Road",visuals,road,roadMaterial,Vector3.zero);
                var marking=MeshPart("CenterDashes",visuals,marks,markMaterial,Vector3.zero);
                marking.shadowCastingMode=ShadowCastingMode.Off;
                if(home!=null)BuildHome(home.gameObject);
                if(rock!=null)BuildRock(rock.gameObject);
                if(root.GetComponentsInChildren<Collider>(true).Length!=(home!=null||rock!=null?2:1))
                    throw new InvalidOperationException(path+" changed the gameplay collider count.");
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void ClearOldObjectArt(GameObject root)
        {
            if(root.TryGetComponent(out MeshRenderer renderer))UnityEngine.Object.DestroyImmediate(renderer);
            if(root.TryGetComponent(out MeshFilter filter))UnityEngine.Object.DestroyImmediate(filter);
            Transform previous=root.transform.Find("PastelVisuals");
            if(previous!=null)UnityEngine.Object.DestroyImmediate(previous.gameObject);
        }
        static void BuildHome(GameObject home)
        {
            ClearOldObjectArt(home);
            Transform art=Empty("PastelVisuals",home.transform,Vector3.zero);
            MeshPart("House",art,houseMesh,wallMaterial,new Vector3(0,-.12f,0));
            MeshPart("PeachRoof",art,roofMesh,roofMaterial,Vector3.zero);
            Cube("GarageFrame",art,trimMaterial,new Vector3(0,-.175f,.395f),new Vector3(.63f,.52f,.042f));
            Cube("GarageDoor",art,glassMaterial,new Vector3(0,-.19f,.422f),new Vector3(.51f,.41f,.017f));
            for(int i=0;i<3;i++)Cube("DoorPanel",art,trimMaterial,new Vector3(0,-.31f+i*.12f,.434f),new Vector3(.47f,.018f,.01f));
            Cube("DoorHandle",art,roofMaterial,new Vector3(0,-.32f,.444f),new Vector3(.11f,.035f,.015f));
            for(int side=-1;side<=1;side+=2)
            {
                Cube("SideWindowFrame",art,trimMaterial,new Vector3(side*.434f,-.04f,0),new Vector3(.025f,.32f,.35f));
                Cube("SideWindow",art,glassMaterial,new Vector3(side*.45f,-.04f,0),new Vector3(.012f,.25f,.28f));
                Cube("WindowCross",art,trimMaterial,new Vector3(side*.46f,-.04f,0),new Vector3(.014f,.25f,.022f));
            }
            Cube("Chimney",art,wallMaterial,new Vector3(-.27f,.51f,-.18f),new Vector3(.15f,.28f,.15f));
            Cube("ChimneyCap",art,trimMaterial,new Vector3(-.27f,.66f,-.18f),new Vector3(.19f,.045f,.19f));
            Cube("Step",art,trimMaterial,new Vector3(0,-.445f,.44f),new Vector3(.68f,.06f,.18f));
            Cube("DoorAwning",art,roofMaterial,new Vector3(0,.098f,.45f),new Vector3(.70f,.055f,.16f));
            for(int side=-1;side<=1;side+=2)
            {
                Cube("PorchLampBack",art,trimMaterial,new Vector3(side*.37f,-.08f,.424f),new Vector3(.072f,.15f,.04f));
                Cube("PorchLamp",art,markMaterial,new Vector3(side*.37f,-.08f,.451f),new Vector3(.045f,.10f,.019f));
            }
            var feedback=home.GetComponent<GoalVisualController>();
            if(feedback==null)feedback=home.AddComponent<GoalVisualController>();
            var data=new SerializedObject(feedback);
            data.FindProperty("art").objectReferenceValue=art;
            data.FindProperty("door").objectReferenceValue=art.Find("GarageDoor");
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        static void BuildRock(GameObject rock)
        {
            ClearOldObjectArt(rock);
            Transform art=Empty("PastelVisuals",rock.transform,Vector3.zero);
            MeshPart("Boulder",art,rockMesh,rockMaterial,Vector3.zero);
            Transform pebble=MeshPart("Pebble",art,rockMesh,rockMaterial,new Vector3(.41f,-.35f,.14f)).transform;
            pebble.localScale=Vector3.one*.22f;pebble.localRotation=Quaternion.Euler(0,28,8);
            Transform smaller=MeshPart("SmallPebble",art,rockMesh,rockMaterial,new Vector3(-.33f,-.39f,-.36f)).transform;
            smaller.localScale=Vector3.one*.18f;smaller.localRotation=Quaternion.Euler(0,70,-6);
        }
        static void StyleScene(string path)
        {
            Scene scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.78f,.84f,.92f);
            RenderSettings.ambientIntensity=1f;RenderSettings.fog=false;
            foreach(GameObject root in scene.GetRootGameObjects())
            {
                foreach(Light light in root.GetComponentsInChildren<Light>(true))
                {
                    if(light.type!=LightType.Directional)continue;
                    light.color=new Color(1f,.96f,.89f);light.intensity=1.05f;
                    light.shadows=LightShadows.Soft;light.shadowStrength=.27f;
                    light.shadowBias=.06f;light.shadowNormalBias=.20f;
                    light.transform.rotation=Quaternion.Euler(52,-32,0);RenderSettings.sun=light;
                }
                foreach(Camera camera in root.GetComponentsInChildren<Camera>(true))
                {
                    if(path.EndsWith("MainGame.unity"))camera.backgroundColor=Mint;
                    UniversalAdditionalCameraData data=camera.GetComponent<UniversalAdditionalCameraData>();
                    if(data!=null)data.renderPostProcessing=false;
                }
                foreach(Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                    if(renderer.name=="Ground")renderer.sharedMaterial=Material("PastelGround",Mint,0,true);
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }

        static bool Open(RoadType type,Direction direction)
        {
            return type==RoadType.Cross || direction==Direction.North ||
                (direction==Direction.South&&(type==RoadType.I||type==RoadType.T)) ||
                (direction==Direction.East&&(type==RoadType.L||type==RoadType.T));
        }
        static Mesh RoadSurface(RoadType type,float halfWidth,float y)
        {
            if(type==RoadType.L)return CurvedCorner(halfWidth,y,false);
            var mesh=new Builder();float[] p={-.5f,-halfWidth,halfWidth,.5f};
            for(int x=0;x<3;x++)for(int z=0;z<3;z++)
            {
                bool center=x==1&&z==1;
                bool arm=x==1&&(z==2&&Open(type,Direction.North)||z==0&&Open(type,Direction.South))||
                    z==1&&(x==2&&Open(type,Direction.East)||x==0&&Open(type,Direction.West));
                if(center||arm)mesh.Quad(new Vector3(p[x],y,p[z]),new Vector3(p[x],y,p[z+1]),new Vector3(p[x+1],y,p[z+1]),new Vector3(p[x+1],y,p[z]));
            }
            return mesh.Mesh();
        }
        static Mesh CurvedCorner(float halfWidth,float y,bool dashed)
        {
            var mesh=new Builder();const float radius=.28f;const int segments=12;
            Vector3 Point(float r,float angle)=>new Vector3(radius+r*Mathf.Cos(angle),y,radius+r*Mathf.Sin(angle));
            if(!dashed)
            {
                mesh.Quad(new Vector3(-halfWidth,y,radius),new Vector3(-halfWidth,y,.5f),new Vector3(halfWidth,y,.5f),new Vector3(halfWidth,y,radius));
                mesh.Quad(new Vector3(radius,y,-halfWidth),new Vector3(radius,y,halfWidth),new Vector3(.5f,y,halfWidth),new Vector3(.5f,y,-halfWidth));
            }
            for(int i=0;i<segments;i++)
            {
                if(dashed&&i%4>=2)continue;
                float a=Mathf.PI+i*Mathf.PI*.5f/segments,b=Mathf.PI+(i+1)*Mathf.PI*.5f/segments;
                mesh.Quad(Point(radius+halfWidth,a),Point(radius-halfWidth,a),Point(radius-halfWidth,b),Point(radius+halfWidth,b));
            }
            if(dashed)
            {
                mesh.Quad(new Vector3(-halfWidth,y,.37f),new Vector3(-halfWidth,y,.46f),new Vector3(halfWidth,y,.46f),new Vector3(halfWidth,y,.37f));
                mesh.Quad(new Vector3(.37f,y,-halfWidth),new Vector3(.37f,y,halfWidth),new Vector3(.46f,y,halfWidth),new Vector3(.46f,y,-halfWidth));
            }
            return mesh.Mesh();
        }
        static Mesh RoadMarks(RoadType type)
        {
            if(type==RoadType.L)return CurvedCorner(.017f,.087f,true);
            var mesh=new Builder();
            foreach(Direction direction in DirectionUtility.All)
            {
                if(!Open(type,direction))continue;
                Quaternion rotation=Quaternion.Euler(0,(int)direction*90,0);
                foreach(float z in new[]{.275f,.435f})
                {
                    Vector3 a=rotation*new Vector3(-.017f,.087f,z-.045f),b=rotation*new Vector3(-.017f,.087f,z+.045f);
                    Vector3 c=rotation*new Vector3(.017f,.087f,z+.045f),d=rotation*new Vector3(.017f,.087f,z-.045f);
                    mesh.Quad(a,b,c,d);
                }
            }
            return mesh.Mesh();
        }
        static Mesh RoundedSlab(float width,float height,float length,float radius)
        {
            var mesh=new Builder();var rings=new Vector3[4][];const int sides=32;
            for(int ring=0;ring<4;ring++)
            {
                float bevel=.018f,inset=ring==0||ring==3?bevel:0;
                float halfX=width*.5f-inset,halfZ=length*.5f-inset,r=radius-inset*.5f;
                float y=ring==0?-height*.5f:ring==1?-height*.5f+bevel:ring==2?height*.5f-bevel:height*.5f;
                rings[ring]=new Vector3[sides];
                for(int i=0;i<sides;i++)
                {
                    int quadrant=i/8;
                    float angle=(quadrant*90f+i%8*90f/7f)*Mathf.Deg2Rad;
                    float x=Mathf.Cos(angle),z=Mathf.Sin(angle);
                    float centerX=quadrant==0||quadrant==3?halfX-r:-halfX+r;
                    float centerZ=quadrant<2?halfZ-r:-halfZ+r;
                    rings[ring][i]=new Vector3(centerX+x*r,y,centerZ+z*r);
                }
            }
            for(int r=0;r<3;r++)for(int i=0;i<sides;i++){int j=(i+1)%sides;mesh.Quad(rings[r][j],rings[r][i],rings[r+1][i],rings[r+1][j]);}
            for(int i=0;i<sides;i++){int j=(i+1)%sides;mesh.Triangle(new Vector3(0,height*.5f,0),rings[3][j],rings[3][i]);mesh.Triangle(new Vector3(0,-height*.5f,0),rings[0][i],rings[0][j]);}
            return mesh.Mesh();
        }
        static Mesh HouseRoof()
        {
            var m=new Builder();
            Vector3 a=new Vector3(-.53f,.25f,-.47f),b=new Vector3(-.53f,.25f,.47f),c=new Vector3(.53f,.25f,.47f),d=new Vector3(.53f,.25f,-.47f);
            Vector3 back=new Vector3(0,.62f,-.47f),front=new Vector3(0,.62f,.47f);
            m.Quad(a,b,front,back);m.Quad(front,c,d,back);m.Triangle(b,c,front);m.Triangle(d,a,back);m.Quad(d,c,b,a);return m.Mesh();
        }
        static Mesh Boulder()
        {
            float t=(1+Mathf.Sqrt(5))*.5f;
            Vector3[] points={new Vector3(-1,t,0),new Vector3(1,t,0),new Vector3(-1,-t,0),new Vector3(1,-t,0),new Vector3(0,-1,t),new Vector3(0,1,t),new Vector3(0,-1,-t),new Vector3(0,1,-t),new Vector3(t,0,-1),new Vector3(t,0,1),new Vector3(-t,0,-1),new Vector3(-t,0,1)};
            for(int i=0;i<points.Length;i++){Vector3 p=points[i].normalized;points[i]=new Vector3(p.x*.59f,Mathf.Max(-.49f,p.y*.63f),p.z*.53f);}
            var m=new Builder();
            for(int a=0;a<points.Length;a++)for(int b=a+1;b<points.Length;b++)for(int c=b+1;c<points.Length;c++)
            {
                Vector3 normal=Vector3.Cross(points[b]-points[a],points[c]-points[a]);bool positive=false,negative=false;
                for(int i=0;i<points.Length;i++){float d=Vector3.Dot(normal,points[i]-points[a]);if(d>.00001f)positive=true;if(d<-.00001f)negative=true;}
                if(positive&&negative)continue;
                if(positive)m.Triangle(points[a],points[c],points[b]);else m.Triangle(points[a],points[b],points[c]);
            }
            return m.Mesh();
        }
        sealed class Builder
        {
            readonly List<Vector3> vertices=new List<Vector3>();readonly List<int> indices=new List<int>();
            public void Triangle(Vector3 a,Vector3 b,Vector3 c){int i=vertices.Count;vertices.AddRange(new[]{a,b,c});indices.AddRange(new[]{i,i+1,i+2});}
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){Triangle(a,b,c);Triangle(a,c,d);}
            public Mesh Mesh(){var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);return mesh;}
        }
    }
}
#endif
