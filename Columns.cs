using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SolarExpanse.MarketIntelligence
{
    /// <summary>
    /// Builds the extra "Market" column between QTY/Tons and BUY / SELL.
    ///
    /// The offer rows are laid out by a horizontal group, which orders children
    /// by sibling index, so the cell is inserted and then the whole visual order
    /// is enforced. Rows that use manual positions are repositioned by hand.
    /// </summary>
    internal static class Column
    {
        private const string CellName = "MarketValueCell";
        private const string HeaderName = "MarketValueHeader";
        private const float CellWidth = 60f;

        private static readonly Dictionary<string, float> Widths =
            new Dictionary<string, float>
            {
                { "Where", 64f },
                { "Company", 56f },
                { "Resource", 58f },
                { "PricePerUnit", 64f },
                { "CountToBuy", 62f },
                { "BuySell", 68f }
            };

        private static readonly string[] VisualOrder =
        {
            "Where", "Company", "Resource", "PricePerUnit", "CountToBuy",
            CellName, "BuySell", "timeToEnd", "canDoSubOffer", "Take", "Edit"
        };

        private static Sprite _up;
        private static Sprite _down;
        private static bool _headerDone;

        public static void Apply(BadgeState state, double delta, bool hasMarket)
        {
            if (state == null)
                return;

            var cell = EnsureCell(state);
            if (cell == null)
                return;

            if (!hasMarket)
            {
                state.Pct.text = "";
                state.Arrow.enabled = false;
                return;
            }

            var above = delta > 0.0;
            var color = ParseColor(above
                ? Plugin.AboveHex
                : Plugin.BelowHex);

            state.Arrow.enabled = true;
            state.Arrow.sprite = above ? UpSprite() : DownSprite();
            state.Arrow.color = color;

            state.Pct.color = color;
            state.Pct.text = Math.Abs(delta).ToString(
                "F" + Plugin.Decimals.Value, CultureInfo.InvariantCulture) + "%";

            EnsureHeader(state);
        }

        private static RectTransform EnsureCell(BadgeState state)
        {
            if (state.Cell != null)
                return state.Cell;

            var row = state.transform;
            var buySell = row.Find("BuySell") as RectTransform;
            if (buySell == null)
                return null;

            var go = new GameObject(CellName, typeof(RectTransform));
            go.transform.SetParent(row, false);

            // Copy the neighbour's background so the column matches the row
            // shading instead of showing the black scroll view through it.
            var background = go.AddComponent<Image>();
            var sourceCell = row.Find("CountToBuy") ?? row.Find("Where");
            var sourceImage = sourceCell != null ? sourceCell.GetComponent<Image>() : null;
            if (sourceImage != null)
            {
                background.sprite = sourceImage.sprite;
                background.color = sourceImage.color;
                background.type = sourceImage.type;
                background.material = sourceImage.material;
                background.preserveAspect = sourceImage.preserveAspect;
            }
            else
            {
                background.color = new Color(1f, 1f, 1f, 0.06f);
            }

            background.raycastTarget = false;

            var rect = (RectTransform)go.transform;
            var countRect = (RectTransform)row.Find("CountToBuy");
            if (countRect != null)
            {
                rect.anchorMin = countRect.anchorMin;
                rect.anchorMax = countRect.anchorMax;
                rect.pivot = countRect.pivot;
                rect.anchoredPosition = countRect.anchoredPosition;
                rect.sizeDelta = new Vector2(CellWidth, countRect.sizeDelta.y);
            }
            else
            {
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(CellWidth, 40f);
                rect.anchoredPosition = buySell.anchoredPosition;
            }

            var arrowGo = new GameObject("Arrow", typeof(RectTransform), typeof(Image));
            arrowGo.transform.SetParent(go.transform, false);
            var arrowRect = (RectTransform)arrowGo.transform;
            arrowRect.anchorMin = new Vector2(0f, 0.5f);
            arrowRect.anchorMax = new Vector2(0f, 0.5f);
            arrowRect.pivot = new Vector2(0.5f, 0.5f);
            arrowRect.sizeDelta = new Vector2(10f, 12f);
            arrowRect.anchoredPosition = new Vector2(12f, 0f);

            var arrow = arrowGo.GetComponent<Image>();
            arrow.raycastTarget = false;

            var source = buySell.GetComponent<TMP_Text>();
            if (source == null)
                return null;

            var pctGo = new GameObject("Pct", typeof(RectTransform));
            pctGo.transform.SetParent(go.transform, false);

            var pct = pctGo.AddComponent<TextMeshProUGUI>();
            pct.font = source.font;
            pct.fontSize = 14f;
            pct.fontStyle = source.fontStyle;
            pct.alignment = TextAlignmentOptions.Center;
            pct.enableWordWrapping = false;
            pct.overflowMode = TextOverflowModes.Overflow;
            pct.raycastTarget = false;
            pct.text = "";

            var pctRect = (RectTransform)pctGo.transform;
            pctRect.anchorMin = Vector2.zero;
            pctRect.anchorMax = Vector2.one;
            pctRect.offsetMin = new Vector2(18f, 0f);
            pctRect.offsetMax = new Vector2(-2f, 0f);

            state.Cell = rect;
            state.Arrow = arrow;
            state.Pct = pct;

            Reorder(row, rect);
            Compact(state);
            RepositionIfManual(state);
            return rect;
        }

        /// <summary>
        /// The horizontal group lays children out in sibling order, so put the
        /// known cells into the same visual order the player sees.
        /// </summary>
        private static void Reorder(Transform row, RectTransform cell)
        {
            var where = row.Find("Where");
            var index = where != null ? where.GetSiblingIndex() : 0;

            foreach (var name in VisualOrder)
            {
                var child = row.Find(name);
                if (child == null)
                    continue;

                child.SetSiblingIndex(index++);
            }
        }

        private static void Compact(BadgeState state)
        {
            foreach (var pair in Widths)
            {
                var cell = state.transform.Find(pair.Key) as RectTransform;
                if (cell != null)
                    cell.sizeDelta = new Vector2(pair.Value, cell.sizeDelta.y);
            }

            if (state.Cell != null)
                state.Cell.sizeDelta = new Vector2(CellWidth, state.Cell.sizeDelta.y);
        }

        private static void RepositionIfManual(BadgeState state)
        {
            var group = state.GetComponent<HorizontalLayoutGroup>();
            if (group != null && group.enabled)
                return; // layout group will place the cells

            var row = state.transform;
            var first = row.Find("Where") as RectTransform;
            if (first == null)
                return;

            var x = first.anchoredPosition.x;
            var spacing = group != null ? group.spacing : 1f;

            foreach (var name in VisualOrder)
            {
                var cell = row.Find(name) as RectTransform;
                if (cell == null)
                    continue;

                cell.anchoredPosition = new Vector2(x, cell.anchoredPosition.y);
                x += cell.sizeDelta.x + spacing;
            }
        }

        private static void EnsureHeader(BadgeState state)
        {
            if (_headerDone)
                return;

            var grid = state.transform;
            while (grid != null && grid.name != "Grid")
                grid = grid.parent;

            var headers = grid != null ? grid.Find("Headers") : null;
            if (headers == null)
                return;

            _headerDone = true;

            if (headers.Find(HeaderName) != null)
                return;

            var count = headers.Find("CountToBuy") as RectTransform;
            if (count == null)
                return;

            var clone = UnityEngine.Object.Instantiate(count.gameObject, headers);
            clone.name = HeaderName;
            clone.transform.SetSiblingIndex(count.GetSiblingIndex() + 1);

            var rect = (RectTransform)clone.transform;
            rect.sizeDelta = new Vector2(CellWidth, rect.sizeDelta.y);

            var label = clone.AddComponent<HeaderLabel>();
            label.Text = "SPREAD";
            label.Apply();

            ShrinkHeader(headers);
            PositionHeader(headers, rect);
        }

        private static void ShrinkHeader(Transform headers)
        {
            foreach (var pair in Widths)
            {
                var cell = headers.Find(pair.Key) as RectTransform;
                if (cell != null)
                    cell.sizeDelta = new Vector2(pair.Value, cell.sizeDelta.y);
            }
        }

        private static void PositionHeader(Transform headers, RectTransform cell)
        {
            var group = headers.GetComponent<HorizontalLayoutGroup>();
            if (group != null && group.enabled)
            {
                var index = 0;
                var where = headers.Find("Where");
                if (where != null)
                    index = where.GetSiblingIndex();

                foreach (var name in VisualOrder)
                {
                    var target = headers.Find(name);
                    if (target != null)
                        target.SetSiblingIndex(index++);
                }

                return;
            }

            var first = headers.Find("Where") as RectTransform;
            if (first == null)
                return;

            var x = first.anchoredPosition.x;
            var spacing = group != null ? group.spacing : 1f;

            foreach (var name in VisualOrder)
            {
                var target = headers.Find(name) as RectTransform;
                if (target == null)
                    continue;

                target.anchoredPosition = new Vector2(x, target.anchoredPosition.y);
                x += target.sizeDelta.x + spacing;
            }
        }

        private static Sprite UpSprite()
        {
            return _up != null ? _up : (_up = BuildArrow(true));
        }

        private static Sprite DownSprite()
        {
            return _down != null ? _down : (_down = BuildArrow(false));
        }

        private static Sprite BuildArrow(bool up)
        {
            const int size = 16;
            var texture = new Texture2D(size, size, TextureFormat.ARGB32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var clear = new Color(1f, 1f, 1f, 0f);
            var pixels = new Color[size * size];

            for (var y = 0; y < size; y++)
            {
                var row = up ? size - 1 - y : y;
                var half = Mathf.Max(1, Mathf.RoundToInt(row * (size * 0.5f) / size));
                var center = size / 2;

                for (var x = 0; x < size; x++)
                {
                    var inside = Mathf.Abs(x - center) <= half && row >= 2;
                    pixels[y * size + x] = inside ? Color.white : clear;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            return Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
        }

        private static Color ParseColor(string html)
        {
            if (!string.IsNullOrEmpty(html) &&
                ColorUtility.TryParseHtmlString(html, out var color))
            {
                return color;
            }

            return Color.white;
        }
    }

    /// <summary>
    /// Keeps the header cell's label correct even if a localiser rewrites the
    /// cloned text after creation.
    /// </summary>
    internal sealed class HeaderLabel : MonoBehaviour
    {
        public string Text = "MARKET";

        public void Apply()
        {
            foreach (var text in GetComponentsInChildren<TMP_Text>(true))
                text.text = Text;
        }

        private void LateUpdate()
        {
            Apply();
        }
    }
}
