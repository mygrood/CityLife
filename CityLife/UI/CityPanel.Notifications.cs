using System.Collections.Generic;
using CityLife.Core;
using ColossalFramework.UI;
using UnityEngine;

namespace CityLife.UI
{
    public sealed partial class CityPanel
    {
        private readonly Queue<CityEvent> notices = new Queue<CityEvent>();
        private UIButton card;
        private UILabel heading, message;
        private UITextureSprite unread;
        private CityEvent activeNotice;
        private float expires;

        private void CreateNotifications(UIView view)
        {
            unread = Block(toggle);
            Paint(unread, 34, 2, 6, 6, Style.Accent);
            unread.isVisible = false;
            card = view.AddUIComponent(typeof(UIButton)) as UIButton;
            card.size = new Vector2(382, 78);
            card.normalBgSprite = "WhiteRect";
            card.color = Style.Background;
            card.isVisible = false;
            heading = CardLabel(12, 0.79f);
            message = CardLabel(40, 0.91f);
            card.eventClicked += (sender, args) => {
                args.Use();
                if (activeNotice == null) return;
                tab = activeNotice.Network >= 0 ? 2 : 3;
                kind = 0;
                month = -1;
                RefreshPage();
                isVisible = true;
                BringToFront();
                toggle.BringToFront();
                unread.isVisible = false;
                HideNotice();
            };
            var dismiss = card.AddUIComponent<UIButton>();
            dismiss.relativePosition = new Vector3(348, 2);
            dismiss.size = new Vector2(30, 30);
            dismiss.text = "×";
            dismiss.eventClicked += (sender, args) => { args.Use(); HideNotice(); };
            overview.Events.Received += EnqueueNotice;
        }

        private UILabel CardLabel(int y, float scale)
        {
            var label = card.AddUIComponent<UILabel>();
            label.autoSize = false;
            label.isInteractive = false;
            label.size = new Vector2(344, 26);
            label.relativePosition = new Vector3(16, y);
            label.textScale = scale;
            label.textColor = Style.Text;
            return label;
        }

        private void EnqueueNotice(CityEvent item)
        {
            // Сырой сигнал вехи доступен подписчикам. Деревушку показывает хроника.
            if (item.Type == CityEventType.MilestoneUnlocked || item.Type == CityEventType.MonthlySummary) return;
            if (notices.Count >= 8) notices.Dequeue();
            notices.Enqueue(item);
            unread.isVisible = true;
        }

        private void HideNotice()
        {
            activeNotice = null;
            card.isVisible = false;
        }

        // Вызывается из OnUpdate даже при закрытом окне.
        internal static void UpdateNotifications()
        {
            var panel = current;
            if (panel == null || panel.card == null || Overview.Active != panel.overview) return;
            panel.ShowNextNotice();
        }

        private void ShowNextNotice()
        {
            if (isVisible && tab == 3 && month < 0 && kind == 0 && scroll == 0)
                unread.isVisible = false;
            if (activeNotice != null && Time.realtimeSinceStartup >= expires) HideNotice();
            if (activeNotice != null || notices.Count == 0) return;
            activeNotice = notices.Dequeue();
            bool network = activeNotice.Network >= 0;
            heading.textColor = (network && activeNotice.Type != CityEventType.Restored) ||
                activeNotice.Type == CityEventType.LowHappiness ? Style.Warning : Style.Accent;
            heading.text = (network ? "ИНФРАСТРУКТУРА" : "ИСТОРИЯ ГОРОДА") +
                "   ·   " + activeNotice.Date.ToString("dd.MM.yyyy");
            message.text = activeNotice.Text.Split('\n')[0];
            card.tooltip = network ? "Открыть инфраструктуру" : "Открыть историю";
            card.relativePosition = new Vector3(UIView.GetAView().GetScreenResolution().x - card.width - 24, 88);
            expires = Time.realtimeSinceStartup + 6f;
            card.isVisible = true;
            card.BringToFront();
        }

        private void CloseNotifications()
        {
            overview.Events.Received -= EnqueueNotice;
            if (card != null) Destroy(card.gameObject);
        }
    }
}
