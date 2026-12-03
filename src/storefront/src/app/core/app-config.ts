import { Injectable, signal } from '@angular/core';

export interface AppConfig {
  apiBaseUrl: string;
}

const DEFAULT_CONFIG: AppConfig = { apiBaseUrl: '' };

/** Normalises raw /config.json content into a safe AppConfig. */
export function parseConfig(raw: unknown): AppConfig {
  if (!raw || typeof raw !== 'object') {
    return { ...DEFAULT_CONFIG };
  }
  const value = (raw as Record<string, unknown>)['apiBaseUrl'];
  const apiBaseUrl = typeof value === 'string' ? value.trim().replace(/\/+$/, '') : '';
  return { apiBaseUrl };
}

/** Runtime configuration loaded from /config.json at startup (Azure Static Web Apps friendly). */
@Injectable({ providedIn: 'root' })
export class AppConfigService {
  private readonly config = signal<AppConfig>({ ...DEFAULT_CONFIG });

  readonly apiBaseUrl = () => this.config().apiBaseUrl;

  async load(fetchFn: typeof fetch = fetch): Promise<void> {
    try {
      const response = await fetchFn('/config.json', { cache: 'no-store' });
      if (response.ok) {
        this.config.set(parseConfig(await response.json()));
      }
    } catch {
      // Missing config → fall back to same-origin API (dev proxy).
      this.config.set({ ...DEFAULT_CONFIG });
    }
  }

  /** Resolves an API path (or already-absolute URL) against apiBaseUrl. */
  url(path: string): string {
    if (/^https?:\/\//i.test(path)) {
      return path;
    }
    const normalized = path.startsWith('/') ? path : `/${path}`;
    return `${this.apiBaseUrl()}${normalized}`;
  }
}
