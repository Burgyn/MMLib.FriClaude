const priceFormatter = new Intl.NumberFormat('sk-SK', {
  style: 'currency',
  currency: 'EUR',
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

/** Formats EUR prices the Slovak way: "12,90 €" (non-breaking spaces normalised). */
export function formatPrice(value: number | null | undefined): string {
  const amount = typeof value === 'number' && Number.isFinite(value) ? value : 0;
  return priceFormatter.format(amount).replace(/\u00a0|\u202f/g, '\u00a0');
}

/** "250 g" / "1 kg" */
export function formatWeight(grams: number | null | undefined): string {
  if (!grams || grams <= 0) return '';
  if (grams >= 1000 && grams % 100 === 0) {
    return `${(grams / 1000).toLocaleString('sk-SK')}\u00a0kg`;
  }
  return `${grams}\u00a0g`;
}

const dateFormatter = new Intl.DateTimeFormat('sk-SK', { day: 'numeric', month: 'long', year: 'numeric' });

export function formatDate(value: string | null | undefined): string {
  if (!value) return '';
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? '' : dateFormatter.format(date);
}

/** Slovak plural for "bod": 1 bod, 2–4 body, 5+ bodov. */
export function pointsLabel(points: number): string {
  const abs = Math.abs(points);
  if (abs === 1) return `${points} bod`;
  if (abs >= 2 && abs <= 4) return `${points} body`;
  return `${points} bodov`;
}

/** Roast level (free text from the API) mapped to a 1–5 scale for the roast meter. */
export function roastScale(level: string | null | undefined): number {
  const v = (level ?? '').toLowerCase();
  if (!v) return 0;
  if (/(veľmi svetl|very light|nordic|škandin)/.test(v)) return 1;
  if (/(stredne svetl|medium[- ]light|svetlo-stred)/.test(v)) return 2;
  if (/(stredne tmav|medium[- ]dark|stredno-tmav)/.test(v)) return 4;
  if (/(svetl|light|filter)/.test(v)) return 1.5;
  if (/(tmav|dark|espresso)/.test(v)) return 5;
  if (/(stred|medium|omni)/.test(v)) return 3;
  return 3;
}
