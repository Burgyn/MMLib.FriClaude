import { formatPrice, formatWeight, pointsLabel, roastScale } from './format';

describe('formatPrice', () => {
  it('formats EUR the Slovak way with decimal comma', () => {
    expect(formatPrice(12.9)).toBe('12,90 €');
  });

  it('uses non-breaking thousands separator', () => {
    expect(formatPrice(1234.5)).toBe('1 234,50 €');
  });

  it('treats missing or invalid values as zero', () => {
    expect(formatPrice(undefined)).toBe('0,00 €');
    expect(formatPrice(Number.NaN)).toBe('0,00 €');
  });
});

describe('formatWeight', () => {
  it('shows grams below a kilo and kilos for round values', () => {
    expect(formatWeight(250)).toBe('250 g');
    expect(formatWeight(1000)).toBe('1 kg');
    expect(formatWeight(0)).toBe('');
  });
});

describe('pointsLabel', () => {
  it('uses Slovak plural forms', () => {
    expect(pointsLabel(1)).toBe('1 bod');
    expect(pointsLabel(3)).toBe('3 body');
    expect(pointsLabel(5)).toBe('5 bodov');
    expect(pointsLabel(0)).toBe('0 bodov');
  });
});

describe('roastScale', () => {
  it('maps Slovak and English roast names to the 1–5 meter', () => {
    expect(roastScale('svetlé')).toBeLessThan(2);
    expect(roastScale('stredné')).toBe(3);
    expect(roastScale('Medium-dark')).toBe(4);
    expect(roastScale('tmavé')).toBe(5);
    expect(roastScale('')).toBe(0);
  });
});
