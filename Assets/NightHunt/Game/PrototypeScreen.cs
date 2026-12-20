using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace NightHunt
{
    public sealed class PrototypeScreen : MonoBehaviour
    {
        public ManorData data;
        public UnityEngine.AI.NavMeshData navigation;
        public string nextScene;
        public string caption;
        public bool showMap;
        int floor = 1;
        bool loading;
        bool plan;
        bool confirm;
        internal static string modeId="normal";
        internal static RunSnapshot resume;
        RunSnapshot saved;
        static readonly Rect ContinueButton=new(695,476,425,94);
        static Rect Choice(int i)=>new(40+i*242,182,232,86);
        static readonly string[] Titles={"Призрак","Легко","Обычно","Сложно","Кошмар"};
        static readonly Rect PlayButton = new(400, 594, 480, 100);
        static readonly Rect PlanButton = new(160, 476, 425, 94);

        void Start()
        {
            if (!showMap) { saved=RunStore.Read(); return; }
            enabled = false;
            gameObject.AddComponent<ManorRun>().Begin(data);
        }

        void Update()
        {
            if (loading || DisplayPolicy.Portrait) return;
            var touch = Touchscreen.current?.primaryTouch;
            var mouse = Mouse.current;
            Vector2 point;
            if (touch != null && touch.press.wasPressedThisFrame) point = touch.position.ReadValue();
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame) point = mouse.position.ReadValue();
            else return;
            Rect area = Screen.safeArea;
            float scale = Mathf.Min(area.width / 1280f, area.height / 720f);
            point = new Vector2(640,360) + Vector2.Scale(point-area.center,new Vector2(1,-1))/scale;
            if (plan && new Rect(250,105,780,78).Contains(point)) floor = (int)((point.x-250)/260);
            if (!plan)
            {
                for(int i=0;i<data.catalog.modes.Length;i++)
                    if(Choice(i).Contains(point)) { modeId=data.catalog.modes[i].id; confirm=false; return; }
                if(PlanButton.Contains(point)) { plan=true; confirm=false; return; }
                if(saved!=null && ContinueButton.Contains(point))
                {
                    resume=saved;
                    modeId=saved.mode;
                    loading=true;
                    SceneManager.LoadSceneAsync(nextScene);
                    return;
                }
            }
            if (!PlayButton.Contains(point)) return;
            if (plan) { plan = false; return; }
            if(saved!=null && !confirm) { confirm=true; return; }
            resume=null;
            loading = true;
            SceneManager.LoadSceneAsync(nextScene);
        }

        void OnGUI()
        {
            if (DisplayPolicy.Portrait || loading) return;
            Rect area = Screen.safeArea;
            float scale = Mathf.Min(area.width / 1280f, area.height / 720f);
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(area.center.x - 640 * scale,
                Screen.height - area.center.y - 360 * scale, 0), Quaternion.identity, Vector3.one * scale);
            var label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 30 };
            var button = new GUIStyle(GUI.skin.button) { fontSize = 28 };
            GUI.Label(new Rect(0, 20, 1280, 70), "ПОБЕГ ОТ САХУРА    /    M3", label);
            if (plan)
            {
                var floors = new[] { "Подвал", "Первый этаж", "Второй этаж" };
                for (int i=0;i<3;i++) GUI.Box(new Rect(250+i*260,105,260,78),
                    (i==floor ? "• " : "") + floors[i], button);
                foreach (var room in data.catalog.rooms)
                {
                    if (room.id[0] != "BGU"[floor]) continue;
                    float x = 640 + (room.center[0] - 12) * 42;
                    float y = 380 - (room.center[2] - 6) * 30;
                    Rect cell = new Rect(x - 164, y - 86, 328, 172);
                    GUI.Box(cell, GUIContent.none);
                    GUI.Label(cell, room.id + "\n" + room.name, label);
                }
            }
            else
            {
                GUI.Label(new Rect(0,90,1280,70),"Пансионат «Прилив»   /   Лодка или водосброс",label);
                label.fontSize=25;
                for(int i=0;i<data.catalog.modes.Length;i++)
                {
                    var m=data.catalog.modes[i];
                    bool active=m.id==modeId;
                    GUI.backgroundColor=active?Color.cyan:Color.gray;
                    GUI.Box(Choice(i),(active?"• ":"")+Titles[i],button);
                    GUI.backgroundColor=Color.white;
                    if(!active) continue;
                    string info=m.id=="ghost"?"Без охотников и расхода света":
                        $"Попытки: {m.lives}   •   Слух ×{m.hearing}   •   Звонарь через {m.grace} с после начала и выхода из U1";
                    if(m.glass) info+=m.id=="hard"?"\nСтекольщик после установки детали или через 120 с":"\nСтекольщик через 8 с";
                    GUI.Label(new Rect(0,277,1280,95),info,label);
                }
                GUI.Label(new Rect(0,380,1280,80),confirm?"Начать заново и заменить сохранение?":RunStore.message,label);
                GUI.Box(PlanButton, "План дома", button);
                if(saved!=null) GUI.Box(ContinueButton,$"Продолжить • {saved.elapsed:F0} с",button);
            }
            GUI.Box(PlayButton, plan ? "Закрыть план" : confirm?"Да, начать заново":"Новая игра", button);
            GUI.matrix = matrix;
        }
    }
}
