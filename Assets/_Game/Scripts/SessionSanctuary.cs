using UnityEngine;

namespace Astra
{
    public partial class Session
    {
        PetBook petBook;
        Favorite petCard;
        float petCheer=-10,trainedAt=-10;

        void SyncPet()
        {
            foreach(var p in profiles)
            {
                p.favorite=wallet.favorite;
                p.petLevel=wallet.pets.Level(wallet.favorite);
            }
        }

        string PetName(Favorite pet)=>Animals[(int)pet]+(pet==Favorite.None?"":"   •   Ур. "+wallet.pets.Level(pet));
        static Color PetColor(Favorite kind)=>kind switch
        {Favorite.Kit=>Gold,Favorite.Owl=>Lilac,Favorite.Bear=>Mint,Favorite.Fox=>new Color(1,.54f,.25f),_=>new Color(.38f,.86f,1)};

        void OpenSanctuary()
        {
            petCard=wallet.favorite==Favorite.None?Favorite.Kit:wallet.favorite;
            trainedAt=petCheer=-10;
        }

        bool TrainPet(int expected)
        {
            if(visiting!=4 || saveError || Time.unscaledTime-trainedAt<.8f ||
                !wallet.pets.Raise(petCard,expected,petBook,wallet,Vault)) return false;
            SyncPet();
            SaveAccount();
            trainedAt=petCheer=celebrated=Time.unscaledTime;
            sound.Play(Cue.Level);
            return true;
        }

