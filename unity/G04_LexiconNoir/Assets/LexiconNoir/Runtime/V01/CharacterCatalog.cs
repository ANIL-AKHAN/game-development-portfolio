using System;
using System.Collections.Generic;
using UnityEngine;

namespace LexiconNoir.V01
{
    [Serializable]
    public sealed class CharacterRecord
    {
        public string id,caseId,name,role,kind,atlas,visualBrief;
        public int slot,columns=4,rows=3;
        public string PersonId=>id;
        public string ArtKey=>atlas+":"+slot;
        public Rect NormalizedRect=>new Rect((slot%columns)/(float)columns,1f-(slot/columns+1)/(float)rows,1f/columns,1f/rows);
    }

    /// <summary>Stable case-bound artwork; portrait and head always sample the same atlas cell.</summary>
    public static class CharacterCatalog
    {
        [Serializable] sealed class Data {public int schemaVersion,columns,rows;public CharacterRecord[] people;}
        static readonly Dictionary<string,CharacterRecord> byId=new Dictionary<string,CharacterRecord>(StringComparer.Ordinal);
        static readonly Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>(StringComparer.Ordinal);
        static readonly Dictionary<string,Sprite> portraits=new Dictionary<string,Sprite>(StringComparer.Ordinal);
        static readonly Dictionary<string,Sprite> heads=new Dictionary<string,Sprite>(StringComparer.Ordinal);
        static CharacterRecord[] records;
        static IReadOnlyList<CharacterRecord> readOnlyRecords;
        static string retainedCase;

        public static int Count {get{EnsureLoaded();return records.Length;}}
        public static IReadOnlyList<CharacterRecord> Records {get{EnsureLoaded();return readOnlyRecords;}}
        public static IReadOnlyList<CharacterRecord> Entries=>Records;
        public static string RetainedCase=>retainedCase;
        public static int LoadedAtlasCount=>textures.Count;
        public static bool Contains(string personId){EnsureLoaded();return personId!=null&&byId.ContainsKey(personId);}
        public static CharacterRecord Get(string personId)
        {
            EnsureLoaded();
            if(personId==null||!byId.TryGetValue(personId,out var record))throw new ArgumentException("Karakter kimliği katalogda yok: "+personId,nameof(personId));
            return record;
        }
        public static Sprite Portrait(string personId)=>GetSprite(personId,false);
        public static Sprite Head(string personId)=>GetSprite(personId,true);

        static void EnsureLoaded()
        {
            if(records!=null)return;
            var asset=Resources.Load<TextAsset>("Characters/catalog");
            if(!asset)throw new InvalidOperationException("Karakter kataloğu bulunamadı.");
            var data=JsonUtility.FromJson<Data>(asset.text);
            if(data==null||data.schemaVersion!=1||data.people==null||data.people.Length!=610)throw new FormatException("610 kişilik karakter kataloğu geçersiz.");
            var cells=new HashSet<string>(StringComparer.Ordinal);
            foreach(var person in data.people)
            {
                if(string.IsNullOrEmpty(person.id)||string.IsNullOrEmpty(person.caseId)||string.IsNullOrEmpty(person.atlas)||person.columns!=4||person.rows!=3||person.slot<0||person.slot>=12||byId.ContainsKey(person.id)||!cells.Add(person.ArtKey))
                    throw new FormatException("Tekrarlı veya geçersiz karakter/sprite hücresi: "+person.id);
                byId.Add(person.id,person);
            }
            records=data.people;readOnlyRecords=Array.AsReadOnly(records);
        }

        static Sprite GetSprite(string id,bool head)
        {
            var person=Get(id);var cache=head?heads:portraits;
            if(cache.TryGetValue(id,out var existing)&&existing)return existing;
            if(!textures.TryGetValue(person.atlas,out var texture)||!texture)
            {
                texture=Resources.Load<Texture2D>(person.atlas);
                if(!texture)throw new InvalidOperationException("Karakter görseli eksik: "+id+" / "+person.atlas);
                textures[person.atlas]=texture;
            }
            Rect r=PixelRect(person,texture.width,texture.height,head);
            var sprite=Sprite.Create(texture,r,head?new Vector2(.5f,.5f):new Vector2(.5f,0),100,0,SpriteMeshType.FullRect);
            sprite.name=id+(head?"-head":"-portrait");cache[id]=sprite;return sprite;
        }

        public static Rect PixelRect(CharacterRecord person,int textureWidth,int textureHeight,bool head=false)
        {
            float width=textureWidth/(float)person.columns,height=textureHeight/(float)person.rows;
            float x=(person.slot%person.columns)*width,y=textureHeight-(person.slot/person.columns+1)*height;
            // Insets avoid bilinear sampling of an adjoining cell. Full silhouettes stay inside the grid.
            if(!head)return new Rect(x+1,y+1,width-2,height-2);
            // Head cards sample the same upper face/shoulder area, never a second independently generated face.
            return new Rect(x+width*.18f,y+height*.35f,width*.64f,height*.64f);
        }

        /// <summary>Call when changing case, before repainting roster/dossier. Does not preload the complete pool.</summary>
        public static void RetainCase(string caseId)
        {
            EnsureLoaded();if(retainedCase==caseId)return;
            var keep=new HashSet<string>(StringComparer.Ordinal);bool known=false;
            foreach(var record in records)if(record.caseId==caseId){keep.Add(record.atlas);known=true;}
            if(!known)throw new ArgumentException("Karakter vakası bulunamadı: "+caseId,nameof(caseId));
            ReleaseSpritesOutside(portraits,caseId);ReleaseSpritesOutside(heads,caseId);
            var unused=new List<string>();foreach(var pair in textures)if(!keep.Contains(pair.Key))unused.Add(pair.Key);
            foreach(var key in unused){var texture=textures[key];textures.Remove(key);if(texture)Resources.UnloadAsset(texture);}
            retainedCase=caseId;
        }

        static void ReleaseSpritesOutside(Dictionary<string,Sprite> cache,string caseId)
        {
            var unused=new List<string>();foreach(var pair in cache)if(byId[pair.Key].caseId!=caseId)unused.Add(pair.Key);
            foreach(var id in unused){var sprite=cache[id];cache.Remove(id);if(sprite)UnityEngine.Object.Destroy(sprite);}
        }

        /// <summary>Explicit shutdown/reset hook; normal UI page changes keep the active case cached.</summary>
        public static void ReleaseAll()
        {
            foreach(var sprite in portraits.Values)if(sprite)UnityEngine.Object.Destroy(sprite);
            foreach(var sprite in heads.Values)if(sprite)UnityEngine.Object.Destroy(sprite);
            portraits.Clear();heads.Clear();foreach(var texture in textures.Values)if(texture)Resources.UnloadAsset(texture);
            textures.Clear();retainedCase=null;
        }
    }
}
