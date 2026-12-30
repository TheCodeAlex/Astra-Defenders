using UnityEngine;
using static UnityEngine.Vector3;

namespace Astra
{
    public partial class Session
    {
        Material riftSkin,meridianSkin;
        Transform fangs,scar;
        LineRenderer boundary;
        const float RiftSpan=.78f;
        float slammedAt=-10;
        static readonly int ChargeId=Shader.PropertyToID("_Charge"),AfterId=Shader.PropertyToID("_After");
        Renderer mantle,damageOverlay;
        Material fractureSkin;
        readonly Transform[] dials=new Transform[2];

        void PrepareRelics()
        {
            mantle=forge.Mount(transform,"MeridianKeep",zero,Quaternion.identity);
            meridianSkin=new Material(mantle.sharedMaterial){name="Meridian inlay"};
            mantle.sharedMaterial=meridianSkin;
            // Same mesh and transform as the stonework, including the raised ornaments.
            damageOverlay=forge.Mount(mantle.transform,"MeridianKeep",zero,Quaternion.identity);
            damageOverlay.name="Core fractures";
            damageOverlay.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            fractureSkin=new Material(Resources.Load<Shader>("Fractures"));
            damageOverlay.sharedMaterial=fractureSkin;
            damageOverlay.enabled=false;
            for(int i=0;i<2;i++)
            {
                var r=forge.Mount(transform,"MeridianDial",up*6.35f,Quaternion.identity,i==0?1:.79f);
                r.sharedMaterial=meridianSkin;
                dials[i]=r.transform;
            }

            // Wave plans contain at most one king. Keep all warning geometry across waves.
            riftSkin=new Material(Resources.Load<Shader>("Rift"));
            boundary=Ring(zero,rules.stompRadius,danger,.12f);
            boundary.transform.SetParent(transform,true);
            boundary.gameObject.SetActive(false);
            scar=Symbol(transform,zero,rules.stompRadius,3,2);
            scar.GetComponent<Renderer>().sharedMaterial=riftSkin;
            scar.gameObject.SetActive(false);
            fangs=forge.Mount(transform,"RiftFangs",zero,Quaternion.identity).transform;
            fangs.gameObject.SetActive(false);
        }

        void AnimateMeridian(float hit)
        {
            float t=Time.time;
            for(int i=0;i<2;i++)
            {
                var ring=dials[i];
                float sign=i==0?1:-1;
                ring.position=coreGem.position;
                ring.rotation=Quaternion.Euler(0,sign*t*26,0)*
                    Quaternion.Euler(i==0?27:69,0,sign*(6+coreStage*3)*Mathf.Sin(t*1.6f))*
                    Quaternion.Euler(0,sign*t*42,0);
            }
            Color c=Color.Lerp(Color.white,gemColors[coreStage],coreStage==0?.09f:.42f);
            meridianSkin.SetColor("_BaseColor",c);
            meridianSkin.SetColor("_EmissionColor",Color.white*(.54f+hit*2.35f));
        }

        void SignalRift(Foe boss)
        {
            slammedAt=-10;
            fangs.gameObject.SetActive(false);
            boss.warning=boundary;
            boundary.transform.position=boss.Pos+up*.25f;
            boundary.gameObject.SetActive(true);
            scar.position=boss.Pos+up*.229f;
            scar.gameObject.SetActive(true);
            riftSkin.SetFloat(AfterId,-1);
            riftSkin.SetFloat(ChargeId,0);
        }

        void EndWarning(Foe boss)
        {
            if(boss.Boss) ClearOmens();
            if(!boss.warning) return;
            boss.warning=null;
            boundary.gameObject.SetActive(false);
            scar.gameObject.SetActive(false);
        }

        void BreakGround(Foe boss)
        {
            CameraImpulse(1-Mathf.InverseLerp(rules.stompRadius,22,Distance(hero.position,boss.Pos)));
            EndWarning(boss);
            slammedAt=Time.time;
            scar.position=boss.Pos+up*.229f;
            scar.gameObject.SetActive(true);
            riftSkin.SetFloat(AfterId,0);
            fangs.position=boss.Pos+up*.12f;
            fangs.localScale=one*.01f;
            fangs.gameObject.SetActive(true);
            Sparks(boss.Pos,3,28,5);
        }

        void TickRift()
        {
            if(slammedAt<0) return;
            float age=(Time.time-slammedAt)/RiftSpan;
            if(age>=1)
            {
                fangs.gameObject.SetActive(false);
                scar.gameObject.SetActive(false);
                slammedAt=-10;
                return;
            }
            float radius=rules.stompRadius;
            float growth=1-Mathf.Pow(1-age,3);
            float height=Mathf.SmoothStep(0,1,age*4)*Mathf.SmoothStep(1,0,(age-.32f)/.68f);
            fangs.localScale=new Vector3(growth,Mathf.Max(height,.001f),growth)*radius;
            riftSkin.SetFloat(AfterId,age);
        }

        void BossStrip()
        {
            bool charging=king.windup>0;
            float ratio=king.hp.Value/king.max;
            if(stage!=null)
            {
                Frame(823,18,256,61,charging?Coral:Brass);
                bool enraged=ratio<=stage.bossPhase;
                Text(832,20,238,stage.title.ToUpperInvariant()+(enraged?"   II":"   I"),15,Paper,true);
                Meter(836,50,230,ratio,Coral,7);
                Panel(836+230*stage.bossPhase,48,2,11,Gold);
                Text(829,55,244,$"{Mathf.CeilToInt(king.hp.Value)} / {Mathf.CeilToInt(king.max)}",12,Gold,true);
            }
            else ClassicBossStrip(charging,ratio);
            StatusBadges(king.status,stage!=null?950:640,stage!=null?91:164,true);
            if(!charging || !hp.Alive || match.Finished || Free) return;
            ShowDanger();
        }

        void ClassicBossStrip(bool charging,float ratio)
        {
            Frame(406,89,468,61,charging?Coral:Brass);
            // A crown and a pip per five waves identify the encounter.
            for(int j=-1;j<=1;j++)
            {
                Diamond(436+10*j,109+4*Mathf.Abs(j),8,Gold);
                Panel(433+10*j,112+4*Mathf.Abs(j),6,10,Gold);
            }
            Panel(422,124,28,4,Gold);
            for(int i=0;i<4;i++) Diamond(422+i*9,137,5,i<=(match.wave/5)?Gold:Muted*.54f);
            Text(470,93,260,"КОРОЛЬ СКОРПИОНОВ",16,Paper);
            Text(727,94,137,$"{Mathf.CeilToInt(king.hp.Value)} / {Mathf.CeilToInt(king.max)}",15,Gold,true);
            Meter(471,124,384,ratio,Coral,10);
            for(int i=1;i<4;i++) Panel(470+96*i,124,2,10,Ink);
        }

        void ShowDanger()
        {
            float range=Distance(king.Pos,hero.position);
            bool unsafeArea=range<=rules.stompRadius;
            for(int i=0;i<omenCount;i++)
                if(Distance(omens[i].transform.position-up*.28f,hero.position)<=OmenRadius) unsafeArea=true;
            if(range>rules.stompRadius+2 && omenCount==0) return;
            Color accent=unsafeArea?Coral:Mint;
            Frame(454,526,372,56,accent);
            Text(466,531,277,unsafeArea?"Выйдите из круга":"Вы вне зоны удара",18,accent,true);
            Text(727,531,91,$"{Mathf.Ceil(10*king.windup)/10:0.0} с",18,Paper,true);
            Meter(470,568,340,king.windup/rules.warningTime,accent,5);
        }
    }
}
