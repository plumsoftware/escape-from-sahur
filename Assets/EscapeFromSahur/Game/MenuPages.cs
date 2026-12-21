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
                Button(viewport,titles[i],()=>change(n),i*(width+12),0,width,66,tab==i);
            }
        }
        void SetupPage()
        {
            float w=ContentWidth,h=viewport.rect.height;
            float width=(w-64)/5,height=h-214;
            var art=Resources.Load<Texture2D>("MenuArt/Nights");
            for(int i=0;i<5;i++)
            {
                int n=i;
                bool selected=i==Selected;
                var card=At(viewport,ModeName(i),i*(width+16),0,width,height);
                Paint(card,selected?Gold:Ink);
                var frame=Node(card,"Illustration");Stretch(frame,4,4,4,4);
                var poster=frame.gameObject.AddComponent<RawImage>();
                poster.texture=art;
                float crop=Mathf.Min(.99f,(height-8)/(width-8)*art.width/(art.height*5f));
                poster.uvRect=new Rect(i*.2f+.002f,(1-crop)*.63f,.196f,crop);
                var select=card.gameObject.AddComponent<Button>();
                select.targetGraphic=poster;
                var colors=select.colors;
                colors.normalColor=selected?Color.white:new Color(.65f,.68f,.71f);
                select.colors=colors;
                select.onClick.AddListener(()=>{
                    SoundStage.Play("UI.press");modeId=Modes[n];if(Restricted)supplies=0;Render();
                });
                card.gameObject.AddComponent<MenuButtonMotion>();
                var caption=At(card,"Mode",4,height-66,width-8,62);
                Paint(caption,selected?new Color(.39f,.075f,.066f,.97f):new Color(.02f,.03f,.04f,.88f));
                Text(caption,ModeName(i).ToUpperInvariant(),28,Paper,true,TextAnchor.MiddleCenter);
            }
            var mode=Array.Find(data.catalog.modes,m=>m.id==modeId);
            string description=modeId=="ghost"?T("Без охотников. Исследуйте дом в своём темпе.","No hunters. Explore the manor at your own pace."):
                T("Попытки: ","Lives: ")+mode.lives+T("    Слух ×","    Hearing ×")+mode.hearing+
                T("    До охоты: ","    Hunt delay: ")+mode.grace+T(" с"," s")+"\n"+
                (mode.glass?T("Стекольщик реагирует на фонарь.","Glass reacts to your flashlight."):
                T("Звонарь идёт на шум. Используйте укрытия.","Bell follows noise. Use hiding places."));
            Label(viewport,description,4,height+8,w-12,94,23,Paper);
            Button(viewport,T("План пансионата","Manor map"),()=>Go(Page.Plan),0,h-88,w*.35f,86,false,9);
            Button(viewport,T("ДАЛЕЕ","NEXT"),()=>Go(Page.Loadout),w*.61f,h-88,w*.39f,86,true,4);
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
            Button(viewport,noUpgrades?T("Без улучшений","No upgrades"):T("Улучшения включены","Upgrades enabled"),
                ()=>{noUpgrades=!noUpgrades;Render();},0,bottom-86,w*.43f,80,noUpgrades);
            Button(viewport,T("НАЧАТЬ НОЧЬ","START THE NIGHT"),()=>Launch(false),w*.47f,bottom-90,w*.53f,90,true,4);
        }

        void StorePage()
        {
            Tabs(new[]{T("Припасы","Supplies"),T("Улучшения","Upgrades"),T("Фонари","Flashlights")},i=>{tab=i;listPage=0;Render();});
            float w=ContentWidth,h=viewport.rect.height;
            int start=tab*5,count=tab==2?2:5;
            int i=start+listPage,price=P.Price(i);
            bool max=i>=5 && i<10 && price==0;
            bool equipped=i>=10 && P.skin==i-9;
            float size=Mathf.Min(h-218,w*.31f);
            Icon(viewport,i,(w*.38f-size)/2,90,size,true);
            float left=w*.39f;
            Label(viewport,Product(i),left,84,w-left,85,51,Color.white,true);
            string description=i<5?T("На одну игру. В запасе: ","Single use. In stock: ")+P.stock[i]:
                i<10?T("Постоянное улучшение. Уровень ","Permanent upgrade. Level ")+P.levels[i-5]+"/3":
                T("Меняет только внешний вид фонаря.","Changes the appearance of the flashlight.");
            Label(viewport,description,left,170,w-left,110,34,Paper);
            string buy=max?T("Максимальный уровень","Maximum level"):equipped?T("Выбрано","Equipped"):
                price==0?T("Выбрать","Equip"):T("Купить за ","Buy for ")+price+T(" осколков"," shards");
            Button(viewport,buy,()=>Purchase(i),left,295,w-left-14,108,true,-1,!max && !equipped);
            Button(viewport,T("‹  Предыдущий","‹  Previous"),()=>{listPage--;Render();},0,h-101,w*.34f,98,false,-1,listPage>0);
            Text(At(viewport,"Item number",w*.34f,h-101,w*.32f,98),(listPage+1)+" / "+count,41,Paper,true,TextAnchor.MiddleCenter);
            Button(viewport,T("Следующий  ›","Next  ›"),()=>{listPage++;Render();},w*.66f,h-101,w*.34f,98,false,-1,listPage+1<count);
        }
        void Purchase(int n)
        {
            if(P.Price(n)>P.shards)
            {
                Modal(T("НЕ ХВАТАЕТ ОСКОЛКОВ","NOT ENOUGH SHARDS"),
                    T("Исследуйте комнаты и завершайте партии, чтобы пополнить запас.","Explore rooms and finish runs to earn more shards."),
                    T("Понятно","Understood"),()=>{},7);
                return;
            }
            Modal(Product(n),T("Стоимость: ","Price: ")+P.Price(n)+T(" осколков. Подтвердить покупку?"," shards. Confirm purchase?"),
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
                var r=Row(list,"Note "+id,124);
                Icon(r,known?9:14,18,18,86);
                Label(r,known?T("ЗАПИСКА ","NOTE ")+id:T("НЕИЗВЕСТНАЯ ЗАПИСЬ","UNDISCOVERED NOTE"),124,16,w-430,40,26,known?Paper:Muted,true);
                Label(r,known?Note(id):T("Найдите запись в пансионате.","Find this note in the sanatorium."),124,57,w-430,55,21,Muted);
                Button(r,T("Открыть","Read"),()=>Modal(T("ЗАПИСКА ","NOTE ")+key,Note(key),T("Закрыть","Close"),()=>{},9),
                    w-212,27,186,70,false,-1,known);
            }
        }
        void BadgesPage()
        {
            var list=Scroll();float w=ContentWidth;
            foreach(var badge in data.catalog.achievements)
            {
                bool got=P.awards.Contains(badge.key);
                var r=Row(list,badge.key,125);
                Icon(r,got?10:14,20,18,86);
                string line=Achievement(badge);
                int split=line.IndexOf('•');
                Label(r,split>0?line.Substring(0,split):line,127,12,w-320,40,26,got?Gold:Paper,true);
                Label(r,split>0?line.Substring(split+1):T("Скрытое достижение","Hidden achievement"),127,55,w-320,56,21,Muted);
                Label(r,(got?"✓  ":"+")+badge.fields[3],w-175,30,145,60,28,Gold,true);
            }
        }
        void DailyPage()
        {
            var list=Scroll();float w=ContentWidth;
            var note=Row(list,"UTC",72);
            Label(note,T("Новый набор заданий каждый день • UTC","A fresh set of missions every day • UTC"),24,8,w-50,56,23,Muted);
            for(int i=0;i<3;i++)
            {
                int task=P.tasks[i],goal=Goals[task];bool done=P.progress[i]>=goal;
                var r=Row(list,"Mission "+i,152);Icon(r,11,18,28,82);
                Label(r,TaskName(task),124,12,w-350,44,28,Paper,true);
                Label(r,done?T("Выполнено","Completed"):P.progress[i]+" / "+goal,124,62,220,35,21,Muted);
                Paint(At(r,"Progress track",124,117,w-340,5),new Color(1,1,1,.08f));
                Paint(At(r,"Progress",124,117,(w-340)*Mathf.Clamp01((float)P.progress[i]/goal),5),Gold);
                Label(r,"+"+(i+1)*50,w-168,44,140,62,34,Gold,true);
            }
            var bonus=Row(list,"All missions bonus",87);
            Icon(bonus,12,22,10,64);Label(bonus,T("Все три задания: ещё +100 осколков","Complete all three: +100 extra shards"),110,8,w-145,66,24,Gold);
        }
        void SettingsPage()
        {
            Tabs(new[]{T("Звук","Audio"),T("Управление","Controls"),T("Изображение","Display"),T("Язык","Language")},i=>{tab=i;listPage=0;Render();});
            var list=Scroll(84);float w=ContentWidth;
            void Toggle(string name,bool value,Action<bool> apply)
            {
                var row=Row(list,name,88);Label(row,name,22,10,w-280,64,24);
                Button(row,value?T("Включено","On"):T("Выключено","Off"),()=>{apply(!value);P.Apply();P.Save();Render();},
                    w-230,9,204,69,value);
            }
            void Range(string name,int value,int min,int max,Action<int> apply)
            {
                var row=Row(list,name,112);Label(row,name,22,6,w-190,40,24);
                var count=Text(At(row,"Value",w-134,7,100,35),value.ToString(),23,Gold,true,TextAnchor.MiddleRight);
                var track=At(row,"Slider",28,59,w-100,32);
                Paint(track,new Color(0,0,0,.001f),null,true);
                var slider=track.gameObject.AddComponent<Slider>();slider.minValue=min;slider.maxValue=max;slider.wholeNumbers=true;
                var rail=Node(track,"Track");Stretch(rail,0,13,0,13);Paint(rail,new Color(.25f,.31f,.32f));
                var fillArea=Node(track,"Fill Area");Stretch(fillArea,0,13,0,13);
                var fill=Node(fillArea,"Fill");Stretch(fill);Paint(fill,Gold);slider.fillRect=fill;
                var handle=Node(track,"Handle");handle.sizeDelta=new Vector2(46,32);Paint(handle,Color.white,Art(7));
                slider.handleRect=handle;slider.targetGraphic=handle.GetComponent<Image>();
                slider.SetValueWithoutNotify(value);
                slider.onValueChanged.AddListener(v=>{count.text=((int)v).ToString();apply((int)v);P.Apply();});
                track.gameObject.AddComponent<MenuSettingSave>();
            }
            switch(tab)
            {
                case 0:
                    Range(T("Общая громкость","Master volume"),P.volume,0,10,v=>P.volume=v);
                    Range(T("Музыка","Music"),P.music,0,10,v=>P.music=v);
                    Range(T("Эффекты","Effects"),P.effects,0,10,v=>P.effects=v);
                    Range(T("Угрозы","Threats"),P.threat,0,10,v=>P.threat=v);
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
            var name=Row(list,"Identity",150);Icon(name,13,16,12,122);
            Label(name,T("ИМЯ ИГРОКА","PLAYER NAME"),158,5,w-400,38,19,Gold);
            var field=At(name,"Name input",158,51,w-430,66);Paint(field,new Color(.035f,.055f,.065f),null,true);
            var input=field.gameObject.AddComponent<InputField>();
            var text=Text(field,P.nickname,27);Stretch(text.rectTransform,16,8,16,8);
            input.textComponent=text;input.characterLimit=16;input.lineType=InputField.LineType.SingleLine;
            input.SetTextWithoutNotify(P.nickname);
            input.onEndEdit.AddListener(value=>{if(!string.IsNullOrWhiteSpace(value)){P.nickname=value.Trim();P.Save();}});
            Button(name,T("Значок ","Badge ")+(P.icon+1),()=>{P.icon=(P.icon+1)%6;P.Save();Render();},w-235,44,209,71);
            var stats=Row(list,"Statistics",104);
            Label(stats,T("Уровень ","Level ")+P.Level+"   •   XP "+P.xp+T("   •   Партии ","   •   Runs ")+P.games+
                T("   •   Победы ","   •   Wins ")+P.wins,24,12,w-50,74,26);
            foreach(int i in new[]{1,2,3,4})
            {
                string Best(int j)=>P.best[i*4+j]>0?P.best[i*4+j].ToString("F1")+" s":"—";
                var r=Row(list,ModeName(i),120);
                Label(r,ModeName(i),22,12,240,40,28,Gold,true);
                Label(r,T("Лодка / водосброс","Boat / sluice")+"   "+Best(0)+" / "+Best(1)+
                    T("\nС помощью: ","\nAssisted: ")+Best(2)+" / "+Best(3),285,12,w-330,92,23,Muted);
            }
        }
        void PlanPage()
        {
            Tabs(T("Подвал|Первый этаж|Второй этаж","Basement|Ground floor|Upper floor").Split('|'),i=>{tab=floor=i;Render();});
            float cw=(ContentWidth-24)/3;
            Label(viewport,T("Схема связей • лестницы U2 ↔ G2 и G5 ↔ B5","Room layout • stairs U2 ↔ G2 and G5 ↔ B5"),6,78,ContentWidth-12,44,21,Muted);
            foreach(var room in data.catalog.rooms)
            {
                if(room.id[0]!="BGU"[floor])continue;
                int col=Mathf.RoundToInt((room.center[0]-4)/8),row=room.center[2]>6?0:1;
                float y=135+row*150;
                var cell=At(viewport,"Room "+room.id,col*(cw+12),y,cw,134);
                Paint(cell,new Color(.13f,.19f,.205f));
                Label(cell,room.id,18,10,cw-36,38,27,Gold,true);
                Label(cell,LocalText.Render(room.name),18,55,cw-36,56,24);
            }
        }
    }

}
