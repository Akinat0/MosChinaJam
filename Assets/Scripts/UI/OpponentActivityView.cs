using TMPro;
using TradeSim.Network;
using UnityEngine;

namespace TradeSim.UI
{
    public class OpponentActivityView : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] Canvas canvas;
        [SerializeField] RectTransform inventoryZone;
        [SerializeField] RectTransform craftZone;
        [SerializeField] RectTransform tradeZone;
        [SerializeField] RectTransform[] chatZones;
        [SerializeField] GameObject[] blockingPanels;
        [Header("Role names")]
        [SerializeField] string hostRoleName = "Русский";
        [SerializeField] string clientRoleName = "Китаец";
        [Header("Status templates")]
        [SerializeField] string idleText = "{0} думает";
        [SerializeField] string inventoryText = "{0} смотрит в инвентарь";
        [SerializeField] string craftText = "{0} думает, что создать";
        [SerializeField] string tradeText = "{0} думает, что обменять";
        [SerializeField] string emojiText = "{0} выбирает эмодзи";

        readonly ChangedValueThrottle<PlayerActivityZone> _send = new();
        readonly ChangedValueThrottle<string> _display = new();
        PlayerNetworkState _local;
        PlayerNetworkState _partner;
        string _desiredText;

        void Update()
        {
            var session = GameSession.Instance;
            if (session == null || !session.IsSpawned || session.IsHotseat)
            {
                Clear();
                return;
            }
            var local = session.GetLocalPlayer();
            if (_local != local) { _local = local; _send.Reset(); }
            if (_local != null && _local.IsOwner && _local.IsSpawned)
            {
                var zone = Application.isFocused ? DetectZone(Input.mousePosition) : PlayerActivityZone.None;
                if (_send.TryTake(zone, Time.unscaledTimeAsDouble)) _local.RequestActivityServerRpc(zone);
            }
            var partner = session.GetPartner();
            if (_partner != partner)
            {
                Unsubscribe();
                _partner = partner;
                _display.Reset();
                if (_partner != null)
                {
                    _partner.ActivityZone.OnValueChanged += OnActivityChanged;
                    _partner.SeatIndex.OnValueChanged += OnSeatChanged;
                    RefreshDesiredText();
                }
                else _desiredText = string.Empty;
            }
            if (label == null) return;
            label.enabled = _partner != null;
            if (_display.TryTake(_desiredText ?? string.Empty, Time.unscaledTimeAsDouble)) label.text = _desiredText ?? string.Empty;
        }

        public PlayerActivityZone DetectZone(Vector2 screenPoint)
        {
            if (blockingPanels != null)
                foreach (var panel in blockingPanels)
                    if (panel != null && panel.activeInHierarchy) return PlayerActivityZone.None;
            if (Contains(inventoryZone, screenPoint)) return PlayerActivityZone.Inventory;
            if (Contains(craftZone, screenPoint)) return PlayerActivityZone.Craft;
            if (Contains(tradeZone, screenPoint)) return PlayerActivityZone.Trade;
            if (chatZones != null)
                foreach (var zone in chatZones)
                    if (Contains(zone, screenPoint)) return PlayerActivityZone.EmojiChat;
            return PlayerActivityZone.None;
        }
        bool Contains(RectTransform rect, Vector2 screenPoint) => rect != null && rect.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint,
                canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null);

        public string FormatStatus(byte seat, PlayerActivityZone zone)
        {
            string template = zone switch
            {
                PlayerActivityZone.Inventory => inventoryText,
                PlayerActivityZone.Craft => craftText,
                PlayerActivityZone.Trade => tradeText,
                PlayerActivityZone.EmojiChat => emojiText,
                _ => idleText
            };
            return string.Format(template, seat == 0 ? hostRoleName : clientRoleName);
        }
        void RefreshDesiredText() => _desiredText = _partner != null ? FormatStatus(_partner.SeatIndex.Value, _partner.ActivityZone.Value) : string.Empty;
        void OnActivityChanged(PlayerActivityZone previous, PlayerActivityZone next) => RefreshDesiredText();
        void OnSeatChanged(byte previous, byte next) => RefreshDesiredText();
        void Unsubscribe()
        {
            if (_partner == null) return;
            _partner.ActivityZone.OnValueChanged -= OnActivityChanged;
            _partner.SeatIndex.OnValueChanged -= OnSeatChanged;
        }
        void Clear()
        {
            Unsubscribe(); _partner = null; _local = null; _desiredText = string.Empty;
            _send.Reset(); _display.Reset();
            if (label != null) { label.text = string.Empty; label.enabled = false; }
        }
        void OnDisable() => Clear();
    }
}
