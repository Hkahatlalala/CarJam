using System;
using System.Globalization;
using System.Text;
using UnityEngine;
namespace CarJam
{
    public static class LocalPlayerProfile
    {
        private const string Prefix="CarJam.Profile.";
        public static string Name{get{Ensure();return PlayerPrefs.GetString(Prefix+"Name");}}
        public static int Avatar=>Mathf.Clamp(PlayerPrefs.GetInt(Prefix+"Avatar",0),0,8);
        public static bool IsAvatarLocked(int index)=>(index==1||index==5||index==7)&&!GarageInventory.IsOwned(index);
        public static string Joined{get{Ensure();return PlayerPrefs.GetString(Prefix+"Joined");}}
        private static void Ensure()
        {
            bool save=false;
            if(!PlayerPrefs.HasKey(Prefix+"Name")){PlayerPrefs.SetString(Prefix+"Name","Player_"+UnityEngine.Random.Range(1000,10000));save=true;}
            if(!PlayerPrefs.HasKey(Prefix+"Joined")){PlayerPrefs.SetString(Prefix+"Joined",DateTime.Now.ToString("MM/yyyy",CultureInfo.InvariantCulture));save=true;}
            if(save)PlayerPrefs.Save();
        }
        public static string NormalizeName(string value)
        {
            var clean=new StringBuilder();foreach(char c in (value??"").Trim())if(!char.IsControl(c)&&c!='<'&&c!='>')clean.Append(c);
            string text=clean.ToString().Trim();var parts=StringInfo.GetTextElementEnumerator(text);clean.Clear();int count=0;
            while(parts.MoveNext()&&count++<20)clean.Append(parts.GetTextElement());return clean.ToString();
        }
        public static bool Save(string name,int avatar)
        {
            name=NormalizeName(name);avatar=Mathf.Clamp(avatar,0,8);if(name.Length==0||(IsAvatarLocked(avatar)&&avatar!=Avatar))return false;Ensure();PlayerPrefs.SetString(Prefix+"Name",name);PlayerPrefs.SetInt(Prefix+"Avatar",avatar);PlayerPrefs.Save();return true;
        }
    }
}
