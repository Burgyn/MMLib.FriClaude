import { LoyaltyTierName } from './models';

export interface TierInfo {
  name: LoyaltyTierName;
  /** 1–3, used for the bean marks. */
  rank: number;
  min: number;
  nextName: LoyaltyTierName | null;
  nextAt: number | null;
  pointsToNext: number;
  /** 0–1 progress inside the current tier. */
  progress: number;
}

const TIERS: { name: LoyaltyTierName; min: number }[] = [
  { name: 'Zrnko', min: 0 },
  { name: 'Strieborné zrnko', min: 100 },
  { name: 'Zlaté zrnko', min: 500 },
];

/** Tier rules from the contract: <100 Zrnko, <500 Strieborné zrnko, else Zlaté zrnko. */
export function tierFor(points: number): TierInfo {
  const safe = Math.max(0, Math.floor(points || 0));
  let index = 0;
  TIERS.forEach((t, i) => {
    if (safe >= t.min) index = i;
  });
  const current = TIERS[index];
  const next = TIERS[index + 1] ?? null;
  const span = next ? next.min - current.min : 1;
  return {
    name: current.name,
    rank: index + 1,
    min: current.min,
    nextName: next?.name ?? null,
    nextAt: next?.min ?? null,
    pointsToNext: next ? next.min - safe : 0,
    progress: next ? Math.min(1, (safe - current.min) / span) : 1,
  };
}

/** Points earned for an order total: 1 point for each whole euro. */
export function pointsForTotal(total: number): number {
  return Math.max(0, Math.floor(total || 0));
}
