import { TestBed } from '@angular/core/testing';
import { AppConfigService, parseConfig } from './app-config';

const jsonResponse = (body: unknown, ok = true) =>
  Promise.resolve({ ok, json: () => Promise.resolve(body) } as Response);

describe('parseConfig', () => {
  it('trims trailing slashes', () => {
    expect(parseConfig({ apiBaseUrl: 'https://gw.example.com/' })).toEqual({ apiBaseUrl: 'https://gw.example.com' });
  });

  it('falls back to same-origin for invalid content', () => {
    expect(parseConfig(null)).toEqual({ apiBaseUrl: '' });
    expect(parseConfig({ apiBaseUrl: 42 })).toEqual({ apiBaseUrl: '' });
  });
});

describe('AppConfigService', () => {
  let service: AppConfigService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(AppConfigService);
  });

  it('loads /config.json and resolves API urls against apiBaseUrl', async () => {
    const fetchFn = vi.fn(() => jsonResponse({ apiBaseUrl: 'https://gw.example.com' }));
    await service.load(fetchFn as unknown as typeof fetch);
    expect(fetchFn).toHaveBeenCalledWith('/config.json', expect.anything());
    expect(service.url('/api/catalog/products')).toBe('https://gw.example.com/api/catalog/products');
  });

  it('keeps relative urls when apiBaseUrl is empty (dev proxy)', async () => {
    await service.load((() => jsonResponse({ apiBaseUrl: '' })) as unknown as typeof fetch);
    expect(service.url('api/orders')).toBe('/api/orders');
  });

  it('survives a missing config file', async () => {
    await service.load((() => Promise.reject(new Error('offline'))) as unknown as typeof fetch);
    expect(service.apiBaseUrl()).toBe('');
  });

  it('leaves absolute urls untouched', () => {
    expect(service.url('http://127.0.0.1:10000/products/a.svg')).toBe('http://127.0.0.1:10000/products/a.svg');
  });
});
