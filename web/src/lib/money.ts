/**
 * Parses an amount typed by the user in Italian or English notation.
 *
 * Supported examples:
 * - "12,5" and "12.5" -> 12.5
 * - "1.234,50" -> 1234.5
 * - "1.234" and "1.234.567" -> thousands separators (1234, 1234567)
 *
 * Returns null for empty, non-numeric, zero or negative amounts.
 */
export function parseAmountInput(raw: string): number | null {
  const cleaned = raw.replace(/[\s\u00a0\u202f]/g, '')

  if (!cleaned || !/^[0-9.,]+$/.test(cleaned)) {
    return null
  }

  let normalized: string

  if (cleaned.includes(',')) {
    // A comma is the decimal separator: dots before it group thousands.
    normalized = cleaned.replace(/\./g, '').replace(',', '.')
  } else if (/^\d{1,3}(\.\d{3})+$/.test(cleaned)) {
    // Dots only in three-digit groups are thousands separators.
    normalized = cleaned.replace(/\./g, '')
  } else {
    normalized = cleaned
  }

  if (!/^\d+(\.\d+)?$/.test(normalized)) {
    return null
  }

  const value = Number(normalized)

  if (!Number.isFinite(value) || value <= 0) {
    return null
  }

  return value
}

/** Formats an amount for an <input> (two decimals, no thousands grouping). */
export function formatAmountInput(value: number, locale: string): string {
  return new Intl.NumberFormat(locale, {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
    useGrouping: false,
  }).format(value)
}
