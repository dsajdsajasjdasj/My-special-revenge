using UnityEngine;

namespace SinRastro.UI
{
    public sealed class CampusHud : MonoBehaviour
    {
        [SerializeField] private SinRastro.Core.CampusInteractions _campus;
        [SerializeField] private TMPro.TMP_Text _objective;
        [SerializeField] private RectTransform _fill;
        [SerializeField] private TMPro.TMP_Text[] _kitSlots;
        private int _previousProgress = -1;
        private int _previousTotal = -1;
        private bool? _hadKit;

        private void LateUpdate()
        {
            if (_campus == null) return;
            int total = _campus.ThermalTotal;
            int progress = _campus.ThermalProgress;
            if (total != _previousTotal || progress != _previousProgress)
            {
                _previousTotal = total;
                _previousProgress = progress;
                if (_objective != null) _objective.text = total <= 0 ? "Sin objetivos activos" : progress >= total
                    ? $"Circuito completado   {progress}/{total}"
                    : $"Circuito térmico   {progress}/{total}\nSiguiente: activar unidad {progress + 1}";
                if (_fill != null) _fill.anchorMax = new Vector2(total > 0 ? Mathf.Clamp01((float)progress / total) : 0f, 1f);
            }
            bool kit = _campus.HasArcadeKit;
            if (_hadKit == kit) return;
            _hadKit = kit;
            if (_kitSlots == null) return;
            for (int i = 0; i < _kitSlots.Length; i++)
            {
                if (_kitSlots[i] == null) continue;
                int slot = i + 3;
                string label = i == 0 ? "Utilería" : "Aturdimiento";
                _kitSlots[i].text = kit ? $"{slot}   {label}" : $"{slot}   {label}\nSIN EQUIPO";
                _kitSlots[i].color = kit ? new Color32(244, 229, 216, 255) : new Color32(190, 177, 174, 255);
            }
        }
    }
}
