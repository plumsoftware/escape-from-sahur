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
        static readonly Rect PlayButton = new(400, 594, 480, 100);
        static readonly Rect PlanButton = new(400, 476, 480, 94);

        void Start()
        {
            if (!showMap) return;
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
            if (!plan && PlanButton.Contains(point)) plan = true;
            if (!PlayButton.Contains(point)) return;
            if (plan) { plan = false; return; }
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
            GUI.Label(new Rect(0, 20, 1280, 70), "ПОБЕГ ОТ САХУРА    /    M2", label);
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
                label.fontSize = 52;
                GUI.Label(new Rect(0, 240, 1280, 100), "Пансионат «Прилив»", label);
                label.fontSize = 28;
                GUI.Label(new Rect(0, 350, 1280, 80),
                    "Обычно   •   3 попытки   •   Звонарь начнёт охоту через 20 с\nВызовите лодку по радио", label);
                GUI.Box(PlanButton, "План дома", button);
            }
            GUI.Box(PlayButton, plan ? "Закрыть план" : caption, button);
            GUI.matrix = matrix;
        }
    }
}
