import { pointsForTotal, tierFor } from './loyalty-tier';

describe('tierFor', () => {
  it('starts at Zrnko with progress toward Strieborné zrnko', () => {
    const t = tierFor(40);
    expect(t.name).toBe('Zrnko');
    expect(t.rank).toBe(1);
    expect(t.nextName).toBe('Strieborné zrnko');
    expect(t.pointsToNext).toBe(60);
    expect(t.progress).toBeCloseTo(0.4);
  });

  it('switches to Strieborné zrnko at exactly 100 points', () => {
    expect(tierFor(99).name).toBe('Zrnko');
    const t = tierFor(100);
    expect(t.name).toBe('Strieborné zrnko');
    expect(t.nextName).toBe('Zlaté zrnko');
    expect(t.pointsToNext).toBe(400);
  });

  it('caps at Zlaté zrnko from 500 points', () => {
    const t = tierFor(812);
    expect(t.name).toBe('Zlaté zrnko');
    expect(t.rank).toBe(3);
    expect(t.nextName).toBeNull();
    expect(t.progress).toBe(1);
  });

  it('handles negative or fractional points defensively', () => {
    expect(tierFor(-5).name).toBe('Zrnko');
    expect(tierFor(99.9).name).toBe('Zrnko');
  });
});

describe('pointsForTotal', () => {
  it('awards one point per whole euro', () => {
    expect(pointsForTotal(37.8)).toBe(37);
    expect(pointsForTotal(0.99)).toBe(0);
  });
});
