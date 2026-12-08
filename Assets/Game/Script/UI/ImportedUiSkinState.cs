using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace CarJam
{
    [DisallowMultipleComponent]
    public sealed class ImportedUiSkinState : MonoBehaviour
    {
        private struct ControlFace { public Selectable Control;public HomeSurfaceGraphic Face; }
        private readonly List<ControlFace> controls=new List<ControlFace>();
        private void Awake()
        {
            foreach(var face in GetComponentsInChildren<HomeSurfaceGraphic>(true))
            {
                if(face.name!="ImportedSurface")continue;var control=face.GetComponentInParent<Selectable>(true);
                if(control!=null)controls.Add(new ControlFace{Control=control,Face=face});
            }
        }
        private void LateUpdate()
        {
            foreach(var item in controls)if(item.Face!=null&&item.Control!=null)item.Face.color=item.Control.IsInteractable()?Color.white:new Color(.63f,.66f,.7f,.88f);
        }
    }
}
