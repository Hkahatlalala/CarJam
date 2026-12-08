#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using CarJam;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace CarJamEditor
{
 public static class CarJamOilLeakSetup
 {
  const string Art="Assets/Game/Art/";
  [MenuItem("CarJam/Mechanics/Apply Oil Leak")]
  public static void Apply()
  {
   if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
   EnsureAssets();string path=Art+"Prefabs/Car.prefab";var root=PrefabUtility.LoadPrefabContents(path);
   try{ConfigureVehicle(root);PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}
   var scene=EditorSceneManager.OpenScene("Assets/Game/Scenes/MainGame.unity");var game=UnityEngine.Object.FindFirstObjectByType<GameManager>();
   var oil=game.GetComponent<OilLeakSystem>()??game.gameObject.AddComponent<OilLeakSystem>();var data=new SerializedObject(oil);
   data.FindProperty("trailMaterial").objectReferenceValue=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/OilRibbon.mat");data.ApplyModifiedPropertiesWithoutUndo();
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
   Debug.Log("[CarJam][Oil] Black horizontal drum, rear drips, connected ribbons; tile hazards unchanged.");
  }
  internal static void ConfigureVehicle(GameObject root)
  {
   EnsureAssets();Transform body=root.transform.Find("VehicleVisuals/BodyPivot");if(body==null)throw new InvalidOperationException("BodyPivot missing.");
   Transform previous=body.Find("OilLeakMarker");if(previous!=null)UnityEngine.Object.DestroyImmediate(previous.gameObject);
   var cargo=new GameObject("OilLeakMarker");cargo.transform.SetParent(body,false);
   Part(cargo.transform,"BlackOilDrum","OilDrumBody","OilDrumBlack");Part(cargo.transform,"DrumHoopsAndBung","OilDrumBands","OilDrumMetal");
   var outlet=new GameObject("LeakingOutlet");outlet.transform.SetParent(cargo.transform,false);outlet.transform.localPosition=new Vector3(0,.183f,-.285f);outlet.transform.localRotation=Quaternion.Euler(90,0,0);
   var drips=outlet.AddComponent<ParticleSystem>();drips.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var main=drips.main;main.playOnAwake=false;main.loop=true;main.duration=1;main.maxParticles=12;main.simulationSpace=ParticleSystemSimulationSpace.World;main.useUnscaledTime=false;
   main.startLifetime=new ParticleSystem.MinMaxCurve(.18f,.23f);main.startSize=new ParticleSystem.MinMaxCurve(.014f,.022f);main.startSpeed=.15f;main.gravityModifier=1;
   var emission=drips.emission;emission.rateOverTime=14;
   var shape=drips.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.002f;shape.angle=3;
   var renderer=drips.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Mesh;renderer.mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"Models/OilBead.asset");renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/OilDrumBlack.mat");
   foreach(Renderer part in cargo.GetComponentsInChildren<Renderer>()){part.shadowCastingMode=ShadowCastingMode.Off;part.receiveShadows=false;}
   cargo.SetActive(false);var visual=new SerializedObject(root.GetComponent<CarVisualController>());visual.FindProperty("oilLeakMarker").objectReferenceValue=cargo;visual.FindProperty("oilOutlet").objectReferenceValue=outlet.transform;visual.FindProperty("oilDrips").objectReferenceValue=drips;visual.ApplyModifiedPropertiesWithoutUndo();
   var car=new SerializedObject(root.GetComponent<CarController>());var parts=root.GetComponentsInChildren<Renderer>(true);var array=car.FindProperty("carRenderers");array.arraySize=parts.Length;for(int i=0;i<parts.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=parts[i];car.ApplyModifiedPropertiesWithoutUndo();
  }
  static void Part(Transform parent,string name,string mesh,string material)
  {
   var item=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));item.transform.SetParent(parent,false);item.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"Models/"+mesh+".asset");item.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Art+"Materials/"+material+".mat");
  }
  static void EnsureAssets()
  {
   Shader ribbon=Shader.Find("CarJam/Oil Ribbon");if(ribbon==null||ShaderUtil.ShaderHasError(ribbon))throw new InvalidOperationException("Oil Ribbon shader must import without errors.");
   MaterialAt("OilRibbon",ribbon,Color.white);Shader lit=Shader.Find("Universal Render Pipeline/Lit");MaterialAt("OilDrumBlack",lit,new Color32(29,31,35,255),.15f,.48f);MaterialAt("OilDrumMetal",lit,new Color32(89,96,104,255),.45f,.52f);
   var bead=new Mesh();bead.vertices=new[]{Vector3.up*.5f,Vector3.down*.5f,Vector3.left*.5f,Vector3.right*.5f,Vector3.forward*.5f,Vector3.back*.5f};bead.triangles=new[]{0,4,3,0,3,5,0,5,2,0,2,4,1,3,4,1,5,3,1,2,5,1,4,2};bead.RecalculateNormals();bead.RecalculateBounds();SaveMesh(bead,"OilBead");
   var temporary=new List<Mesh>();var black=new List<CombineInstance>();var metal=new List<CombineInstance>();Vector3 centre=new Vector3(0,.295f,-.035f);
   Mesh drum=Lathe(new[]{new Vector2(-.144f,.075f),new Vector2(-.134f,.09f),new Vector2(.134f,.09f),new Vector2(.144f,.075f)},true);temporary.Add(drum);Add(black,drum,centre,Quaternion.identity,Vector3.one);
   foreach(float x in new[]{-.133f,-.053f,.053f,.133f})
   {
    float radius=Mathf.Abs(x)>.1f?.091f:.096f;Mesh band=Lathe(new[]{new Vector2(x-.007f,radius-.003f),new Vector2(x-.004f,radius),new Vector2(x+.004f,radius),new Vector2(x+.007f,radius-.003f)},false);temporary.Add(band);Add(metal,band,centre,Quaternion.identity,Vector3.one);
   }
   Mesh cylinder=PrimitiveMesh(PrimitiveType.Cylinder),cube=PrimitiveMesh(PrimitiveType.Cube);
   foreach(float x in new[]{-.10f,.10f})Add(black,cube,new Vector3(x,.206f,-.035f),Quaternion.identity,new Vector3(.03f,.025f,.16f));
   foreach(float side in new[]{-1f,1f})Add(metal,cylinder,new Vector3(side*.146f,.314f,-.060f),Quaternion.Euler(0,0,90),new Vector3(.031f,.003f,.031f));
   Vector3 hole=new Vector3(.06f,.257f,-.116f),end=new Vector3(0,.183f,-.285f),line=end-hole;
   Add(black,cylinder,(hole+end)*.5f,Quaternion.FromToRotation(Vector3.up,line.normalized),new Vector3(.015f,line.magnitude*.5f,.015f));Add(metal,cylinder,hole,Quaternion.FromToRotation(Vector3.up,line.normalized),new Vector3(.035f,.008f,.035f));
   Add(black,AssetDatabase.LoadAssetAtPath<Mesh>(Art+"Models/OilBead.asset"),end+Vector3.down*.009f,Quaternion.identity,new Vector3(.024f,.035f,.024f));
   Mesh heading=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"Models/VehicleDirection.asset");if(heading!=null)Add(black,heading,new Vector3(0,.067f,.17f),Quaternion.identity,new Vector3(.42f,1,.42f));
   SaveCombined(black,"OilDrumBody");SaveCombined(metal,"OilDrumBands");foreach(Mesh mesh in temporary)UnityEngine.Object.DestroyImmediate(mesh);
  }
  static void Add(List<CombineInstance> list,Mesh mesh,Vector3 position,Quaternion rotation,Vector3 scale){list.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(position,rotation,scale)});}
  static Mesh PrimitiveMesh(PrimitiveType type){var item=GameObject.CreatePrimitive(type);Mesh mesh=item.GetComponent<MeshFilter>().sharedMesh;UnityEngine.Object.DestroyImmediate(item);return mesh;}
  static void SaveCombined(List<CombineInstance> parts,string name){var mesh=new Mesh();mesh.CombineMeshes(parts.ToArray(),true,true);mesh.RecalculateBounds();SaveMesh(mesh,name);}
  static Mesh Lathe(Vector2[] profile,bool cap)
  {
   const int sides=20;var vertices=new List<Vector3>();var triangles=new List<int>();foreach(Vector2 ring in profile)for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides;vertices.Add(new Vector3(ring.x,Mathf.Cos(a)*ring.y,Mathf.Sin(a)*ring.y));}
   for(int ring=1;ring<profile.Length;ring++)for(int i=0;i<sides;i++){int a=(ring-1)*sides+i,b=(ring-1)*sides+(i+1)%sides,c=ring*sides+i,d=ring*sides+(i+1)%sides;triangles.AddRange(new[]{a,b,c,b,d,c});}
   if(cap)for(int end=0;end<2;end++){int ring=end==0?0:profile.Length-1,index=vertices.Count;vertices.Add(new Vector3(profile[ring].x,0,0));for(int i=0;i<sides;i++)if(end==0)triangles.AddRange(new[]{index,ring*sides+(i+1)%sides,ring*sides+i});else triangles.AddRange(new[]{index,ring*sides+i,ring*sides+(i+1)%sides});}
   var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
  }
  static void SaveMesh(Mesh mesh,string name)
  {
   string path=Art+"Models/"+name+".asset";mesh.name=name;Mesh existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing==null)AssetDatabase.CreateAsset(mesh,path);else{EditorUtility.CopySerialized(mesh,existing);EditorUtility.SetDirty(existing);UnityEngine.Object.DestroyImmediate(mesh);}
  }
  static void MaterialAt(string name,Shader shader,Color color,float metallic=0,float smooth=.3f)
  {
   string path=Art+"Materials/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,path);}material.shader=shader;if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",color);if(material.HasProperty("_Metallic"))material.SetFloat("_Metallic",metallic);if(material.HasProperty("_Smoothness"))material.SetFloat("_Smoothness",smooth);EditorUtility.SetDirty(material);
  }
 }
}
#endif
