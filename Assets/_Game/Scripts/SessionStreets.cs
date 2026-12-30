using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        void PlaceArchitect()
        {
            // A pre-expansion house can occupy the preferred meeting point.
            foreach(var spot in new[]{Stops[Architect],new Vector3(-17,0,-13),new Vector3(-9,0,-15)})
            {
                var point=new Vector2(spot.x,spot.z);
                bool obstructed=(spot-Stops[5]).sqrMagnitude<16;
                foreach(var lot in Lots)
                {
                    if(lot.Original || lot.kind==YardKind.Paving) continue;
                    var rect=lot.Bounds(blueprints);
                    if(DistanceToLot(rect,point)<2.1f || DistanceToLot(rect,point-Vector2.up*1.72f)<.5f ||
                       lot.kind>=YardKind.Garden && (lot.Door-point).sqrMagnitude<7.6f) obstructed=true;
                }
                if(!obstructed){Stops[Architect]=spot;break;}
            }
        }

        // Permanent streets sit outside the plots that can be edited by players.
        void ResidentialRows()
        {
            void Facade(string model,float x,float z,float yaw,float size)
            {
                var art=forge.Mount(transform,model,Centre+right*x+forward*z,Quaternion.Euler(0,yaw,0),size);
                art.sharedMaterial=windowGlass;
                scenery.Add(art);
                if(model=="YardTree") return;
                TownLight(art,new Vector3(-.74f,1.31f,-1.23f),false);
            }
            for(int side=-1;side<=1;side+=2)
            {
                Facade("YardHome",side*7.7f,21.5f,side*7,2.25f);
                Facade("YardWorkshop",side*15.3f,21.4f,side*16,2.47f);
                Facade("YardStore",side*8.6f,-22.3f,180-side*5,2.22f);
                Facade("YardHome",side*16.5f,-22.7f,180-side*19,2.63f);
                Facade("YardWorkshop",side*29.6f,2.1f,side*88,2.39f);
                Facade("YardHome",side*29.8f,-14.5f,side*112,2.5f);
                Facade("YardTree",side*11.4f,20.8f,0,1.73f);
                Facade("YardTree",side*12.3f,-21.5f,10,1.61f);
                Facade("YardTree",side*28,7.2f,15,2.05f);
                Facade("YardTree",side*27.8f,-10.6f,25,1.64f);
            }
        }
    }
}