        void SanctuaryUI()
        {
            Panel(-1500,-1200,4300,3100,new Color(.015f,.04f,.05f,.09f));
            Frame(24,25,507,79,Mint);
            Text(46,34,205,"Зоолог",14,Mint);
            Text(46,54,205,"Элисса",25,Paper);
            Treasury(335,40);
            Frame(548,25,706,79,Mint);
            Text(570,43,320,"ПИТОМЦЫ",26,Mint);
            Text(863,48,175,$"Открыто   {wallet.pets.Owned} / {PetCollection.Count}",16,Gold,true);
            if(Button(1057,39,177,"Назад   Esc")){visiting=-1;return;}
            for(int i=1;i<=PetCollection.Count;i++)
            {
                var pet=(Favorite)i;
                int level=wallet.pets.Level(pet);
                int x=548+(i-1)*143;
                var tone=PetColor(pet);
                bool on=pet==petCard;
                var box=new Rect(x,119,134,143);
                Frame(x,119,134,143,on?tone:Brass);
                if(on || box.Contains(Event.current.mousePosition)) Panel(x+2,121,130,139,Ocean);
                if(on) Panel(x,259,134,3,tone);
                AnimalIcon(i,x+67,162,level>0 || on?tone:Muted);
                if(level==0) Emblem(7,x+114,140,26);
                if(wallet.favorite==pet) {Diamond(x+113,139,13,Mint);Diamond(x+113,139,6,Paper);}
                Text(x+5,187,124,Animals[i],15,on?tone:Paper,true);
                Text(x+5,219,124,level==0?"Закрыто":wallet.favorite==pet?$"Со мной  •  {level}":$"Ур. {level}",
                    14,wallet.favorite==pet?Mint:level==0?Muted:Gold,true);
                if(GUI.Button(box,GUIContent.none,GUIStyle.none) && !on)
                {
                    petCard=pet;
                    trainedAt=petCheer=-10;
                    sound.Play(Cue.Tap);
                    return;
                }
            }
            Frame(24,606,507,88,Mint);
            Text(40,615,475,wallet.favorite==Favorite.None?"Без питомца":"Со мной    •    "+PetName(wallet.favorite),20,Mint,true);
            Text(40,652,475,wallet.favorite==Favorite.None?"Выберите друга из коллекции":
                PetCollection.Benefit(wallet.favorite,wallet.pets.Level(wallet.favorite)),16,Paper,true);
            if(petCard==Favorite.None)
            {
                Frame(548,281,706,158,Mint);
                Text(570,316,662,"Питомец остался у Элиссы",21,Paper,true);
                Text(570,368,662,"Нажмите на карточку, чтобы выбрать нового друга",16,Muted,true);
                return;
            }

            var color=PetColor(petCard);
            int rank=wallet.pets.Level(petCard),ownerId=wallet.lastHero;
            bool active=wallet.favorite==petCard,max=rank==PetCollection.Limit;
            float age=Time.unscaledTime-trainedAt;
            Frame(548,278,706,416,color);
            Text(571,291,357,Animals[(int)petCard],25,color);
            string state=age<1.6f?(rank==1?"Новый питомец!":"Новый уровень!") :
                rank==0?"Знакомство":max?"Высший уровень":"Уровень "+rank;
            Text(906,296,187,state,15,age<1.6f?Mint:Gold,true);
            for(int j=0;j<4;j++)
            {
                int x=1112+j*35;
                if(j<3) Panel(x,310,35,2,Brass);
                Diamond(x,311,15,j<rank?color:Brass);
                Diamond(x,311,7,j<rank?Paper:Ink);
            }
            Panel(570,342,661,69,Ocean);
            Text(580,346,290,rank==0?"После открытия":active?"Действует сейчас":"Бонус питомца",13,Muted,true);
            Text(579,370,292,PetCollection.Benefit(petCard,rank),16,Paper,true);
            Diamond(899,376,9,color);
            Text(919,346,301,max?"Развитие завершено":"Уровень "+(Mathf.Max(rank,1)+1),13,Muted,true);
            Text(919,370,301,max?"Все бонусы получены":PetCollection.Benefit(petCard,Mathf.Max(rank,1)+1),16,Mint,true);

            string hint=petCard==Favorite.Fox?"Уменьшает время восстановления ПКМ с 3 уровня героя":
                active?"Бонус действует в походах за любого героя":"Осмотр питомца не меняет активный бонус";
            var price=petBook.Price(petCard,rank);
            if(!max)
            {
                void Cost(int index,LootKind kind,int have,int need)
                {
                    int x=570+index*223;
                    bool gold=kind==LootKind.Gear;
                    Frame(x,431,214,78,have<need?Coral:Ocean);
                    if(gold) Emblem(5,x+31,470,40);else ResourceIcon(kind,x+8,448,44);
                    Text(x+56,439,150,gold?"Золото":book.Get(kind).title,14,Paper);
                    Text(x+56,469,150,have+" / "+need,15,have<need?Coral:Mint);
                    if(new Rect(x,431,214,78).Contains(Event.current.mousePosition))
                        hint=kind switch
                        {
                            LootKind.Gear=>"Золото дают за победы в походах",
                            LootKind.Crystal=>"Кристаллы выпадают из элитных врагов и боссов",
                            LootKind.Relic=>"Звезда Астры встречается в сундуках главы и у элитных врагов",
                            _=>"Вырастите растение в магическом саду"
                        };
                }
                Cost(0,LootKind.Gear,wallet.gold,price.gold);
                Cost(1,price.plant,Vault.Count(price.plant,ownerId),price.herbs);
                Cost(2,price.rare,Vault.Count(price.rare,ownerId),price.gems);
            }
            else
            {
                for(int i=0;i<5;i++) Diamond(825+i*38,453,9+4*Mathf.Sin(Time.unscaledTime*3+i),color);
                Text(575,473,647,"Золотая медаль и сияющий круг",17,Gold,true);
            }
            Text(576,522,652,hint,15,color,true);
            Text(576,553,652,max?"Уровень сохранится при смене питомца":"Материалы    •    Сумка героя ("+HeroNames[ownerId]+") и склад",14,Muted,true);
            Panel(570,593,662,1,Brass);
            if(rank>0 && !saveError)
            {
                if(Button(570,620,287,active?"Оставить у Элиссы":"Взять с собой"))
                {
                    ChooseFavorite(active?Favorite.None:petCard);
                    return;
                }
            }
            else Text(570,628,287,saveError?"Выбор недоступен":"Пока не в коллекции",15,Muted,true);
            string reason=saveError?"Запись отключена":max?"Максимум":age<.8f?"Готово":
                !price.CanPay(ownerId,wallet,Vault)?"Не хватает ресурсов":null;
            if(reason==null)
            {
                if(Primary(873,616,358,rank==0?"Открыть питомца":"Повысить до ур. "+(rank+1))) TrainPet(rank);
            }
            else
            {
                Panel(873,616,358,54,Ocean);
                Text(873,627,358,reason,17,max?Mint:Muted,true);
            }
        }
    }
}