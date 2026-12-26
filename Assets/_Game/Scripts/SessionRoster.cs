using UnityEngine;

namespace Astra
{
    public partial class Session
    {
        static readonly string[] HeroNames={"РЫЦАРЬ","МАГ","ВАРВАР","СЛЕДОПЫТ"};
        static readonly string[] WeaponLabels={"Взмах меча  •  Ближний бой","Посох  •  Дальний бой",
            "Секира  •  Широкий удар","Арбалет  •  Быстрый выстрел"};
        static readonly string[] Ultimates={"Щит рассвета","Звездопад","Вихрь стали","Веер стрел"};
        static readonly string[] UltimateInfo={
            "Удар по кругу, +30 здоровья и −65% входящего урона на 5 с.",
            "Удар по группе в направлении взгляда. Замедляет на 3 с.",
            "Три круговых удара радиусом 6 м. Каждый восстанавливает 8 здоровья.",
            "Пронзающий залп по всем целям в секторе 80° на дальность до 24 м."};
        static readonly int[] Cooldowns={18,22,19,16};
        static string UltimateName(int id)=>Ultimates[id];
        bool RangedHero=>owner==1 || owner==3;
        float BaseDelay(int id)=>id switch {1=>.65f,2=>.94f,3=>.43f,_=>rules.attackDelay};
        float BaseHealth(int id)=>rules.heroHP+(id==2?25:id==3?-10:0);
        static float Power(int id)=>id==2?1.45f:id==3?.76f:1;
        readonly int[] displayed={0,1};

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
                choosingHero=backToRoster;
                backToRoster=false;
                ShowHero(choice/2*2);
                ShowHero(choice/2*2+1);
            }
        }

        void ShowHero(int id)
        {
            PreviewPose(-1);
            displayed[id%2]=id;
            champions[id<2?id+2:id-2].SetActive(false);
            champions[id].SetActive(true);
        }
    }
}
