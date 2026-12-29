using System;
using UnityEngine;
using UnityEngine.UI;
using static EscapeFromSahur.PlayerProfile;
using static EscapeFromSahur.Texts;
using static EscapeFromSahur.MenuVisuals;

namespace EscapeFromSahur
{
    public sealed partial class PrototypeScreen
    {
        void Tabs(string[] titles,Action<int> change)
        {
            float width=(ContentWidth-12*(titles.Length-1))/titles.Length;
            for(int i=0;i<titles.Length;i++)
            {
                int n=i;
                Button(viewport,titles[i],()=>change(n),i*(width+12),0,width,86,tab==i);
            }
        }
        void SetupPage()
        {
            float w=ContentWidth,h=viewport.rect.height;
            float left=w*.32f,posterWidth=Mathf.Min(w*.235f,h*.49f);
            var art=At(viewport,"Night",left+24,0,posterWidth,h);
            var poster=art.gameObject.AddComponent<RawImage>();
            int panel=modeId=="free"?5:Selected;
            poster.texture=Resources.Load<Texture2D>("MenuArt/Faces");
            float width=Mathf.Min(.326f,.488f*posterWidth/h*poster.texture.height/poster.texture.width);
            poster.uvRect=new Rect((panel%3+.5f)/3-width*.5f,panel<3?.506f:.006f,width,.488f);
            poster.raycastTarget=false;
            string Free()=>T("Свободный режим","Free roam");
            for(int i=0;i<=Modes.Length;i++)
            {
                string id=i==Modes.Length?"free":Modes[i];
                bool selected=id==modeId;
                float step=(h+12)/(Modes.Length+1);
                var choice=Button(viewport,id=="free"?Free():ModeName(i),()=>{
                    modeId=id; Render();
                },0,i*step,left,step-12,selected);
                if(selected) Paint(At(choice.transform,"Selected",0,0,7,step-12),Paper);
            }
            string description=modeId switch
            {
                "free"=>T("Сахур патрулирует двор, но не ловит вас. Исследуйте карту без ограничения времени.","Sahur patrols without catching you. Explore with no time limit."),
                "ghost"=>T("Дом и двор без Сахура. Можно спокойно изучить комнаты и укрытия.","No Sahur. Learn the rooms and hiding places in peace."),
                "easy"=>T("Вы можете убежать от Сахура. Заперт только гараж с машиной.","You can outrun Sahur. Only the car bay is locked."),
                "normal"=>T("Вы с Сахуром бежите одинаково быстро. Может появиться сейф.","Sahur matches your pace. A safe may appear."),
                "hard"=>T("Нужен фиолетовый ключ. На шкафу может быть кодовый замок.","Find the purple key. The locker may need a PIN."),
                _=>T("Сахур проверяет укрытия. Нужны два предохранителя. Возможен кодовый замок.","Sahur checks hiding spots. Two fuses required. The locker may need a PIN.")
            };
            float x=left+posterWidth+58,details=w-x-12;
            Label(viewport,(modeId=="free"?Free():ModeName(Selected)).ToUpperInvariant(),x,10,details,92,50,Paper,true);
            bool campaign=panel>=1 && panel<=4;
            if(campaign)
            {
                float strip=(details-16)/2;
                float drain=DifficultyStats.Drain(modeId);
                int seconds=drain>0 ? Mathf.RoundToInt(DifficultyStats.BatterySeconds/drain) : 0;
                for(int i=0;i<2;i++)
                {
                    var stat=At(viewport,"Stats",x+i*(strip+16),106,strip,74);
                    Paint(stat,Neutral);
                    var symbol=At(stat,"Icon",10,8,58,58).gameObject.AddComponent<RawImage>();
                    int icon=i==0?5:8;
                    symbol.texture=Resources.Load<Texture2D>("MenuArt/Actions");
                    symbol.uvRect=new Rect(icon%4*.25f+.001f,.751f-icon/4*.25f,.248f,.248f);
                    symbol.color=Gold;
                    symbol.raycastTarget=false;
                    Label(stat,i==0?T("5 ночей","5 nights"):seconds==0?T("Без лимита","Unlimited"):$"{seconds/60}:{seconds%60:00}",
                        77,0,strip-83,74,27,Paper,true);
                }
                DifficultyComparison(x,details);
            }
            float top=campaign?417:108;
            Label(viewport,description,x,top,details,h-top-132,32,Muted);
            Button(viewport,T("НАЧАТЬ","START"),()=>{ supplies=0; Launch(false); },x,h-114,details,114,true);
        }
        void DifficultyComparison(float x,float width)
        {
            const string baseline="normal";
            bool normal=modeId==baseline;
            Label(viewport,normal?T("Базовые показатели","Base stats"):T("По сравнению с обычным режимом","Compared with Normal"),
                x,189,width,38,24,Muted,true);
            string speed=T(" м/с"," m/s");
            void Stat(int index,string name,float value,float reference,string unit,bool higherHelps=false)
            {
                var row=At(viewport,"Stat "+index,x,230+index*45,width,42);
                if(index%2==0)Paint(row,Neutral);
                Label(row,name,12,0,width*.5f,42,25,Paper);
                float right=normal?width-12:width*.78f;
                string number=value.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);
                if(!P.english)number=number.Replace('.',',');
                Text(At(row,"Value",right-width*.26f,0,width*.26f,42),number+unit,24,Paper,true,TextAnchor.MiddleRight);
                if(normal)return;
                int delta=Mathf.RoundToInt(100*(value/reference-1));
                Color tint=delta==0?Muted:(delta>0)==higherHelps?new Color(.52f,.87f,.66f):Gold;
                string change=delta==0?"0%":(delta>0?"+":"−")+Mathf.Abs(delta)+"%";
                Text(At(row,"Change",right,0,width-right-12,42),change,26,tint,true,TextAnchor.MiddleRight);
            }
            Stat(0,T("Ваш бег","Your speed"),DifficultyStats.Run(modeId),DifficultyStats.Run(baseline),speed,true);
            Stat(1,T("Бег Сахура","Sahur's speed"),DifficultyStats.Chase(modeId),DifficultyStats.Chase(baseline),speed);
            Stat(2,T("Зрение Сахура","Sight range"),DifficultyStats.Sight(modeId),DifficultyStats.Sight(baseline),T(" м"," m"));
            Stat(3,T("Расход заряда","Battery drain"),DifficultyStats.Drain(modeId),DifficultyStats.Drain(baseline),"×");
        }
        void UpgradeToggle(float x,float y,float width)
        {
            Button(viewport,noUpgrades?T("Без улучшений","No upgrades"):T("Улучшения включены","Upgrades enabled"),
                ()=>{noUpgrades=!noUpgrades;Render();},x,y,width,80,noUpgrades);
        }
        void LoadoutPage()
        {
            float w=ContentWidth,bottom=viewport.rect.height;
            float width=(w-64)/5;
            Label(viewport,ModeName(Selected).ToUpperInvariant()+"    /    "+(Restricted?
                T("Припасы недоступны","Supplies unavailable"):
                T("Выберите до двух разных припасов","Choose up to two supplies")),0,0,w,54,26,Gold,true);
            for(int i=0;i<5;i++)
            {
                int bit=1<<i;
                bool chosen=(supplies&bit)!=0;
                var row=At(viewport,Product(i),i*(width+16),75,width,335);
                Paint(row,chosen?new Color(.21f,.16f,.1f):new Color(.075f,.115f,.13f));
                Paint(At(row,"Selection",0,0,width,4),chosen?Gold:Muted);
                Icon(row,i,(width-134)/2,14,134,true);
                Text(At(row,"Item",4,148,width-8,46),Product(i),24,Paper,true,TextAnchor.MiddleCenter);
                Text(At(row,"Stock",4,194,width-8,44),T("В запасе: ","In stock: ")+P.stock[i],21,Muted,false,TextAnchor.MiddleCenter);
                Button(row,chosen?T("Выбрано","Selected"):T("Взять","Take"),()=>{
                    if(chosen)supplies^=bit;
                    else if((supplies&(supplies-1))==0)supplies|=bit;
                    else {Toast(T("Можно взять только два разных припаса.","Choose up to two different supplies."));return;}
                    Render();
                },10,246,width-20,74,chosen,-1,!Restricted && P.stock[i]>0);
            }
            UpgradeToggle(0,bottom-86,w*.43f);
            Button(viewport,T("НАЧАТЬ НОЧЬ","START THE NIGHT"),()=>Launch(false),w*.47f,bottom-90,w*.53f,90,true);
        }

