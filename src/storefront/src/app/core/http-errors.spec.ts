import { HttpErrorResponse } from '@angular/common/http';
import { describeCheckoutError } from './http-errors';

describe('describeCheckoutError', () => {
  it('maps 409 to out-of-stock', () => {
    const e = describeCheckoutError(new HttpErrorResponse({ status: 409 }));
    expect(e.kind).toBe('out-of-stock');
    expect(e.title).toContain('na sklade');
  });

  it('maps 503 to warehouse-down with the talk message', () => {
    const e = describeCheckoutError(new HttpErrorResponse({ status: 503 }));
    expect(e.kind).toBe('warehouse-down');
    expect(e.title).toBe('Sklad momentálne neodpovedá');
  });

  it('falls back to a generic message', () => {
    expect(describeCheckoutError(new Error('x')).kind).toBe('unknown');
  });
});
