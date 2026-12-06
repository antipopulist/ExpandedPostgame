using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Reman.ExpandedPostgame
{
    // Attach to the native reputation slider once the settlement adapter has loaded its state.
    // No model changes, replacement sliders, or pre-victory markers are required.
    public sealed class PostgameHud : MonoBehaviour
    {
        private PostgameState state;
        private RectTransform layer;
        private RectTransform goldFill;
        private RectTransform markerLayer;
        private RectTransform fillArea;

        private readonly Vector3[] corners = new Vector3[4];
        private int renderedTarget;
        private readonly List<RewardMarker> markers = new List<RewardMarker>();

        public void Bind(Slider original, PostgameState current)
        {
            if (original == null || original.fillRect == null) throw new ArgumentException("Native reputation slider is required.");
            Clear();
            state = current;
            fillArea = (RectTransform)original.fillRect.parent;
            var canvas = original.GetComponentInParent<Canvas>().rootCanvas;
            markerLayer = NewRect("Postgame reward ticks", canvas.transform);
            markerLayer.pivot = Vector2.zero;
            markerLayer.anchorMin = markerLayer.anchorMax = ((RectTransform)canvas.transform).pivot;
            // The fill's parent is the native bar's full-width fill area.
            layer = NewRect("Expanded Postgame", original.fillRect.parent);
            layer.anchorMin = Vector2.zero; layer.anchorMax = Vector2.one;
            layer.offsetMin = Vector2.zero; layer.offsetMax = Vector2.zero;
            layer.gameObject.SetActive(false);
            goldFill = NewRect("Postgame reputation", layer);
            // Use the interior fill area, excluding the native sprite rectangle padding.
            goldFill.anchorMin = new Vector2(1, 0);
            goldFill.anchorMax = new Vector2(1, 1);
            goldFill.offsetMin = Vector2.zero;
            goldFill.offsetMax = Vector2.zero;
            var gold = goldFill.gameObject.AddComponent<Image>();
            gold.color = new Color(1f, .77f, .2f, 1f);
            gold.raycastTarget = false;
            Refresh();
        }

        private void LateUpdate() => Refresh();

        private void Refresh()
        {
            if (layer == null) return;
            bool visible = state != null && state.Started && !state.Departed && state.ReputationTarget > 0;
            if (layer.gameObject.activeSelf != visible) layer.gameObject.SetActive(visible);
            markerLayer.gameObject.SetActive(visible && fillArea.gameObject.activeInHierarchy);
            if (!visible) return;
            fillArea.GetWorldCorners(corners);
            var parent = (RectTransform)markerLayer.parent;
            Vector3 low = parent.InverseTransformPoint(corners[0]);
            Vector3 high = parent.InverseTransformPoint(corners[2]);
            markerLayer.localPosition = low;
            markerLayer.sizeDelta = new Vector2(high.x-low.x, high.y-low.y);
            markerLayer.SetAsLastSibling();
            if (renderedTarget != state.ReputationTarget) BuildMarkers();
            goldFill.anchorMin = new Vector2(1f - (float)Rules.Completion(state.Reputation, state.ReputationTarget), goldFill.anchorMin.y);
            foreach (var marker in markers) marker.Refresh(state);
        }

        private void BuildMarkers()
        {
            foreach (var marker in markers) if (marker != null) Destroy(marker.gameObject);
            markers.Clear();
            renderedTarget = state.ReputationTarget;
            foreach (var group in Rules.VisibleMilestones(state).GroupBy(m => new { m.Reputation, Blueprint = m.Reward == RewardKind.BlueprintChoice || m.Reward == RewardKind.WildcardBlueprint }))
            {
                var choices = group.ToArray();
                var rect = NewRect("Reward at " + group.Key.Reputation, markerLayer);
                float position = 1f - (float)group.Key.Reputation / renderedTarget;
                rect.anchorMin = rect.anchorMax = new Vector2(position, group.Key.Blueprint ? 0f : 1f);
                rect.sizeDelta = new Vector2(12, 12);
                rect.anchoredPosition = new Vector2(0, group.Key.Blueprint ? -5 : 5);
                var image = rect.gameObject.AddComponent<RewardDiamond>();
                ColorUtility.TryParseHtmlString(Rules.RewardColor(choices[0].Reward), out var color);
                image.color = color;
                
                image.raycastTarget = true;
                var marker = rect.gameObject.AddComponent<RewardMarker>();
                marker.Ids = choices.Select(c=>c.Id).ToArray();
                marker.Initialize(group.Key.Reputation, image.color, string.Join("\n", choices.Select(c => Rules.RewardLabel(c.Reward))), markerLayer);
                markers.Add(marker);
            }
        }

        private void OnDisable() { if (layer != null) layer.gameObject.SetActive(false); if (markerLayer != null) markerLayer.gameObject.SetActive(false); }
        private void OnDestroy() => Clear();
        private void Clear()
        {
            if (layer != null) Destroy(layer.gameObject);
            if (markerLayer != null) Destroy(markerLayer.gameObject);
            markerLayer = null;
            layer = null; goldFill = null; renderedTarget = 0; markers.Clear();
        }
        internal static RectTransform NewRect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }
    }

    public sealed class RewardMarker : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private RectTransform tooltip;
        private TextMeshProUGUI text;
        private int threshold;
        internal int[] Ids;
        private string rewards;
        private bool reached;
        private Color color;

        internal void Initialize(int point, Color markerColor, string labels, RectTransform layer)
        {
            threshold = point; color = markerColor; rewards = labels;
            tooltip = PostgameHud.NewRect("Reward details", layer);
            tooltip.anchorMin = tooltip.anchorMax = new Vector2(.5f, 1);
            tooltip.pivot = new Vector2(.5f, 0);
            tooltip.anchoredPosition = new Vector2(0, 18);
            tooltip.sizeDelta = new Vector2(280, 56 + 24 * labels.Count(c => c == '\n'));
            var background = tooltip.gameObject.AddComponent<Image>();
            background.color = new Color(.035f, .06f, .035f, .98f);
            background.raycastTarget = false;
            var label = PostgameHud.NewRect("Label", tooltip);
            label.anchorMin = Vector2.zero; label.anchorMax = Vector2.one;
            label.offsetMin = new Vector2(8, 4); label.offsetMax = new Vector2(-8, -4);
            text = label.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = 18; text.enableAutoSizing = false;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            tooltip.gameObject.SetActive(false);
        }

        internal void Refresh(PostgameState state)
        {
            bool selected = Ids.All(id=>state.SelectedMilestones.Contains(id));
            gameObject.SetActive(!selected);
            reached = state.Reputation >= threshold;
            GetComponent<RewardDiamond>().color = color;
            if (text != null) text.text = $"{threshold} reputation{(reached ? " — reached" : "")}\n{rewards}";
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (tooltip == null) return;
            tooltip.SetAsLastSibling();
            tooltip.gameObject.SetActive(true);
        }
        public void OnPointerExit(PointerEventData eventData) { if (tooltip != null) tooltip.gameObject.SetActive(false); }
        private void OnDisable() { if (tooltip != null) tooltip.gameObject.SetActive(false); }
        private void OnDestroy() { if (tooltip != null) Destroy(tooltip.gameObject); }
    }
}
