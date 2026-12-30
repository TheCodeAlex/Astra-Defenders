using UnityEngine;

namespace Astra
{
    public partial class Session
    {
        static readonly string[] HeroNames={"РЫЦАРЬ","МАГ","ВАРВАР","СЛЕДОПЫТ"};
        static readonly string[] WeaponLabels={"Взмах меча  •  Ближний бой","Посох  •  Дальний бой",
            "Секира  •  Широкий удар","Арбалет  •  Быстрый выстрел"};
        static readonly string[] Ultimates={"Щит рассвета","Звездопад","Вихрь стали","Веер стрел"};
        static string SignatureInfo(int id,Signature s)=>id switch
        {
            0=>$"Круг {s.radius:0.#} м, +{s.heal} здоровья и −{(1-s.ShieldFactor)*100:0}% урона на {s.duration:0.#} с",
            1=>$"Круг {s.radius:0.#} м, замедление на {s.Slow(false)*100:0}% на {s.duration:0.#} с",
            2=>$"Ударов {s.hits} по кругу {s.radius:0.#} м, каждый даёт +{s.heal} здоровья",
            _=>$"Пронзающий залп в секторе {s.angle}° на {s.radius:0.#} м"+(s.Mastered?"  •  +25% в центре":"")
        };
        static string UltimateName(int id)=>Ultimates[id];
        bool RangedHero=>owner==1 || owner==3;
        float BaseDelay(int id)=>id switch {1=>.65f,2=>.94f,3=>.43f,_=>rules.attackDelay};
        float BaseHealth(int id)=>rules.heroHP+(id==2?25:id==3?-10:0);
        static float Power(int id)=>id==2?1.45f:id==3?.76f:1;

        void InitRoster()
        {
            System.Array.Resize(ref champions,HeroNames.Length);
            for(int i=0;i<2;i++)
            {
                var anchor=champions[i].transform;
                if(menu) anchor.position+=Vector3.right*(i==0?-.5f:.5f);
                var template=Resources.Load<GameObject>("Champions/"+(i==0?"barbarian":"rogue_hooded"));
                var actor=Instantiate(template,anchor.position,anchor.rotation);
                actor.transform.localScale=anchor.localScale;
                actor.SetActive(false);
                champions[i+2]=actor;
            }
            if(menu)
            {
                ShowHero(choice/2*2);
                ShowHero(choice/2*2+1);
            }
        }

        void ShowHero(int id)
        {
            PreviewPose(-1);
            champions[id<2?id+2:id-2].SetActive(false);
            champions[id].SetActive(true);
        }
    }
}
