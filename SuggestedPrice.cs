using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SolarExpanse.MarketIntelligence
{
    /// <summary>
    /// Adds a single "Suggested" price line to the new-offer dialog.
    ///
    /// The suggestion is anchored to the local station's market clearing price
    /// (ObjectInfo.GetPrice) and nudged toward the median of the competing
    /// offers on the same side of the book: below the AI sell band for a player
    /// sell, above the AI buy band for a player buy. It is deliberately a
    /// single value, not a range.
    /// </summary>
    internal static class SuggestedPrice
    {
        private const string LabelName = "SuggestedPriceLabel";

        private static Type _windowType;
        private static Type _offerType;
        private static Type _managerType;
        private static Type _objectInfoType;
        private static Type _resourceType;
        private static FieldInfo _priceInputField;
        private static PropertyInfo _currentObjectInfo;
        private static PropertyInfo _currentRd;
        private static PropertyInfo _currentSell;
        private static PropertyInfo _offerts;
        private static PropertyInfo _offerBuySell;
        private static PropertyInfo _offerPrice;
        private static PropertyInfo _offerRd;
        private static PropertyInfo _offerWhere;
        private static PropertyInfo _managerInstance;
        private static MethodInfo _getPrice;

        private static object _adjustedWindow;

        private static readonly string[] ShiftedFields =
        {
            "countToBuySellSlider",
            "countToBuySellTextInputField",
            "countToBuySellText",
            "sliderMin",
            "sliderMax",
            "makeOfferButton",
            "immediatelyTransaction",
            "deleteOffer"
        };

        internal static bool Install(Harmony harmony)
        {
            _windowType = AccessTools.TypeByName(
                "Game.UI.Windows.Windows.MarketOfferMakeOfferWindow");
            _offerType = AccessTools.TypeByName("Game.ObjectInfoDataScripts.Offer");
            _managerType = AccessTools.TypeByName("Manager.MarketOfferManager");
            _objectInfoType = AccessTools.TypeByName("Game.Info.ObjectInfo");
            _resourceType = AccessTools.TypeByName(
                "ScriptableObjectScripts.ResourceDefinition");

            if (_windowType == null || _offerType == null ||
                _managerType == null || _objectInfoType == null ||
                _resourceType == null)
            {
                Plugin.Log.LogWarning(
                    "Suggested price: required market types not found.");
                return false;
            }

            _priceInputField = AccessTools.Field(
                _windowType, "pricePerUnitInputField");
            _currentObjectInfo = AccessTools.Property(
                _windowType, "CurrentObjectInfo");
            _currentRd = AccessTools.Property(_windowType, "CurrentSelectedRD");
            _currentSell = AccessTools.Property(
                _windowType, "CurrentSelectedSellBuy");
            _offerts = AccessTools.Property(_managerType, "Offerts");
            _offerBuySell = AccessTools.Property(_offerType, "BuySell");
            _offerPrice = AccessTools.Property(_offerType, "PricePerUnit");
            _offerRd = AccessTools.Property(_offerType, "Rd");
            _offerWhere = AccessTools.Property(_offerType, "WhereOffer");
            _getPrice = AccessTools.Method(
                _objectInfoType, "GetPrice", new[] { _resourceType });
            _managerInstance = _managerType.BaseType != null
                ? _managerType.BaseType.GetProperty(
                    "Instance", BindingFlags.Public | BindingFlags.Static)
                : null;

            if (_priceInputField == null || _currentObjectInfo == null ||
                _currentRd == null || _currentSell == null ||
                _offerts == null || _offerBuySell == null ||
                _offerPrice == null || _offerRd == null ||
                _offerWhere == null || _getPrice == null ||
                _managerInstance == null)
            {
                Plugin.Log.LogWarning(
                    "Suggested price: market modal members not found.");
                return false;
            }

            var update = AccessTools.Method(_windowType, "Update");
            if (update == null)
            {
                Plugin.Log.LogWarning(
                    "Suggested price: MarketOfferMakeOfferWindow.Update not found.");
                return false;
            }

            harmony.Patch(
                update,
                postfix: new HarmonyMethod(
                    typeof(SuggestedPrice), nameof(UpdatePostfix)));
            return true;
        }

        private static void UpdatePostfix(object __instance)
        {
            try
            {
                if (!Plugin.Enabled.Value || __instance == null)
                    return;

                var input = _priceInputField.GetValue(__instance) as TMP_InputField;
                if (input == null)
                    return;

                var objectInfo = _currentObjectInfo.GetValue(__instance, null);
                var resource = _currentRd.GetValue(__instance, null);
                if (objectInfo == null || resource == null)
                {
                    Hide(input);
                    return;
                }

                var sell = (bool)_currentSell.GetValue(__instance, null);
                var market = Convert.ToDouble(
                    _getPrice.Invoke(objectInfo, new[] { resource }));

                if (double.IsNaN(market) || double.IsInfinity(market) ||
                    market <= 0.0)
                {
                    Hide(input);
                    return;
                }

                var suggestion = ComputeSuggestion(
                    objectInfo, resource, sell, market);

                var label = EnsureLabel(input);
                if (label == null)
                    return;

                AdjustLayout(__instance, input);
                PositionLabel(input, label);

                label.gameObject.SetActive(true);
                label.text = "Suggested: $" +
                             Math.Round(suggestion).ToString("0");
            }
            catch (Exception e)
            {
                Plugin.Log.LogDebug("Suggested price update failed: " + e.Message);
            }
        }

        private static double ComputeSuggestion(
            object objectInfo,
            object resource,
            bool sell,
            double market)
        {
            var manager = _managerInstance.GetValue(null, null);
            var offers = manager != null
                ? _offerts.GetValue(manager, null) as IEnumerable
                : null;
            if (offers == null)
                return market;

            var prices = new List<double>();
            foreach (var offer in offers)
            {
                if (offer == null)
                    continue;

                var buySell = (bool)_offerBuySell.GetValue(offer, null);
                if (buySell == sell)
                    continue;

                var where = _offerWhere.GetValue(offer, null);
                if (!ReferenceEquals(where, objectInfo))
                    continue;

                var rd = _offerRd.GetValue(offer, null);
                if (!ReferenceEquals(rd, resource))
                    continue;

                var price = Convert.ToDouble(
                    _offerPrice.GetValue(offer, null));
                if (price > 0.0 && !double.IsNaN(price) &&
                    !double.IsInfinity(price))
                    prices.Add(price);
            }

            if (prices.Count == 0)
                return market;

            prices.Sort();
            var median = prices[prices.Count / 2];

            if (sell)
            {
                // Stay at or slightly above market, but below the median AI
                // sell price where possible.
                return Math.Max(market, Math.Min(median, market * 1.05));
            }

            // Stay at or slightly below market, but above the median AI buy.
            return Math.Min(market, Math.Max(median, market * 0.95));
        }

        private static TMP_Text EnsureLabel(TMP_InputField input)
        {
            var parent = input.transform.parent;
            if (parent == null)
                return null;

            var existing = parent.Find(LabelName);
            if (existing != null)
                return existing.GetComponent<TMP_Text>();

            var go = new GameObject(LabelName, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var label = go.AddComponent<TextMeshProUGUI>();
            var source = input.textComponent;
            if (source != null)
            {
                label.font = source.font;
                label.fontSize = 14f;
                label.fontStyle = source.fontStyle;
                label.color = new Color(0.35f, 0.95f, 0.95f);
                label.alignment = TextAlignmentOptions.Left;
                label.enableWordWrapping = false;
                label.overflowMode = TextOverflowModes.Overflow;
            }
            else
            {
                label.fontSize = 14f;
                label.color = new Color(0.35f, 0.95f, 0.95f);
            }

            if (label.font == null)
                label.font = TMP_Settings.defaultFontAsset;

            label.raycastTarget = false;
            label.text = "";

            var rect = (RectTransform)go.transform;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(180f, 18f);
            label.alignment = TextAlignmentOptions.Center;

            var layout = parent.GetComponent<LayoutGroup>();
            if (layout != null)
            {
                var element = go.AddComponent<LayoutElement>();
                element.ignoreLayout = true;
                element.preferredHeight = 18f;
                element.preferredWidth = 180f;
            }

            go.transform.SetAsLastSibling();
            return label;
        }

        private static void PositionLabel(TMP_InputField input, TMP_Text label)
        {
            var inputRect = input != null ? input.transform as RectTransform : null;
            var labelRect = label != null ? label.rectTransform : null;
            if (inputRect == null || labelRect == null)
                return;

            var center = inputRect.TransformPoint(inputRect.rect.center);
            var bottom = inputRect.TransformPoint(new Vector3(
                inputRect.rect.center.x, inputRect.rect.yMin, 0f));
            labelRect.sizeDelta = new Vector2(inputRect.rect.width, 18f);
            labelRect.position = new Vector3(
                center.x, bottom.y - 2f - 9f, center.z);
        }

        private static void AdjustLayout(object window, TMP_InputField input)
        {
            if (window == null || ReferenceEquals(window, _adjustedWindow))
                return;

            _adjustedWindow = window;

            var component = window as Component;
            var root = component != null ? component.transform as RectTransform : null;
            if (root != null)
            {
                const float extra = 22f;
                root.sizeDelta += new Vector2(0f, extra);
                if (Mathf.Approximately(root.pivot.y, 0.5f))
                    root.anchoredPosition += new Vector2(0f, -extra * 0.5f);
            }

            var parent = input != null ? input.transform.parent as RectTransform : null;
            var vertical = parent != null
                ? parent.GetComponent<VerticalLayoutGroup>()
                : null;

            if (vertical != null && input != null)
            {
                // Give the Suggested line real layout space instead of only
                // moving pixels, so the quantity box and everything below are
                // pushed down together.
                if (parent.Find("SuggestedPriceSpacer") == null)
                {
                    var spacer = new GameObject(
                        "SuggestedPriceSpacer",
                        typeof(RectTransform), typeof(LayoutElement));
                    spacer.transform.SetParent(parent, false);
                    var element = spacer.GetComponent<LayoutElement>();
                    element.minHeight = 22f;
                    element.preferredHeight = 22f;
                    element.flexibleHeight = 0f;
                    spacer.transform.SetSiblingIndex(
                        input.transform.GetSiblingIndex() + 1);
                }
            }
            else
            {
                foreach (var name in ShiftedFields)
                {
                    var field = AccessTools.Field(_windowType, name);
                    var shifted = field != null
                        ? field.GetValue(window) as Component
                        : null;
                    var rect = shifted != null
                        ? shifted.transform as RectTransform
                        : null;
                    if (rect != null)
                        rect.anchoredPosition += new Vector2(0f, -6f);
                }
            }

            if (parent != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(parent);
        }

        private static void Hide(TMP_InputField input)
        {
            if (input == null || input.transform.parent == null)
                return;

            var label = input.transform.parent.Find(LabelName);
            if (label != null)
                label.gameObject.SetActive(false);
        }
    }
}
