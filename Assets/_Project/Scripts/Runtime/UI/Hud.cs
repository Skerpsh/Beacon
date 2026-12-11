using Beacon.Interaction;
using Beacon.World;
using UnityEngine;
using UnityEngine.UI;

namespace Beacon.UI
{
    /// <summary>Crosshair, interaction prompt with hold progress, and short status messages.</summary>
    public sealed class Hud : MonoBehaviour
    {
        const int ProgressCells = 12;

        [SerializeField] PlayerInteractor interactor;
        [SerializeField] Text prompt;
        [SerializeField] Text message;
        [SerializeField] float messageSeconds = 4f;

        float messageTimer;

        void OnEnable() => Tower.AnyStateChanged += OnTowerChanged;
        void OnDisable() => Tower.AnyStateChanged -= OnTowerChanged;

        void Start() => message.text = string.Empty;

        void Update()
        {
            var focus = interactor.Focus;
            if (focus == null) prompt.text = string.Empty;
            else if (interactor.HoldProgress <= 0f) prompt.text = $"[E] {focus.Prompt}";
            else
            {
                int filled = Mathf.RoundToInt(interactor.HoldProgress * ProgressCells);
                prompt.text = $"{focus.Prompt}\n[{new string('#', filled)}{new string('.', ProgressCells - filled)}]";
            }

            if (messageTimer <= 0f) return;
            messageTimer -= Time.deltaTime;
            var color = message.color;
            color.a = Mathf.Clamp01(messageTimer);
            message.color = color;
        }

        void OnTowerChanged(Tower tower)
        {
            if (tower.State != TowerState.Operational) return;
            message.text = $"BEACON {tower.Id} RESTORED";
            messageTimer = messageSeconds;
        }
    }
}
