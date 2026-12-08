using System;
using System.Globalization;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace SolarExpanse.MarketIntelligence
{
    /// <summary>
    /// Shows how far each market offer is from the station's market value.
    ///
    /// Solar Expanse keeps a market clearing price (MCP) per station and
    /// resource. ObjectInfo.GetPrice is that value, and the AI posts sell
    /// offers at or above it and buy offers at or below it. Appending the
    /// deviation to the offer book makes the premium or discount explicit.
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "jason.solarexpanse.marketintelligence";
        public const string PluginName = "Market Intelligence";
        public const string PluginVersion = "1.1.0";

        internal static ManualLogSource Log;

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<BadgeColumn> Column;
        internal static ConfigEntry<ColorPalette> Palette;
        internal static ConfigEntry<float> MinPercent;
        internal static ConfigEntry<int> Decimals;
        internal static ConfigEntry<string> AboveColor;
        internal static ConfigEntry<string> BelowColor;
        internal static ConfigEntry<string> AboveGlyph;
        internal static ConfigEntry<string> BelowGlyph;
        internal static ConfigEntry<bool> ShowTooltip;

        /// <summary>Resolved colour for offers above market value.</summary>
        internal static string AboveHex => Resolve(true);

        /// <summary>Resolved colour for offers below market value.</summary>
        internal static string BelowHex => Resolve(false);

        private static string Resolve(bool above)
        {
            switch (Palette.Value)
            {
                case ColorPalette.Deuteranopia:
                    return above ? "#F0A202" : "#4C6FFF";
                case ColorPalette.Protanopia:
                    return above ? "#E69F00" : "#56B4E9";
                case ColorPalette.Tritanopia:
                    return above ? "#CC79A7" : "#009E73";
                case ColorPalette.HighContrast:
                    return above ? "#FFFFFF" : "#00E5FF";
                case ColorPalette.Monochrome:
                    return above ? "#FFFFFF" : "#A0A0A0";
                case ColorPalette.Custom:
                    return above ? AboveColor.Value : BelowColor.Value;
                default:
                    return above ? "#FF6B6B" : "#5AA9FF";
            }
        }

        private void Awake()
        {
            Log = Logger;

            Enabled = Config.Bind(
                "General", "Enabled", true,
                "Show the market deviation badge on offers.");

            Column = Config.Bind(
                "Display", "Column", BadgeColumn.Separate,
                "Where to draw the badge: Separate column, Price, BuySell, or Both.");

            Palette = Config.Bind(
                "Display", "Palette", ColorPalette.Default,
                "Colour palette. Default, Deuteranopia, Protanopia, Tritanopia, " +
                "HighContrast, Monochrome, or Custom (uses the Colors section).");

            MinPercent = Config.Bind(
                "Display", "MinimumPercent", 0.5f,
                "Hide the badge when the deviation is smaller than this percentage.");

            Decimals = Config.Bind(
                "Display", "Decimals", 0,
                new ConfigDescription(
                    "Decimal places for the percentage (0-2).",
                    new AcceptableValueRange<int>(0, 2)));

            AboveColor = Config.Bind(
                "Colors", "AboveMarket", "#FF6B6B",
                "Rich-text colour used when the offer is above market value.");

            BelowColor = Config.Bind(
                "Colors", "BelowMarket", "#5AA9FF",
                "Rich-text colour used when the offer is below market value.");

            AboveGlyph = Config.Bind(
                "Display", "AboveGlyph", "\u2191",
                "Glyph used above market value.");

            BelowGlyph = Config.Bind(
                "Display", "BelowGlyph", "\u2193",
                "Glyph used below market value.");

            ShowTooltip = Config.Bind(
                "Display", "ExplainInTooltip", true,
                "Append the market value and deviation to the resource tooltip.");

            try
            {
                var patched = Patches.Install();
                Log.LogInfo(PluginName + " " + PluginVersion + " loaded; " + patched +
                            " market UI patch(es) applied.");
            }
            catch (Exception e)
            {
                Log.LogError("Failed to patch the market UI: " + e);
            }
        }

    }

    public enum BadgeColumn
    {
        Separate,
        Price,
        BuySell,
        Both
    }

    public enum ColorPalette
    {
        Default,
        Deuteranopia,
        Protanopia,
        Tritanopia,
        HighContrast,
        Monochrome,
        Custom
    }

    internal sealed class BadgeState : MonoBehaviour
    {
        public string PriceSuffix = "";
        public string BuySellSuffix = "";
        public RectTransform Cell;
        public UnityEngine.UI.Image Arrow;
        public TMPro.TMP_Text Pct;
    }

    /// <summary>
    /// Samples the scene until an on-screen offer row exists, then dumps its
    /// hierarchy once. Used to understand the live layout while developing.
    /// </summary>
    internal static class Probe
    {
        private static bool _started;
        private static bool _done;

        public static bool Done => _done;

        public static void EnsureStarted()
        {
            if (_started)
                return;

            _started = true;
            var go = new GameObject("MarketIntelligenceProbe");
            go.AddComponent<ProbeBehaviour>();
        }

        public static void TryDump()
        {
            if (_done)
                return;

            var rowType = AccessTools.TypeByName(
                "Game.UI.Windows.Elements.MarketOfferElements.OfferUIRow");
            if (rowType == null)
                return;

            var rows = UnityEngine.Object.FindObjectsOfType(rowType, true);
            Component live = null;

            foreach (var item in rows)
            {
                var row = item as Component;
                if (row != null && row.gameObject.activeInHierarchy)
                {
                    live = row;
                    break;
                }
            }

            if (live == null)
                return;

            _done = true;
            DumpRow(live);
        }

        private static void DumpRow(Component row)
        {
            Plugin.Log.LogInfo("[PROBE] live row=" + Path(row.transform));
            Plugin.Log.LogInfo("[PROBE] chain=" + Chain(row.transform));

            var group = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            Plugin.Log.LogInfo("[PROBE]   HGroup=" + (group == null
                ? "none"
                : "enabled=" + group.enabled + " reverse=" + group.reverseArrangement +
                  " spacing=" + group.spacing.ToString("0.#") +
                  " controlWidth=" + group.childControlWidth +
                  " expandWidth=" + group.childForceExpandWidth));

            for (var i = 0; i < row.transform.childCount; i++)
            {
                var child = row.transform.GetChild(i);
                var rect = child as RectTransform;
                var layout = child.GetComponent<UnityEngine.UI.LayoutElement>();
                Plugin.Log.LogInfo("[PROBE]   [" + i + "] " + child.name +
                                   " active=" + child.gameObject.activeSelf +
                                   (rect != null
                                       ? " x=" + rect.anchoredPosition.x.ToString("0.#") +
                                         " w=" + rect.sizeDelta.x.ToString("0.#") +
                                         " world=" + rect.position.x.ToString("0.#")
                                       : "") +
                                   (layout != null
                                       ? " ignore=" + layout.ignoreLayout
                                       : ""));
            }

            var grid = row.transform;
            while (grid != null && grid.name != "Grid")
                grid = grid.parent;

            var headers = grid != null ? grid.Find("Headers") : null;
            if (headers == null)
                return;

            var headerGroup = headers.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            Plugin.Log.LogInfo("[PROBE] headers=" + Path(headers) +
                               " HGroup=" + (headerGroup == null
                                   ? "none"
                                   : "enabled=" + headerGroup.enabled +
                                     " spacing=" + headerGroup.spacing.ToString("0.#")));

            for (var i = 0; i < headers.childCount; i++)
            {
                var child = headers.GetChild(i);
                var rect = child as RectTransform;
                Plugin.Log.LogInfo("[PROBE]   h[" + i + "] " + child.name +
                                   " active=" + child.gameObject.activeSelf +
                                   (rect != null
                                       ? " x=" + rect.anchoredPosition.x.ToString("0.#") +
                                         " w=" + rect.sizeDelta.x.ToString("0.#") +
                                         " world=" + rect.position.x.ToString("0.#")
                                       : ""));
            }
        }

        private static string Chain(Transform t)
        {
            var chain = "";
            for (var current = t; current != null; current = current.parent)
                chain = current.name + (chain.Length == 0 ? "" : " < " + chain);
            return chain;
        }

        private static string Path(Transform t)
        {
            var path = t.name;
            for (var p = t.parent; p != null; p = p.parent)
                path = p.name + "/" + path;
            return path;
        }
    }

    internal sealed class ProbeBehaviour : MonoBehaviour
    {
        private float _next;

        private void Update()
        {
            if (Time.unscaledTime < _next)
                return;

            _next = Time.unscaledTime + 2f;
            Probe.TryDump();

            if (Probe.Done)
                Destroy(gameObject);
        }
    }

    internal static class Patches
    {
        private static Type _offerType;
        private static Type _objectInfoType;
        private static Type _resourceType;
        private static PropertyInfo _rowOfferProperty;
        private static PropertyInfo _priceProperty;
        private static PropertyInfo _whereProperty;
        private static PropertyInfo _resourceProperty;
        private static MethodInfo _getPriceMethod;
        private static FieldInfo _priceTextField;
        private static FieldInfo _buySellTextField;
        private static FieldInfo _tooltipField;
        private static FieldInfo _dialogOfferField;
        private static FieldInfo _dialogPriceField;

        private static bool _loggedSample;

        public static int Install()
        {
            _offerType = AccessTools.TypeByName("Game.ObjectInfoDataScripts.Offer");
            _objectInfoType = AccessTools.TypeByName("Game.Info.ObjectInfo");
            _resourceType = AccessTools.TypeByName("ScriptableObjectScripts.ResourceDefinition");

            if (_offerType == null || _objectInfoType == null || _resourceType == null)
            {
                Plugin.Log.LogError("Offer/ObjectInfo/ResourceDefinition types not found; nothing patched.");
                return 0;
            }

            _priceProperty = AccessTools.Property(_offerType, "PricePerUnit");
            _whereProperty = AccessTools.Property(_offerType, "WhereOffer");
            _resourceProperty = AccessTools.Property(_offerType, "Rd");
            _getPriceMethod = AccessTools.Method(_objectInfoType, "GetPrice", new[] { _resourceType });

            if (_getPriceMethod == null)
            {
                Plugin.Log.LogError("ObjectInfo.GetPrice not found; nothing patched.");
                return 0;
            }

            var harmony = new Harmony(Plugin.PluginGuid);
            var patched = 0;

            var rowType = AccessTools.TypeByName("Game.UI.Windows.Elements.MarketOfferElements.OfferUIRow");
            if (rowType != null)
            {
                _priceTextField = AccessTools.Field(rowType, "pricePerUnitText");
                _buySellTextField = AccessTools.Field(rowType, "buySellText");
                _tooltipField = AccessTools.Field(rowType, "rdToolTip");
                _rowOfferProperty = AccessTools.Property(rowType, "Offer");

                if (_rowOfferProperty == null)
                {
                    Plugin.Log.LogError("OfferUIRow.Offer not found; nothing patched.");
                    return 0;
                }

                var setData = AccessTools.Method(rowType, "SetData", new[] { _offerType });
                if (setData != null)
                {
                    harmony.Patch(
                        setData,
                        postfix: new HarmonyMethod(typeof(Patches), nameof(OfferRowPostfix)));
                    patched++;
                }
                else
                {
                    Plugin.Log.LogWarning("OfferUIRow.SetData(Offer) not found.");
                }

                // Recompute after a partial fill, because the station's market
                // clearing price moves when an offer is fulfilled.
                var partComplete = AccessTools.Method(rowType, "OfferOnOnPartComplete");
                if (partComplete != null)
                {
                    harmony.Patch(
                        partComplete,
                        postfix: new HarmonyMethod(typeof(Patches), nameof(OfferRowRefreshPostfix)));
                    patched++;
                }
            }
            else
            {
                Plugin.Log.LogWarning("OfferUIRow not found.");
            }

            var dialogType = AccessTools.TypeByName("Game.UI.Windows.Windows.TakeOfferDialog");
            if (dialogType != null)
            {
                _dialogOfferField = AccessTools.Field(dialogType, "offer");
                _dialogPriceField = AccessTools.Field(dialogType, "price");

                var dialogSetData = AccessTools.Method(dialogType, "SetData", new[] { typeof(object) });
                if (dialogSetData != null && _dialogOfferField != null && _dialogPriceField != null)
                {
                    harmony.Patch(
                        dialogSetData,
                        postfix: new HarmonyMethod(typeof(Patches), nameof(TakeOfferDialogPostfix)));
                    patched++;
                }
                else
                {
                    Plugin.Log.LogWarning("TakeOfferDialog.SetData or its fields were not found.");
                }
            }

            if (SuggestedPrice.Install(harmony))
                patched++;

            return patched;
        }

        private static void OfferRowPostfix(object __instance)
        {
            Probe.EnsureStarted();
            ApplyToRow(__instance, explainInTooltip: true);
        }

        private static void OfferRowRefreshPostfix(object __instance)
        {
            ApplyToRow(__instance, explainInTooltip: false);
        }

        private static void TakeOfferDialogPostfix(object __instance)
        {
            try
            {
                if (!Plugin.Enabled.Value || _dialogOfferField == null || _dialogPriceField == null)
                    return;

                var offer = _dialogOfferField.GetValue(__instance);
                var priceText = _dialogPriceField.GetValue(__instance) as TMP_Text;
                if (offer == null || priceText == null)
                    return;

                if (!TryGetMarket(offer, out _, out var delta))
                    return;

                priceText.text = priceText.text + " " + BuildBadge(delta, priceText);
            }
            catch (Exception e)
            {
                Plugin.Log.LogDebug("TakeOfferDialog badge failed: " + e.Message);
            }
        }

        private static void ApplyToRow(object row, bool explainInTooltip)
        {
            try
            {
                if (!Plugin.Enabled.Value || row == null || _rowOfferProperty == null)
                    return;

                var offer = _rowOfferProperty.GetValue(row, null);
                if (offer == null)
                    return;

                var showPrice = Plugin.Column.Value == BadgeColumn.Price ||
                                Plugin.Column.Value == BadgeColumn.Both;
                var showBuySell = Plugin.Column.Value == BadgeColumn.BuySell ||
                                  Plugin.Column.Value == BadgeColumn.Both;

                var hasMarket = TryGetMarket(offer, out var marketValue, out var delta);

                var state = GetState(row as Component);
                Column.Apply(state, delta, hasMarket);

                if (showPrice && _priceTextField != null)
                {
                    var priceText = _priceTextField.GetValue(row) as TMP_Text;
                    if (priceText != null)
                    {
                        var price = Convert.ToDouble(
                            _priceProperty.GetValue(offer, null),
                            CultureInfo.InvariantCulture);
                        priceText.text = ((int)price).ToString(CultureInfo.InvariantCulture) +
                                         (hasMarket ? " " + BuildBadge(delta, priceText) : "");
                    }
                }

                if (showBuySell && _buySellTextField != null)
                {
                    var buySellText = _buySellTextField.GetValue(row) as TMP_Text;
                    if (buySellText != null)
                    {
                        var buySellState = GetState(row as Component);
                        var baseText = buySellText.text ?? "";
                        if (buySellState != null && !string.IsNullOrEmpty(buySellState.BuySellSuffix) &&
                            baseText.EndsWith(buySellState.BuySellSuffix, StringComparison.Ordinal))
                        {
                            baseText = baseText.Substring(0, baseText.Length - buySellState.BuySellSuffix.Length);
                        }

                        var suffix = hasMarket ? " " + BuildBadge(delta, buySellText) : "";
                        buySellText.text = baseText + suffix;
                        if (buySellState != null)
                            buySellState.BuySellSuffix = suffix;
                    }
                }

                if (hasMarket && explainInTooltip && Plugin.ShowTooltip.Value && _tooltipField != null)
                {
                    var tooltip = _tooltipField.GetValue(row);
                    if (tooltip != null)
                    {
                        var customText = AccessTools.Property(tooltip.GetType(), "CustomTextFromCode");
                        if (customText != null && customText.CanRead && customText.CanWrite)
                        {
                            var existing = customText.GetValue(tooltip, null) as string ?? "";
                            customText.SetValue(
                                tooltip,
                                existing + "\n\n" + Explain(marketValue, delta),
                                null);
                        }
                    }
                }

                if (hasMarket && !_loggedSample)
                {
                    _loggedSample = true;
                    Plugin.Log.LogInfo("First badge: market value=" +
                                       marketValue.ToString("0.##", CultureInfo.InvariantCulture) +
                                       " offer=" + Convert.ToDouble(
                                           _priceProperty.GetValue(offer, null),
                                           CultureInfo.InvariantCulture)
                                           .ToString("0.##", CultureInfo.InvariantCulture) +
                                       " (" + delta.ToString("0.#", CultureInfo.InvariantCulture) + "%).");
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogDebug("Offer row badge failed: " + e.Message);
            }
        }

        private static BadgeState GetState(Component component)
        {
            if (component == null)
                return null;

            var state = component.GetComponent<BadgeState>();
            if (state == null)
                state = component.gameObject.AddComponent<BadgeState>();
            return state;
        }

        private static bool _dumped;

        private static void DumpHierarchyOnce(Component row)
        {
            if (_dumped || row == null)
                return;

            _dumped = true;

            try
            {
                Plugin.Log.LogInfo("[DUMP] row type=" + row.GetType().FullName);
                DumpTransform(row.transform, 0, 3);

                if (row.transform.parent != null)
                {
                    Plugin.Log.LogInfo("[DUMP] row parent=" + Path(row.transform.parent));
                    DumpTransform(row.transform.parent, 0, 2);
                }

                // Find the header: the nearest ancestor that contains an
                // "OBJECT" label, then dump that area.
                var t = row.transform;
                for (var depth = 0; depth < 10 && t != null; depth++, t = t.parent)
                {
                    TMP_Text headerCell = null;
                    foreach (var text in t.GetComponentsInChildren<TMP_Text>(true))
                    {
                        var value = text.text == null ? "" : text.text.Trim();
                        if (value == "OBJECT" || value == "TONS" ||
                            value == "PRICE $" || value == "BUY/SELL")
                        {
                            headerCell = text;
                            break;
                        }
                    }

                    if (headerCell != null)
                    {
                        Plugin.Log.LogInfo("[DUMP] header found under " + Path(t) +
                                           " via '" + headerCell.text + "' cell=" +
                                           Path(headerCell.transform.parent));
                        DumpTransform(headerCell.transform.parent, 0, 2);
                        break;
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[DUMP] failed: " + e.Message);
            }
        }

        private static void DumpTransform(Transform t, int depth, int maxDepth)
        {
            if (t == null || depth > maxDepth)
                return;

            var rect = t as RectTransform;
            var info = new System.Text.StringBuilder();
            info.Append("[DUMP] ").Append(new string(' ', depth * 2)).Append(t.name);

            if (rect != null)
            {
                info.Append(" pos=").Append(rect.anchoredPosition.ToString("0.#"))
                    .Append(" world=").Append(rect.position.x.ToString("0.#"))
                    .Append(" size=").Append(rect.sizeDelta.ToString("0.#"))
                    .Append(" rect=").Append(rect.rect.width.ToString("0.#"))
                    .Append(" anchors=").Append(rect.anchorMin.ToString("0.##"))
                    .Append('-').Append(rect.anchorMax.ToString("0.##"));
            }

            var layout = t.GetComponent<UnityEngine.UI.LayoutElement>();
            if (layout != null)
            {
                info.Append(" layout[pref=").Append(layout.preferredWidth.ToString("0.#"))
                    .Append(" min=").Append(layout.minWidth.ToString("0.#"))
                    .Append(" flex=").Append(layout.flexibleWidth.ToString("0.#")).Append(']');
            }

            var text = t.GetComponent<TMP_Text>();
            if (text != null)
                info.Append(" text='").Append(text.text).Append('\'');

            var group = t.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            if (group != null)
                info.Append(" HGroup[enabled=").Append(group.enabled)
                    .Append(" spacing=").Append(group.spacing.ToString("0.#"))
                    .Append(" expand=").Append(group.childForceExpandWidth).Append(']');

            Plugin.Log.LogInfo(info.ToString());

            for (var i = 0; i < t.childCount; i++)
                DumpTransform(t.GetChild(i), depth + 1, maxDepth);
        }

        private static bool _dumpedTexts;

        private static void DumpTextsOnce(Component row)
        {
            if (_dumpedTexts || row == null)
                return;

            _dumpedTexts = true;

            try
            {
                var t = row.transform;
                while (t != null && t.name != "MarketOfferWindow")
                    t = t.parent;
                if (t == null)
                {
                    Plugin.Log.LogInfo("[DUMPTXT] MarketOfferWindow not found.");
                    return;
                }

                Plugin.Log.LogInfo("[DUMPTXT] root=" + Path(t));

                var entries = new System.Collections.Generic.List<(float y, float x, string line)>();
                foreach (var comp in t.GetComponentsInChildren<Component>(true))
                {
                    string value = null;
                    if (comp is TMP_Text tmp)
                        value = tmp.text;
                    else if (comp is UnityEngine.UI.Text legacy)
                        value = legacy.text;

                    if (value == null)
                        continue;

                    var rt = comp.transform as RectTransform;
                    var x = rt != null ? rt.position.x : 0f;
                    var y = rt != null ? rt.position.y : 0f;
                    entries.Add((
                        y,
                        x,
                        "y=" + y.ToString("0") + " x=" + x.ToString("0") +
                        " active=" + comp.gameObject.activeInHierarchy +
                        " " + Path(comp.transform) + " = '" + value + "'"));
                }

                entries.Sort((a, b) =>
                {
                    var byY = b.y.CompareTo(a.y);
                    return byY != 0 ? byY : a.x.CompareTo(b.x);
                });

                foreach (var entry in entries)
                    Plugin.Log.LogInfo("[DUMPTXT] " + entry.line);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[DUMPTXT] failed: " + e.Message);
            }
        }

        private static bool _dumpedActive;

        private static void DumpActiveOnce(Component row)
        {
            if (_dumpedActive || row == null || !row.gameObject.activeInHierarchy)
                return;

            _dumpedActive = true;

            try
            {
                Plugin.Log.LogInfo("[DUMPA] active row=" + Path(row.transform));

                var group = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                Plugin.Log.LogInfo("[DUMPA] row HGroup=" + (group == null
                    ? "none"
                    : "enabled=" + group.enabled + " reverse=" + group.reverseArrangement +
                      " spacing=" + group.spacing.ToString("0.#") +
                      " childControlWidth=" + group.childControlWidth +
                      " childForceExpandWidth=" + group.childForceExpandWidth));

                for (var i = 0; i < row.transform.childCount; i++)
                {
                    var child = row.transform.GetChild(i);
                    var rect = child as RectTransform;
                    Plugin.Log.LogInfo("[DUMPA] child[" + i + "] " + child.name +
                                       " active=" + child.gameObject.activeSelf +
                                       (rect != null
                                           ? " x=" + rect.anchoredPosition.x.ToString("0.#") +
                                             " w=" + rect.sizeDelta.x.ToString("0.#") +
                                             " world=" + rect.position.x.ToString("0.#")
                                           : ""));
                }

                var grid = row.transform;
                while (grid != null && grid.name != "Grid")
                    grid = grid.parent;

                if (grid == null)
                {
                    Plugin.Log.LogInfo("[DUMPA] Grid ancestor not found.");
                    return;
                }

                var headers = grid.Find("Headers");
                if (headers == null)
                {
                    Plugin.Log.LogInfo("[DUMPA] Headers not found under " + Path(grid));
                    return;
                }

                var headerGroup = headers.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                Plugin.Log.LogInfo("[DUMPA] Headers at " + Path(headers) +
                                   " HGroup=" + (headerGroup == null
                                       ? "none"
                                       : "enabled=" + headerGroup.enabled +
                                         " reverse=" + headerGroup.reverseArrangement +
                                         " spacing=" + headerGroup.spacing.ToString("0.#")) +
                                   " children=" + headers.childCount);

                for (var i = 0; i < headers.childCount; i++)
                {
                    var child = headers.GetChild(i);
                    var rect = child as RectTransform;
                    Plugin.Log.LogInfo("[DUMPA] header[" + i + "] " + child.name +
                                       " active=" + child.gameObject.activeSelf +
                                       (rect != null
                                           ? " x=" + rect.anchoredPosition.x.ToString("0.#") +
                                             " w=" + rect.sizeDelta.x.ToString("0.#") +
                                             " world=" + rect.position.x.ToString("0.#")
                                           : ""));
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[DUMPA] failed: " + e.Message);
            }
        }

        private static string Path(Transform t)
        {
            var path = t.name;
            for (var p = t.parent; p != null; p = p.parent)
                path = p.name + "/" + path;
            return path;
        }

        private static bool TryGetMarket(object offer, out double marketValue, out double delta)
        {
            marketValue = 0.0;
            delta = 0.0;

            var where = _whereProperty.GetValue(offer, null);
            var resource = _resourceProperty.GetValue(offer, null);
            if (where == null || resource == null)
                return false;

            marketValue = Convert.ToDouble(
                _getPriceMethod.Invoke(where, new[] { resource }),
                CultureInfo.InvariantCulture);

            if (double.IsNaN(marketValue) || double.IsInfinity(marketValue) || marketValue <= 0.0)
                return false;

            var price = Convert.ToDouble(_priceProperty.GetValue(offer, null), CultureInfo.InvariantCulture);
            if (double.IsNaN(price) || double.IsInfinity(price))
                return false;

            delta = (price - marketValue) / marketValue * 100.0;
            return Math.Abs(delta) >= Plugin.MinPercent.Value;
        }

        private static string BuildBadge(double delta, TMP_Text context)
        {
            var above = delta > 0.0;
            var color = above ? Plugin.AboveHex : Plugin.BelowHex;
            var glyph = ResolveGlyph(
                context,
                above ? Plugin.AboveGlyph.Value : Plugin.BelowGlyph.Value,
                above ? "\u2191^" : "\u2193v");

            return "<color=" + color + ">" + glyph +
                   Math.Abs(delta).ToString("F" + Plugin.Decimals.Value, CultureInfo.InvariantCulture) +
                   "%</color>";
        }

        /// <summary>
        /// Uses the configured glyph only if the row's TMP font has it. Falls
        /// back to an arrow and finally to ASCII so the badge never renders as
        /// a missing-glyph box.
        /// </summary>
        private static string ResolveGlyph(TMP_Text context, string configured, string fallbacks)
        {
            if (string.IsNullOrEmpty(configured))
                return "";

            try
            {
                var font = context != null ? context.font : null;
                if (font == null)
                    return configured;

                if (font.HasCharacter(configured[0]))
                    return configured;

                for (var i = 0; i < fallbacks.Length; i++)
                {
                    if (font.HasCharacter(fallbacks[i]))
                        return fallbacks[i].ToString();
                }
            }
            catch (Exception)
            {
                // HasCharacter is best-effort; the configured glyph is fine.
            }

            return configured;
        }

        private static string Explain(double marketValue, double delta)
        {
            var above = delta > 0.0;
            var magnitude = Math.Abs(delta)
                .ToString("F" + Plugin.Decimals.Value, CultureInfo.InvariantCulture);
            var color = above ? Plugin.AboveHex : Plugin.BelowHex;
            var word = above ? "above" : "below";

            return "<color=#C8C8C8>Market value: " +
                   marketValue.ToString("0.##", CultureInfo.InvariantCulture) + "$ per unit\n" +
                   "This offer is <color=" + color + ">" + magnitude + "% " + word +
                   "</color> market value.</color>";
        }
    }
}
