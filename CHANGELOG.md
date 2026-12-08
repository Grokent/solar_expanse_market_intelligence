# Changelog

## 1.1.0

- Adds a **Suggested** price line to the new-offer dialog, centered under the
  price-per-unit field.
- The suggestion uses the local station's market clearing price and the median
  of the competing offers on the other side of the book, so it reflects the
  station you are trading at rather than a base price.
- A sell suggestion sits at or just above market, below the median AI sell
  price where possible; a buy suggestion sits at or just below market, above
  the median AI buy price where possible.
- With no competing offers, the local market value is suggested.
- Gives the Suggested line its own layout space so the quantity, slider and
  buttons below are not crowded.

## 1.0.0

- Initial release.
- Adds a **SPREAD** column between QTY and BUY / SELL in the marketplace,
  showing each offer's percentage deviation from the station's market value.
- Red/orange up arrow above market value, blue down arrow below it.
- Adds the same badge to the accept-offer dialog.
- Adds the market value and deviation to the resource tooltip.
- Six palettes: Default, Deuteranopia, Protanopia, Tritanopia, HighContrast,
  Monochrome and Custom.
