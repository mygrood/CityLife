using ColossalFramework;
using ColossalFramework.UI;
using UnityEngine;

namespace CityLife.UI
{
    public sealed partial class CityPanel : UIPanel
    {
        private static CityPanel current;
        private UIButton toggle;
        private Overview overview;
        private Overview.Sample shown;
        private bool unavailable;
        private bool dragging, resizing;
        private Vector2 resizeOffset;
        private readonly UITextureSprite[] grip = new UITextureSprite[3];

        private Vector3 grabOffset;

        internal static void Open(Overview model)
        {
            var view = UIView.GetAView();
            current = (CityPanel)view.AddUIComponent(typeof(CityPanel));
            current.overview = model;
            current.InitPanel(view);
            current.CreateNotifications(view);
            Overview.Active = model;
            Singleton<SimulationManager>.instance.AddAction(delegate {
                if (Overview.Active == model) model.Capture(true);
            });
        }

        private void InitPanel(UIView view)
        {
            size = new Vector2(704, 580);
            relativePosition = new Vector3(66, 60);
            backgroundSprite = "WhiteRect";
            color = Style.Background;
            isInteractive = true;
            CreateOverview();
            for (int i = 0; i < grip.Length; i++) grip[i] = Block(this);
            LayoutWindow();


            toggle = view.AddUIComponent(typeof(UIButton)) as UIButton;
            toggle.size = new Vector2(42, 36);
            toggle.relativePosition = new Vector3(66, 15);
            toggle.normalBgSprite = "ButtonMenu";
            toggle.hoveredBgSprite = "ButtonMenuHovered";
            toggle.pressedBgSprite = "ButtonMenuPressed";
            toggle.tooltip = "CityLife";
            CreateCityIcon();
            toggle.eventClicked += (sender, args) => { isVisible = !isVisible; if (isVisible) BringToFront(); };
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
            if (args.source != this) return;
            if (!args.buttons.IsFlagSet(UIMouseButton.Left)) return;
            var local = CursorPosition(UIView.GetAView().GetScreenResolution()) - relativePosition;
            resizing = local.x >= width - 26 && local.y >= height - 26;
            if (!resizing && local.y > 42) return;
            resizeOffset = size - new Vector2(local.x, local.y);
            BringToFront();
            toggle.BringToFront();
            grabOffset = -local;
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
                    relativePosition = new Vector3(p.x, Mathf.Min(b.y + toggle.height + 6,
                        UIView.GetAView().GetScreenResolution().y - height), p.z);
                return;
            }
            var screen = UIView.GetAView().GetScreenResolution();
            if (resizing)
            {
                var cursor = CursorPosition(screen) - relativePosition;
                var next = new Vector2(
                    Mathf.Clamp(Mathf.Round(cursor.x + resizeOffset.x), 636, Mathf.Min(900, screen.x - relativePosition.x)),
                    Mathf.Clamp(Mathf.Round(cursor.y + resizeOffset.y), 300, Mathf.Min(900, screen.y - relativePosition.y)));
                if (next != size)
                {
                    size = next;
                    LayoutWindow();
                    shown = null;
                }
                return;
            }
            var pos = CursorPosition(screen) + grabOffset;
            pos.x = Mathf.Clamp(Mathf.Round(pos.x), 0, screen.x - width);
            pos.y = Mathf.Clamp(Mathf.Round(pos.y), 0, screen.y - height);
            relativePosition = pos;
        }

        public override void Update()
        {
            base.Update();
            if (toggle == null || !isVisible) return;
            MovePanel();
            var data = overview.Latest;
            if (unavailable != overview.Unavailable)
            {
                unavailable = overview.Unavailable;
                shown = null;
                if (unavailable)
                {
                    chart.isVisible = false;
                    foreach (var hint in metricHints) hint.isVisible = false;
                    foreach (var l in lines) l.isVisible = false;
                    foreach (var b in bars) b.isVisible = false;
                    line = 0;
                    Text("Нет данных", Rail + 18, 140, 300, Style.Warning);
                }
            }
            if (unavailable || data == null || shown == data) return;
            shown = data;
            DrawPage(data);
        }

        internal static void Close()
        {
            Overview.Active = null;
            if (current == null) return;
            current.CloseNotifications();
            current.ReleaseGraphics();
            if (current.cityIcon != null) Destroy(current.cityIcon);
            if (current.toggle != null) Destroy(current.toggle.gameObject);
            Destroy(current.gameObject);
            current = null;
        }
    }
}
