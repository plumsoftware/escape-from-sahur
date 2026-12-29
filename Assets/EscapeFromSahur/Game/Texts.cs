using static EscapeFromSahur.PlayerProfile;
namespace EscapeFromSahur
{
    internal static class Texts
    {
        internal static readonly string[] NoteIds={"U1","U6","G1","G3","B2","B4"};
        internal static string Note(string id)=>id switch {
            "U1"=>T("Стукни по трубе — он пойдёт на звук.","Hit the pipe to draw him to the noise."),
            "U6"=>T("Частоту с доски вводят в радиорубке G3.","Enter the board frequency in radio room G3."),
            "G1"=>T("Ночная смена оставляет банки на кухне.","The night shift leaves cans in the kitchen."),
            "G3"=>T("После сигнала жди лодку на веранде G6.","After the call, wait on the veranda in G6."),
            "B2"=>T("Синяя линия питает радиостанцию.","The blue circuit powers the radio."),
            _=>T("Четыре оборота насоса. Ключ оставь на решётке.","Turn the pump four times. Leave the wrench on the grate.")
        };
        internal static string ModeName(int i)=>T("Призрак|Легко|Обычно|Сложно|Кошмар","Ghost|Easy|Normal|Hard|Nightmare").Split('|')[i];
        internal static string Product(int i)=>T(
            "Батарейка|Будильник|План этажей|Подсказка|Страховка +1|Бег +5%|Шум шага −5%|Расход света −10%|Монтаж −5%|Восстановление +5%|Латунь|Сигнальный",
            "Battery|Alarm clock|Floor plan|Room hint|Extra life|Sprint +5%|Footsteps −5%|Light drain −10%|Install time −5%|Recovery +5%|Brass|Signal").Split('|')[i];
        internal static string SupplyName(int i)=>i switch
        {
            Alarm=>T("Будильник-приманка","Alarm decoy"),
            ExtraNight=>T("Дополнительная ночь","Extra night"),
            _=>T("Электрошокер","Stun gun")
        };
        internal static string SupplyInfo(int i)=>i switch
        {
            Alarm=>T("Зазвонит через 10 секунд и приманит Сахура.","Rings after 10 seconds to lure Sahur."),
            ExtraNight=>T("Даёт шестую попытку побега.","Gives you a sixth night to escape."),
            _=>T("Один выстрел оглушает Сахура на 8 секунд.","One shot stuns Sahur for 8 seconds.")
        };
        internal static string TaskName(int i)=>T("Комнаты|Разные предметы|Уйти от погони|Включить щит|Осушить канал|Побег",
            "Rooms|Distinct items|Escape a chase|Restore power|Drain the channel|Escape").Split('|')[i];
        internal static string Achievement(TableRow row)
        {
            if(row.fields[4]=="1" && !P.awards.Contains(row.key)) return "???";
            if(!P.english) return row.fields[1]+" • "+row.fields[2];
            return int.Parse(row.key.Substring(3)) switch {
                1=>"First contact • Start a chase",2=>"Freedom • Escape",3=>"Second chance • Win on your last life after capture",
                4=>"Invisible • Win undetected",5=>"Fearless • Win on Hard",6=>"Last bell • Win on Nightmare",
                7=>"Five minutes • Clean win under 300 seconds",8=>"Both shores • Discover both exits",
                9=>"Quiet hour • Win without sprinting",10=>"In the dark • Win without the flashlight",
                11=>"Just looking • Hide for 180 seconds",12=>"Electrician • Restore power",13=>"Diver • Drain the channel",
                14=>"Strange sound • Distract the hunter with an alarm",15=>"Archivist • Collect all six notes",
                16=>"Déjà vu • Finish ten rounds",17=>"Silence • Stay unheard during enhanced hearing",
                18=>"Shards • Survive a glass dash",19=>"Caught • Stun the pursuing hunter with the net",
                20=>"Tour • Visit 18 rooms",21=>"Signal • Call the boat",_=>"False alarm • Lure the hunter to G4 with a can"
            };
        }
    }
}