        void StorePage()
        {
            Tabs(new[]{T("Припасы","Supplies"),T("Улучшения","Upgrades"),T("Фонари","Flashlights")},i=>{tab=i;Render();});
            var list=Scroll(104);
            float w=ContentWidth-12;
            for(int i=tab*5;i<Math.Min(12,tab*5+5);i++)
            {
                int n=i,price=P.Price(i);
                bool max=i>=5 && i<10 && price==0;
                bool equipped=i>=10 && P.skin==i-9;
                var row=Row(list,Product(i),214);
                Icon(row,i,18,18,178,true);
                Label(row,Product(i),218,18,w-602,78,Heading,Paper,true);
                string info=i<5?T("На одну игру. В запасе: ","Single use. In stock: ")+P.stock[i]:
                    i<10?T("Уровень ","Level ")+P.levels[i-5]+" / "+MaxUpgrade:
                    T("Внешний вид фонаря","Flashlight finish");
                if(i>=5 && i<10)
                {
                    Label(row,info,218,94,w-602,54,BodySize,Muted);
                    float step=Mathf.Min(88,(w-602)/MaxUpgrade);
                    for(int j=0;j<MaxUpgrade;j++)
                        Paint(At(row,"Level",218+j*step,162,step-8,12),j<P.levels[i-5]?Gold:Neutral);
                }
                else Label(row,info,218,101,w-602,94,BodySize,Muted);
                string action=max?T("Максимум","Max level"):equipped?T("Выбрано","Equipped"):
                    price==0?T("Выбрать","Equip"):T("Купить","Buy");
                if(price>0)
                {
                    Coin(row,w-280,12,68);
                    Label(row,price.ToString("N0"),w-200,12,178,68,42,CoinGold,true);
                }
                Button(row,action,()=>Purchase(n),w-350,price>0?93:54,324,100,!max && !equipped,-1,!max && !equipped);
            }
        }
        void Purchase(int n)
        {
            if(P.Price(n)>P.shards)
            {
                Notice(T("НЕ ХВАТАЕТ МОНЕТ","NOT ENOUGH COINS"));
                return;
            }
            Modal(Product(n),T("Стоимость: ","Price: ")+P.Price(n)+T(" монет. Подтвердить покупку?"," coins. Confirm purchase?"),
                P.Price(n)>0?T("Купить","Buy"):T("Выбрать","Equip"),()=>{
                    if(P.Buy(n)){Render();Toast(T("Готово.","Done."));}
                    else Toast(T("Покупка не выполнена.","Purchase failed."));
                },8);
        }
        void NotesPage()
        {
            var list=Scroll();float w=ContentWidth;
            foreach(string id in NoteIds)
            {
                string key=id;
                bool known=P.notes.Contains(id);
                var r=Row(list,"Note "+id,168);
                Icon(r,known?9:14,18,18,86);
                Label(r,known?T("ЗАПИСКА ","NOTE ")+id:T("НЕИЗВЕСТНАЯ ЗАПИСЬ","UNDISCOVERED NOTE"),124,10,w-430,60,34,known?Paper:Muted,true);
                Label(r,known?Note(id):T("Найдите запись в пансионате.","Find this note in the sanatorium."),124,70,w-430,90,28,Muted);
                Button(r,T("Открыть","Read"),()=>Modal(T("ЗАПИСКА ","NOTE ")+key,Note(key),T("Закрыть","Close"),()=>{},9),
                    w-278,35,236,96,false,-1,known);
            }
        }
        void BadgesPage()
        {
            float w=ContentWidth-12;
            int amount=0;
            foreach(var badge in data.catalog.achievements)
                if(P.pendingAwards.Contains(badge.key)) amount+=int.Parse(badge.fields[3]);
            Label(viewport,T("Открыто   ","Unlocked   ")+P.awards.Count+" / "+(1+System.Linq.Enumerable.Count(data.catalog.achievements)),
                8,0,w-610,96,39,Paper,true);
            if(amount>0) RewardButton(w,amount,false);
            var list=Scroll(112);
            var secret=Row(list,"backstage",196);
            bool found=P.awards.Contains("backstage");
            Icon(secret,found?10:14,25,24,144);
            Label(secret,T("Закулисье","Backstage"),192,12,w-240,72,Heading,found?CoinGold:Paper,true);
            Label(secret,found?T("Вы нашли проход за холодильником","You found the passage behind the fridge"):T("Скрытое достижение","Hidden achievement"),192,83,w-240,104,BodySize,Muted);
            foreach(var badge in data.catalog.achievements)
            {
                bool got=P.awards.Contains(badge.key),pending=P.pendingAwards.Contains(badge.key);
                var r=Row(list,badge.key,196);
                Icon(r,got?10:14,25,24,144);
                string line=Achievement(badge);
                int split=line.IndexOf('•');
                Label(r,split>0?line.Substring(0,split):line,192,12,w-480,72,Heading,got?CoinGold:Paper,true);
                Label(r,split>0?line.Substring(split+1):T("Скрытое достижение","Hidden achievement"),192,83,w-480,104,BodySize,Muted);
                if(got && !pending) Label(r,T("Получено","Claimed"),w-252,35,230,120,32,Muted,true);
                else
                {
                    Coin(r,w-238,62,70);
                    Label(r,"+"+badge.fields[3],w-154,44,142,104,40,CoinGold,true);
                    if(pending) Dot(r);
                }
            }
        }
        void RewardButton(float w,int amount,bool missions)
        {
            var claim=Button(viewport,T("Забрать награды","Claim rewards")+"   +"+amount,()=>{
                if(missions) { if(P.missionCoins!=amount)return; P.missionCoins=0; }
                else { if(P.pendingAwards.Count==0)return; P.pendingAwards.Clear(); }
                P.shards+=amount;
                bool ok=P.Save();
                Render();
                Toast(ok?T("Получено монет: ","Coins collected: ")+amount:T("Не удалось сохранить","Save failed"));
            },w-598,0,598,96,true);
            Dot(claim.transform);
        }
        void DailyPage()
        {
            float w=ContentWidth-12;
            Label(viewport,T("Обновление в 00:00 UTC","Resets at 00:00 UTC"),8,0,w-610,96,34,Muted,true);
            if(P.missionCoins>0) RewardButton(w,P.missionCoins,true);
            var list=Scroll(112);
            for(int i=0;i<3;i++)
            {
                int task=P.tasks[i],goal=Goals[task];bool done=P.progress[i]>=goal;
                var r=Row(list,"Mission "+i,152);Icon(r,11,18,28,82);
                Label(r,TaskName(task),124,12,w-350,50,36,Paper,true);
                Label(r,done?T("Выполнено","Completed"):P.progress[i]+" / "+goal,124,62,320,49,28,Muted);
                Paint(At(r,"Progress track",124,117,w-340,5),new Color(1,1,1,.08f));
                Paint(At(r,"Progress",124,117,(w-340)*Mathf.Clamp01((float)P.progress[i]/goal),5),Gold);
                Coin(r,w-230,45,60);
                Label(r,"+"+(i+1)*50,w-160,44,140,62,36,CoinGold,true);
            }
            var bonus=Row(list,"All missions bonus",87);
            Icon(bonus,12,22,10,64);Label(bonus,T("За все три задания — ещё 100 монет","Complete all three: +100 extra coins"),110,8,w-145,66,24,Gold);
        }
        void SettingsPage()
        {
            Tabs(new[]{T("Звук","Audio"),T("Управление","Controls"),T("Изображение","Display"),T("Язык","Language")},i=>{tab=i;Render();});
            var list=Scroll(102);float w=ContentWidth;
            void Toggle(string name,bool value,Action<bool> apply)
            {
                var row=Row(list,name,134);Label(row,name,32,12,w-420,110,35,Paper,true);
                Button(row,value?T("Включено","On"):T("Выключено","Off"),()=>{apply(!value);P.Apply();P.Save();Render();},
                    w-355,18,308,98,value);
            }
            void Range(string name,int value,int min,int max,Action<int> apply,string sample=null)
            {
                var row=Row(list,name,170);
                Label(row,name,34,8,w-210,62,35,Paper,true);
                var count=Text(At(row,"Value",w-182,5,120,68),value.ToString(),40,Gold,true,TextAnchor.MiddleRight);
                var track=At(row,"Slider",65,67,w-144,94);
                Paint(track,Color.clear,null,true);
                var rail=Node(track,"Track");Stretch(rail,0,39,0,39);
                Paint(rail,new Color(.31f,.32f,.34f));
                var slider=track.gameObject.AddComponent<MenuSettingSave>();
                slider.min=min;slider.max=max;slider.value=value;
                slider.fill=Node(rail,"Fill");Stretch(slider.fill);
                Paint(slider.fill,Gold);
                slider.thumb=Node(track,"Thumb");
                slider.thumb.sizeDelta=Vector2.one*56;
                slider.thumb.anchoredPosition=Vector2.zero;
                Paint(slider.thumb,Paper,Disc);
                Paint(At(slider.thumb,"Center",12,12,32,32),Crimson,Disc);
                if(sample!=null) slider.preview=()=>SoundStage.Play(sample,GetComponentInChildren<Camera>().transform.position);
                slider.changed=v=>{ count.text=v.ToString(); apply(v); P.ApplyVolume(); };
            }
            switch(tab)
            {
                case 0:
                    Range(T("Общая громкость","Master volume"),P.volume,0,10,v=>P.volume=v,"UI.press");
                    Range(T("Музыка","Music"),P.music,0,10,v=>P.music=v);
                    Range(T("Эффекты","Effects"),P.effects,0,10,v=>P.effects=v,"UI.press");
                    Range(T("Угрозы","Threats"),P.threat,0,10,v=>P.threat=v,"Threat.bell_step");
                    Toggle(T("Субтитры с направлением","Directional subtitles"),P.subtitles,v=>P.subtitles=v);
                    break;
                case 1:
                    Range(T("Чувствительность","Sensitivity"),P.sensitivity,1,10,v=>P.sensitivity=v);
                    Toggle(T("Инверсия вертикального обзора","Invert vertical look"),P.invert,v=>P.invert=v);
                    Toggle(T("Управление для левши","Left-handed controls"),P.left,v=>P.left=v);
                    Toggle(T("Крупные кнопки","Large buttons"),P.large,v=>P.large=v);
                    Range(T("Непрозрачность кнопок","Button opacity"),P.alpha,4,10,v=>P.alpha=v);
                    break;
                case 2:
                    var graphics=Row(list,"Graphics",180);
                    Label(graphics,T("Графика • ","Graphics • ")+GameGraphics.Selection,32,4,w-80,60,35,Paper,true);
                    float buttonWidth=(w-100)/4;
                    for(int i=0;i<4;i++)
                    {
                        int preset=i;
                        Button(graphics,GameGraphics.LabelFor(preset),()=>{
                            P.graphicsMode=preset;
                            P.Apply();
                            P.Save();
                            Render();
                        },24+i*(buttonWidth+12),73,buttonWidth,87,P.graphicsMode==preset);
                    }
                    Toggle(T("Показывать FPS","Show FPS"),P.showFps,v=>P.showFps=v);
                    Range(T("Яркость","Brightness"),P.brightness,1,10,v=>P.brightness=v);
                    Toggle(T("Вспышки","Flashes"),P.flashes,v=>P.flashes=v);
                    Toggle(T("Движение камеры","Camera motion"),P.motion,v=>P.motion=v);
                    Toggle(T("Экономичный режим • 30 кадров/с","Power saving • 30 FPS"),P.eco,v=>P.eco=v);
                    break;
                default:
                    var ru=Row(list,"Русский",106);
                    Button(ru,"Русский",()=>{P.english=false;P.Save();Render();},20,12,w-50,82,!P.english);
                    var en=Row(list,"English",106);
                    Button(en,"English",()=>{P.english=true;P.Save();Render();},20,12,w-50,82,P.english);
                    break;
            }
        }
        void ProfilePage()
        {
            var list=Scroll();float w=ContentWidth;
            var stats=Row(list,"Statistics",104);
            Label(stats,T("Уровень ","Level ")+P.Level+"   •   XP "+P.xp+T("   •   Партии ","   •   Runs ")+P.games+
                T("   •   Победы ","   •   Wins ")+P.wins,24,12,w-50,74,35);
            foreach(int i in new[]{1,2,3,4})
            {
                string Best(int j)=>P.best[i*4+j]>0?P.best[i*4+j].ToString("F1")+" s":"—";
                var r=Row(list,ModeName(i),154);
                Label(r,ModeName(i),22,12,245,114,36,Gold,true);
                Label(r,T("Лодка / водосброс","Boat / sluice")+"   "+Best(0)+" / "+Best(1)+
                    T("\nС помощью: ","\nAssisted: ")+Best(2)+" / "+Best(3),285,12,w-330,126,31,Muted);
            }
        }
    }
}
