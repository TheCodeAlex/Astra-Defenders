using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        static readonly Vector3 Brazier=new(5.68f,0,-12.08f);
        readonly List<(MeshRenderer owner,Transform glow,Light lamp,bool fire)> townLights=new(20);
        Material windowGlass;
        Texture2D windowMap;

        void LightFacade(MeshRenderer art,bool garlands)
        {
            // The six Haven meshes share two glass swatches in the Blender palette.
            if(!windowGlass)
            {
                windowMap=new Texture2D(32,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
                windowMap.SetPixels(new Color[32]);
                windowMap.SetPixel(14,0,new Color(.36f,.88f,1));
                windowMap.SetPixel(29,0,new Color(1,.72f,.28f));
                windowMap.Apply(false,true);
                windowGlass=new Material(art.sharedMaterial){name="Haven window glass"};
                windowGlass.SetTexture("_EmissionMap",windowMap);
            }
            art.sharedMaterial=windowGlass;
            for(int side=-1;side<=1;side+=2)
            {
                if(garlands)
                {
                    foreach(var post in Posts)
                        TownLight(art,new Vector3(post.x*side/PlazaScale,4.63f,post.y/PlazaScale),false);
                }
                else TownLight(art,new Vector3(2.88f*side,2.46f,-3.5f),false);
            }
        }

        void LightSquare()
        {
            grove.Braziers(Centre,Brazier);
            for(int side=-1;side<=1;side+=2)
                TownLight(null,Centre+new Vector3(side*Brazier.x,1.15f,Brazier.z),true);
        }

        void TownLight(MeshRenderer owner,Vector3 socket,bool fire)
        {
            var parent=owner?owner.transform:transform;
            var glow=Symbol(parent,parent.TransformPoint(socket),fire?1.06f:.78f,4,fire?14:13);
            glow.name=fire?"Hearth flame":"Lantern halo";
            // One pool of light per storefront. The pair of lamps shares its cost.
            Light lamp=null;
            if(fire || (socket.x>0 && socket.y<3))
            {
                lamp=new GameObject(fire?"Hearth light":"Shop light").AddComponent<Light>();
                lamp.transform.SetParent(parent,false);
                lamp.transform.localPosition=fire?socket+up*.48f:new Vector3(0,1.94f,-3.39f);
                lamp.type=LightType.Point;
                lamp.shadows=LightShadows.None;
                lamp.range=fire?4.6f:4.15f;
                lamp.color=fire?new Color(1,.38f,.085f):new Color(1,.64f,.27f);
            }
            townLights.Add((owner,glow,lamp,fire));
        }

        // Keep the stage camera independent, including while the portal menu is open.
        void RefreshTownLights()
        {
            if(!windowGlass) return;
            windowGlass.SetColor("_EmissionColor",Color.white*(activeQuality>=2?1.55f:.86f));
            if(forgeGlow) forgeGlow.enabled=activePlace==Place.Village && activeQuality>0;
            UpdateTownLights();
        }

        void UpdateTownLights()
        {
            float t=Time.unscaledTime;
            foreach(var (owner,glow,lamp,fire) in townLights)
            {
                bool visible=activePlace==Place.Village && (!owner || !owner.forceRenderingOff);
                bool draw=visible && dusk>.035f && (fire || activeQuality>0);
                if(glow.gameObject.activeSelf!=draw) glow.gameObject.SetActive(draw);
                if(draw)
                {
                    glow.rotation=view.transform.rotation;
                    glow.localScale=one*((fire?1.06f:.78f)*dusk*(1+.07f*Mathf.Sin(t*6+glow.position.x)));
                }
                if(!lamp) continue;
                lamp.enabled=visible && dusk>.035f && activeQuality>=(fire?1:2);
                if(!lamp.enabled) continue;
                float phase=t+glow.position.x;
                lamp.intensity=dusk*(fire?6.6f+.64f*Mathf.Sin(phase*8)+.39f*Mathf.Sin(phase*17):4.4f);
            }
        }
    }
}
