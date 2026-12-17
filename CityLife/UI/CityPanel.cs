using ColossalFramework;
using ColossalFramework.UI;
using UnityEngine;

namespace CityLife.UI
{
    public sealed class CityPanel : UIPanel
    {
        private static CityPanel current;
        private UIButton toggle;
        private UILabel title, population, cash, happiness;
        private volatile string[] snapshot;
        private volatile bool pending, closed;
        private float nextRefresh;
        private bool dragging;
        private Vector3 grabOffset;

        internal static void Open()
        {
            var view = UIView.GetAView();
            current = view.AddUIComponent(typeof(CityPanel)) as CityPanel;
            current.InitPanel(view);
        }

        private void InitPanel(UIView view)
        {
            size = new Vector2(310, 158);
            relativePosition = new Vector3(80, 142);
            backgroundSprite = "MenuPanel2";

            title = Label(16, "CityLife");
            title.textScale = 1.15f;
            title.textColor = new Color32(121, 235, 207, 255);
            population = Label(56, "Население   …");
            cash = Label(88, "Казна   …");
            happiness = Label(120, "Счастье   …");

            isInteractive = true;
            tooltip = "Зажми ЛКМ и перетащи панель";

            toggle = view.AddUIComponent(typeof(UIButton)) as UIButton;
            toggle.size = new Vector2(114, 36);
            toggle.relativePosition = new Vector3(66, 15);
            toggle.normalBgSprite = "ButtonMenu";
            toggle.hoveredBgSprite = "ButtonMenuHovered";
            toggle.pressedBgSprite = "ButtonMenuPressed";
            toggle.text = "CityLife";
            toggle.eventClicked += (sender, args) => { isVisible = !isVisible; };
        }

        private UILabel Label(int y, string text)
        {
            var label = AddUIComponent<UILabel>();
            label.isInteractive = false;
            label.text = text;
            label.relativePosition = new Vector3(18, y);
            return label;
        }

        private static Vector3 CursorPosition(Vector2 resolution)
        {
            // У мышки ноль снизу, у панели сверху.
            var mouse = Input.mousePosition;
            return new Vector3(mouse.x * resolution.x / Screen.width,
                (Screen.height - mouse.y) * resolution.y / Screen.height);
        }

        protected override void OnMouseDown(UIMouseEventParameter args)
        {
            base.OnMouseDown(args);
            if (!args.buttons.IsFlagSet(UIMouseButton.Left)) return;
            BringToFront();
            toggle.BringToFront();
            grabOffset = relativePosition - CursorPosition(UIView.GetAView().GetScreenResolution());
            dragging = true;
            args.Use();
        }

        private void MovePanel()
        {
            if (!dragging) return;
            if (!Input.GetMouseButton(0) || !isVisible)
            {
                dragging = false;
                var p = relativePosition;
                var b = toggle.relativePosition;
                if (p.x < b.x + toggle.width && p.x + width > b.x &&
                    p.y < b.y + toggle.height && p.y + height > b.y)
                    relativePosition = new Vector3(p.x, b.y + toggle.height + 6, p.z);
                return;
            }
            var screen = UIView.GetAView().GetScreenResolution();
            var pos = CursorPosition(screen) + grabOffset;
            pos.x = Mathf.Clamp(Mathf.Round(pos.x), 0, screen.x - width);
            pos.y = Mathf.Clamp(Mathf.Round(pos.y), 0, screen.y - height);
            relativePosition = pos;
        }

        public override void Update()
        {
            base.Update();
            if (!closed && toggle != null) MovePanel();
            if (closed || toggle == null || !isVisible) return;
            var data = snapshot;
            if (data != null)
            {
                snapshot = null;
                title.text = data[0];
                population.text = data[1];
                cash.text = data[2];
                happiness.text = data[3];
            }
            if (pending || Time.realtimeSinceStartup < nextRefresh) return;
            nextRefresh = Time.realtimeSinceStartup + 1f;
            pending = true;
            Singleton<SimulationManager>.instance.AddAction(ReadCity);
        }

        private void ReadCity()
        {
            try
            {
                if (closed) return;
                // Нулевой район — весь город. UI тут не трогаем.
                var city = Singleton<DistrictManager>.instance.m_districts.m_buffer[0];
                var money = Singleton<EconomyManager>.instance.LastCashAmount / 100m;
                snapshot = new[] {
                    "CityLife   ·   " + Singleton<SimulationManager>.instance.m_currentGameTime.ToString("dd.MM.yyyy"),
                    "Население   " + city.m_populationData.m_finalCount.ToString("N0"),
                    "Казна   " + money.ToString("N0") + " ₡",
                    "Счастье   " + city.m_finalHappiness + " %"
                };
            }
            finally { pending = false; }
        }

        internal static void Close()
        {
            if (current == null) return;
            current.closed = true;
            if (current.toggle != null) Destroy(current.toggle.gameObject);
            Destroy(current.gameObject);
            current = null;
        }
    }
}
